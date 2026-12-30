"""GufoFAQ API 範例程式：資料上傳 API（含 QA 集）、文字萃取 API、術語表與別名表 API、對話 API、歷史對話下載 API。

使用方式比照舊版範例：在最下面「主程式」區塊解除想執行那一段的註解，再執行
    pip install -r requirements.txt
    python sample.py

各支 API 的欄位與錯誤說明見 README.md。
"""

import json
from contextlib import ExitStack
from pathlib import Path

import requests

# ── 共用設定 ─────────────────────────────────────────────────────────────
BASE_URL = "https://your-host"  # 請在此替換成貴單位使用的網址（結尾不要加 /）
API_KEY = "your_api_key"  # 請在此替換成你的 API 金鑰（後台「設定 → 萃取 API 金鑰」）

# 對話 API 用的是另一種金鑰（後台「設定 → 嵌入金鑰管理」），不用對話 API 的話不用填
EMBED_KEY = "your_embed_key"  # 請在此替換成你的嵌入金鑰
EMBED_ORIGIN = "https://www.example.com"  # 請在此替換成該金鑰「允許網域」的其中一個

# 如果碰到 SSL 憑證問題（例如測試環境的自簽憑證），可以暫時改成 False
VERIFY_TLS = True

# 上傳是逐筆處理，資料量大時回應較久，讀取逾時要設長一點：(連線逾時, 讀取逾時) 秒
TIMEOUT = (10, 600)

session = requests.Session()
session.verify = VERIFY_TLS


def api_key_headers() -> dict:
    """每個請求都要帶的 API 金鑰標頭。"""
    return {"X-API-Key": API_KEY}


# ── 錯誤處理 ─────────────────────────────────────────────────────────────
def print_error(resp: requests.Response) -> None:
    """印出錯誤。錯誤回應有幾種形狀（見 README「錯誤格式」），這裡全部收成 code ＋ 訊息。"""
    code, message = None, resp.text
    try:
        body = resp.json()
    except ValueError:
        body = None
    if isinstance(body, dict):
        detail = body.get("detail")
        if isinstance(detail, dict):  # {"detail": {"code": ..., "detail": ...}}
            code, message = detail.get("code"), detail.get("detail")
        elif isinstance(detail, list):  # 422 欄位驗證失敗
            code = "validation_error"
            message = "; ".join(f"{'.'.join(map(str, e.get('loc', [])))}: {e.get('msg')}" for e in detail)
        else:  # {"detail": "..."}、{"code": ..., "detail": ...}、{"error": ..., "code": ...}
            code = body.get("code")
            message = detail if detail is not None else body.get("error")

    code_part = f", Code: {code}" if code else ""
    print(f"Handled Error: HTTP {resp.status_code}{code_part}, Message: {message}")
    if resp.headers.get("Retry-After"):
        print(f"  請在 {resp.headers['Retry-After']} 秒後重試")
    if resp.headers.get("X-Correlation-ID"):
        print(f"  關聯編號：{resp.headers['X-Correlation-ID']}（回報問題時請提供）")


# ── 1. 資料上傳 API ──────────────────────────────────────────────────────
def create_dataset(name: str, description: str | None = None) -> int | None:
    """建立資料集，回傳資料集編號。"""
    resp = session.post(
        f"{BASE_URL}/api/v1/datasets",
        json={"name": name, "description": description},
        headers=api_key_headers(),
        timeout=TIMEOUT,
    )
    if not resp.ok:
        print_error(resp)
        return None
    data = resp.json()
    print(f"建立成功：id={data['id']}  name={data['name']}")
    return data["id"]


def list_datasets() -> None:
    """列出帳號裡所有資料集。"""
    resp = session.get(f"{BASE_URL}/api/v1/datasets", headers=api_key_headers(), timeout=TIMEOUT)
    if not resp.ok:
        print_error(resp)
        return
    for ds in resp.json():
        # kind：file＝一般資料集（用 upload_records／upload_files）；qa＝QA 集（用 import_qa）
        print(f"id={ds['id']}  name={ds['name']}  kind={ds.get('kind')}  file_count={ds['file_count']}")


def delete_dataset(dataset_id: int) -> None:
    """刪除整個資料集（無法復原）。"""
    resp = session.delete(f"{BASE_URL}/api/v1/datasets/{dataset_id}", headers=api_key_headers(), timeout=TIMEOUT)
    if not resp.ok:
        print_error(resp)
        return
    print(f"已刪除資料集 {resp.json()['deleted']}")


def print_results(data: dict) -> None:
    """印出上傳結果。每一筆各自成功或失敗，HTTP 200 不代表每一筆都成功。"""
    print(f"新增 {data['inserted']} 筆、取代 {data['updated']} 筆、失敗 {data['failed']} 筆")
    for i, r in enumerate(data["results"]):
        name = r.get("filename", f"第 {i + 1} 筆")
        # external_key：這一筆的外部主鍵（沒帶是 None），失敗的那一筆也有
        key_part = f"  外部主鍵={r['external_key']}" if r.get("external_key") else ""
        if r["ok"]:
            # doc（結構化資料）或 file_id（檔案）就是之後刪除要用的編號，建議存起來
            item_id = r.get("doc", r.get("file_id"))
            state = r.get("sync_state", {}).get("state")
            # replace_mode：incremental＝只重算有變動的列；rebuild＝整份重建；None＝新增
            mode_part = f"  取代方式={r['replace_mode']}" if r.get("replace_mode") else ""
            print(f"  {name}：成功  編號={item_id}  處理狀態={state}{key_part}{mode_part}")
        else:
            code_part = f"Code={r['code']}  " if r.get("code") else ""
            print(f"  {name}：失敗  {code_part}{r.get('error')}{key_part}")


def upload_records(dataset_id: int, records: list[dict], convert_html: bool = True) -> None:
    """上傳結構化資料，每一筆成為一份文件。"""
    resp = session.post(
        f"{BASE_URL}/api/v1/datasets/{dataset_id}/records",
        json={"records": records, "convert_html": convert_html},
        headers=api_key_headers(),
        timeout=TIMEOUT,
    )
    if not resp.ok:
        print_error(resp)
        return
    print_results(resp.json())


def upload_files(
    dataset_id: int,
    paths: list[str],
    mapping: dict | None = None,
    external_keys: dict | None = None,
    header_rows: int = 1,
    row_key: str | None = None,
) -> None:
    """上傳 pdf／docx／xlsx 檔案。

    mapping（只對 xlsx 有效）：{"content": ["答案"], "title": ["問題"]}，帶了就是每一列一筆。
    external_keys：{"檔名": "外部主鍵"}，帶了就會取代同主鍵的舊檔案。
    row_key（只對有帶 mapping 的 xlsx 有效）：哪一個欄位當每一列的身分，例如 "note3"。
        與 external_keys 一起用時，同一份檔每天整份上傳只會重算有變動的列。
    """
    form = {"header_rows": str(header_rows)}
    if mapping:
        form["mapping"] = json.dumps(mapping, ensure_ascii=False)
    if external_keys:
        form["external_keys"] = json.dumps(external_keys, ensure_ascii=False)
    if row_key:
        form["row_key"] = row_key

    with ExitStack() as stack:
        files = [("files", (Path(p).name, stack.enter_context(open(p, "rb")))) for p in paths]
        resp = session.post(
            f"{BASE_URL}/api/v1/datasets/{dataset_id}/files",
            data=form,
            files=files,
            headers=api_key_headers(),
            timeout=TIMEOUT,
        )
    if not resp.ok:
        print_error(resp)
        return
    print_results(resp.json())


def import_qa(
    dataset_id: int,
    path: str,
    question_col: str,
    answer_col: str,
    id_col: str | None = None,
    row_key: str | None = None,
    external_key: str | None = None,
    allow_mass_removal: bool = False,
    sheet_name: str | None = None,
    header_rows: int = 1,
    convert_html: bool = True,
) -> None:
    """上傳一份 QA 集的 Excel（一次一個 .xlsx）：問題欄＋答案欄，每一列一題。

    每天整份上傳、只重算有變動的題：同時帶 id_col（你那一側的題目編號欄）、row_key（編號存放的欄位，
    例如 "note3"）、external_key（這份檔固定的名字，每天都用同一個）。
    allow_mass_removal：這次要刪掉的題數超過上一版的 20% 時會被擋下（409 qa_mass_removal），
        確認不是匯出漏資料、真的要刪那麼多時，才帶 True 重送。
    """
    form = {
        "question_col": question_col,
        "answer_col": answer_col,
        "header_rows": str(header_rows),
        "convert_html": "true" if convert_html else "false",
    }
    if id_col:
        form["id_col"] = id_col
    if row_key:
        form["row_key"] = row_key
    if external_key:
        form["external_key"] = external_key
    if sheet_name:
        form["sheet_name"] = sheet_name
    if allow_mass_removal:
        form["allow_mass_removal"] = "true"

    with open(path, "rb") as fh:
        resp = session.post(
            f"{BASE_URL}/api/v1/datasets/{dataset_id}/qa/import",
            data=form,
            files={"file": (Path(path).name, fh)},
            headers=api_key_headers(),
            timeout=TIMEOUT,
        )
    if not resp.ok:
        print_error(resp)
        # 問題或答案留白時，detail 會帶 rows（是哪幾列，含表頭列數）
        try:
            rows = resp.json().get("detail", {}).get("rows")
        except (ValueError, AttributeError):
            rows = None
        if rows:
            print(f"  有問題的列：{rows}")
        return

    data = resp.json()
    state = data.get("sync_state", {}).get("state")
    # replace_mode：incremental＝只重算有變動的題；rebuild＝整份重建；None＝第一次上傳（新增）
    print(f"成功  檔案編號={data['file_id']}  題數={data['data_count']}  "
          f"取代方式={data.get('replace_mode')}  處理狀態={state}")
    changes = data.get("row_changes")
    if changes is None:
        # 第一次上傳、上一版沒有帶編號，或換了編號欄位時算不出差異
        print("  這次沒有可比對的上一版，不列出差異")
    else:
        print(f"  新增 {changes['added']} 題、刪除 {changes['removed']} 題、"
              f"修改 {changes['modified']} 題、未變 {changes['unchanged']} 題")
        for label, key in (("新增", "added_ids"), ("刪除", "removed_ids"), ("修改", "modified_ids")):
            if changes[key]:
                print(f"  {label}的編號：{', '.join(changes[key])}")
        if changes.get("truncated"):
            print("  （編號清單每類最多列 500 個，超過的沒有列出）")


def list_records(dataset_id: int) -> None:
    """列出資料集裡的每一份資料與檔案。"""
    resp = session.get(
        f"{BASE_URL}/api/v1/datasets/{dataset_id}/records", headers=api_key_headers(), timeout=TIMEOUT
    )
    if not resp.ok:
        print_error(resp)
        return
    for f in resp.json()["files"]:
        print(f"id={f['id']}  {f['filename']}  type={f['file_type']}  records={f['record_count']}  {f['uploaded_at']}")


def delete_record(dataset_id: int, file_id: int) -> None:
    """刪除一份資料或一個檔案。file_id 是上傳時拿到的 doc／file_id。"""
    resp = session.delete(
        f"{BASE_URL}/api/v1/datasets/{dataset_id}/records/{file_id}", headers=api_key_headers(), timeout=TIMEOUT
    )
    if not resp.ok:
        print_error(resp)
        return
    print(f"已刪除 {resp.json()['deleted']}")


# ── 2. 文字萃取 API ──────────────────────────────────────────────────────
def extract_country_or_time(text: str, mode: int, time_reference: str | None = None) -> None:
    """萃取國家及／或時間。mode：1＝國家、2＝時間、3＝兩者。每次呼叫扣一次萃取次數。"""
    body = {"text": text, "mode": mode}
    if time_reference:
        body["time_reference"] = time_reference
    resp = session.post(
        f"{BASE_URL}/api/extract/country-or-time", json=body, headers=api_key_headers(), timeout=TIMEOUT
    )
    if not resp.ok:
        print_error(resp)
        return
    result = resp.json()
    print("=== 萃取結果 ===")
    print(f"國家: {result['country']}")
    print(f"時間: {result['time']}")


# ── 3. 術語表與別名表 API ────────────────────────────────────────────────
def list_tables(kind: str) -> None:
    """列出表與編號。kind："glossaries"＝術語表、"aliases"＝別名表，兩種各自編號。"""
    resp = session.get(f"{BASE_URL}/api/v1/{kind}", headers=api_key_headers(), timeout=TIMEOUT)
    if not resp.ok:
        print_error(resp)
        return
    for t in resp.json():
        print(f"id={t['id']}  name={t['name']}  筆數={t['entry_count']}  更新時間={t['updated_at']}")


def backup_table(kind: str, table_id: int, path: str) -> None:
    """把整張表的內容存成 json 檔。上傳沒有還原功能，第一次上傳前請先存一份。"""
    resp = session.get(f"{BASE_URL}/api/v1/{kind}/{table_id}/entries", headers=api_key_headers(), timeout=TIMEOUT)
    if not resp.ok:
        print_error(resp)
        return
    data = resp.json()
    Path(path).write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"已存檔：{data['name']}  {len(data['entries'])} 筆 → {path}")


def import_table(
    kind: str,
    table_id: int,
    path: str,
    columns: dict,
    expected_name: str | None = None,
    dry_run: bool = False,
    max_removal_ratio: float | None = None,
    allow_mass_removal: bool = False,
    sheet_name: str | None = None,
    header_rows: int = 1,
) -> None:
    """上傳完整的一份 Excel，整張取代。**檔案裡沒有的會被刪除**；內容相同時不會寫入。

    columns：術語表 {"term_col": 詞條欄名, "definition_col": 定義欄名}；
             別名表 {"canonical_col": 標準詞欄名, "alias_col": 別名欄名}（一列一個別名）。
    expected_name：表名不符就拒收，避免編號填錯蓋掉別張表，建議都帶。
    dry_run：只比對、不寫入。
    """
    form = {
        **columns,
        "dry_run": "true" if dry_run else "false",
        "allow_mass_removal": "true" if allow_mass_removal else "false",
        "header_rows": str(header_rows),
    }
    if expected_name:
        form["expected_name"] = expected_name
    if max_removal_ratio is not None:
        form["max_removal_ratio"] = str(max_removal_ratio)
    if sheet_name:
        form["sheet_name"] = sheet_name

    with open(path, "rb") as fh:
        resp = session.post(
            f"{BASE_URL}/api/v1/{kind}/{table_id}/import",
            data=form,
            files={"file": (Path(path).name, fh)},
            headers=api_key_headers(),
            timeout=TIMEOUT,
        )
    if not resp.ok:
        print_error(resp)
        # 內容不合格時，detail 會帶 rows（是哪幾列，含表頭列數）
        try:
            rows = resp.json().get("detail", {}).get("rows")
        except (ValueError, AttributeError):
            rows = None
        if rows:
            print(f"  有問題的列：{rows}")
        return

    data = resp.json()
    changes = data["changes"]
    state = "試跑，沒有寫入" if data["dry_run"] else ("已寫入" if data["written"] else "內容相同，沒有寫入")
    print(f"{data['name']}：{state}")
    print(f"  新增 {changes['added']}、刪除 {changes['removed']}、"
          f"修改 {changes['modified']}、未變 {changes['unchanged']}")
    for label, key in (("新增", "added_items"), ("刪除", "removed_items"), ("修改", "modified_items")):
        if changes[key]:
            # 術語表是詞條；別名表是 {"canonical": ..., "alias": ...}
            items = [i if isinstance(i, str) else f"{i['canonical']}←{i['alias']}" for i in changes[key]]
            print(f"  {label}：{'、'.join(items)}")
    if changes["truncated"]:
        print("  （清單每類最多列 500 個，超過的沒有列出）")
    if "mass_removal" in data["blocked_by"]:
        print("  注意：刪除比例超過門檻，正式上傳會被擋下")


# ── 主程式 ───────────────────────────────────────────────────────────────
# ── 對話 ─────────────────────────────────────────────────────────────────
def embed_headers() -> dict:
    """對話 API 的標頭。從伺服器端呼叫要自己帶 Origin，值必須是嵌入金鑰的允許網域之一。"""
    return {"X-Widget-Token": EMBED_KEY, "Origin": EMBED_ORIGIN}


def ask_stream(query: str, room_ref: str | None = None) -> dict | None:
    """串流問答：邊收邊印。回傳 answer／sources／log_ref／room_ref；失敗回傳 None。

    room_ref 帶上一題回傳的值就能接續對話，不帶則是新對話。
    """
    with session.post(
        f"{BASE_URL}/api/public/ask",
        headers=embed_headers(),
        json={"query": query, "room_ref": room_ref},
        stream=True,
        timeout=TIMEOUT,
    ) as resp:
        # 還沒開始回答就失敗時，回的是一般 JSON，不是串流
        if not resp.ok or "text/event-stream" not in resp.headers.get("Content-Type", ""):
            print_error(resp)
            return None

        answer, info = "", {}
        for line in resp.iter_lines():
            if not line.startswith(b"data:"):
                continue
            chunk = json.loads(line[len(b"data:") :].decode("utf-8"))
            kind = chunk.get("chunk_type")
            if kind == "message":
                answer += chunk["content"]
                print(chunk["content"], end="", flush=True)
            elif kind == "chat_room":
                info = chunk["data"]
            elif kind == "error":  # 串流開始後才出錯：HTTP 已經是 200，只能從這裡得知
                print(f"\n回答中斷：{chunk['content']}")
                return None
        print()

    for source in info.get("search_results") or []:
        print(f"  [{source['source_no']}] {source.get('doc_name')}")
    return {
        "answer": answer,
        "sources": info.get("search_results") or [],
        "log_ref": info.get("log_ref"),
        "room_ref": info.get("room_ref"),
    }


def ask_once(query: str, room_ref: str | None = None) -> dict | None:
    """一次回傳問答：等處理完才回傳，格式同 ask_stream，sources 另外帶來源內容（document）。"""
    resp = session.post(
        f"{BASE_URL}/api/public/faq",
        headers=embed_headers(),
        json={"query": query, "room_ref": room_ref},
        timeout=TIMEOUT,
    )
    if not resp.ok:
        print_error(resp)
        return None
    data = resp.json()
    print(data["answer"])
    return data


def rate_answer(log_ref: str, rating: str, feedback: str | None = None) -> None:
    """評分：rating 是 "up"（好評）或 "down"（負評），log_ref 是問答回傳的值。"""
    resp = session.post(
        f"{BASE_URL}/api/public/rating/{log_ref}",
        headers=embed_headers(),
        json={"rating": rating, "feedback": feedback},
        timeout=TIMEOUT,
    )
    if resp.ok:
        print("評分成功")
    else:
        print_error(resp)


# ── 5. 歷史對話下載 API ──────────────────────────────────────────────────
def export_history(start_time: str, end_time: str, path: str, fmt: str = "jsonl", **filters: str) -> bool:
    """下載一段時間的歷史對話並存檔，成功回傳 True。

    start_time、end_time：ISO 時間，請寫上時區（例如 2026-12-01T00:00:00+08:00），沒寫會當成 UTC。
    fmt：jsonl（給程式讀）、csv、xlsx。
    filters：選填的篩選條件 keyword、tag、rating_type、answer_source。
    """
    params = {"start_time": start_time, "end_time": end_time, "format": fmt, **filters}
    # 用 params 帶參數，時間裡的「+」才會正確編碼；檔案可能很大，用 stream 邊收邊存
    with session.get(
        f"{BASE_URL}/api/v1/history/export",
        params=params,
        headers=api_key_headers(),
        timeout=TIMEOUT,
        stream=True,
    ) as resp:
        if not resp.ok:
            print_error(resp)
            return False
        # 先寫到暫存檔，收完才改名：中途斷線時不會留下一份看起來完整的檔案
        part = Path(f"{path}.part")
        with part.open("wb") as f:
            for chunk in resp.iter_content(chunk_size=65536):
                f.write(chunk)
        part.replace(path)
    print(f"已存檔：{path}（{Path(path).stat().st_size:,} bytes）")
    return True


def read_history(path: str) -> list[dict]:
    """讀 jsonl 檔，一則問答一個 dict。檔案不完整時丟出錯誤，避免把缺漏的資料當成全部。"""
    logs = []
    with open(path, encoding="utf-8") as f:
        for line in f:
            row = json.loads(line)
            if row.get("truncated"):
                raise ValueError("超過筆數上限，資料不完整，請縮小時間區間重新下載")
            logs.append(row)
    return logs


if __name__ == "__main__":
    # 主程式（資料上傳 - 列出資料集）
    # ----------------------------------------------------------
    list_datasets()
    # ----------------------------------------------------------

    # 主程式（資料上傳 - 建立資料集）
    # ----------------------------------------------------------
    # dataset_id = create_dataset("API 範例資料集", "示範用的常見問題")
    # ----------------------------------------------------------

    # 主程式（資料上傳 - 上傳結構化資料）
    # ----------------------------------------------------------
    # dataset_id = 1234  # 換成你的資料集編號
    # records = [
    #     {
    #         "external_key": "faq-001",  # 選填：同一個主鍵再送一次會取代舊版，不會多一份
    #         "title": "標題1",
    #         "date": "2026-08-06",
    #         "content": "我是內容1",  # 必填
    #         "note1": "備註1",
    #         "note2": "備註2",
    #         "note3": "備註3",
    #     },
    #     {
    #         # 沒帶 external_key：單純新增，重送就會多一份
    #         "title": "標題2",
    #         "content": "我是內容2",
    #     },
    # ]
    # upload_records(dataset_id, records)
    # ----------------------------------------------------------

    # 主程式（資料上傳 - 上傳檔案）
    # ----------------------------------------------------------
    # dataset_id = 1234
    # upload_files(dataset_id, ["手冊.pdf", "說明.docx"], external_keys={"手冊.pdf": "manual-v1"})
    # Excel 每一列一筆：用 mapping 指定哪幾欄放進哪個欄位
    # upload_files(dataset_id, ["常見問題.xlsx"], mapping={"title": ["問題"], "content": ["答案"]})
    # 每天整份上傳同一份 Excel、只重算有變動的列：用一欄當每一列的身分（例如你那一側的資料庫編號）
    # upload_files(
    #     dataset_id,
    #     ["常見問題_1109.xlsx"],
    #     mapping={"title": ["問題"], "content": ["答案"], "note3": ["原始鍵"]},
    #     row_key="note3",
    #     external_keys={"常見問題_1109.xlsx": "faq-daily"},  # 每天同一把外部主鍵
    # )
    # ----------------------------------------------------------

    # 主程式（資料上傳 - 上傳 QA 集）
    # ----------------------------------------------------------
    # dataset_id = 1234  # 換成 QA 集的編號（list_datasets() 裡 kind=qa 的那一個）
    # 每天把資料庫裡的 QA 整份匯出成 Excel（三欄：編號、問題、答案），用同一組參數上傳
    # import_qa(
    #     dataset_id,
    #     "QA集_1124.xlsx",
    #     question_col="問題",
    #     answer_col="答案",
    #     id_col="編號",
    #     row_key="note3",
    #     external_key="QA集主檔",  # 每天同一個
    # )
    # 被擋下（qa_mass_removal）且確認真的要刪那麼多題時：
    # import_qa(dataset_id, "QA集_1124.xlsx", question_col="問題", answer_col="答案",
    #           id_col="編號", row_key="note3", external_key="QA集主檔", allow_mass_removal=True)
    # ----------------------------------------------------------

    # 主程式（資料上傳 - 列出與刪除）
    # ----------------------------------------------------------
    # dataset_id = 1234
    # list_records(dataset_id)
    # delete_record(dataset_id, 101)  # 換成上傳時拿到的編號
    # delete_dataset(dataset_id)  # 刪除整個資料集，無法復原
    # ----------------------------------------------------------

    # 主程式（文字萃取 - Mode 1：只萃取國家）
    # ----------------------------------------------------------
    # extract_country_or_time("2024年3月15日，美國總統在白宮發表演說，討論與中國的貿易關係。", 1)
    # ----------------------------------------------------------

    # 主程式（文字萃取 - Mode 2：只萃取時間）
    # ----------------------------------------------------------
    # extract_country_or_time("明天下午3點將舉行記者會", 2, time_reference="2026-10-05 10:00:00")
    # ----------------------------------------------------------

    # 主程式（文字萃取 - Mode 3：同時萃取國家和時間）
    # ----------------------------------------------------------
    # extract_country_or_time("2024年3月15日，美國總統在白宮發表演說", 3)
    # ----------------------------------------------------------

    # 主程式（術語表與別名表 - 查編號與備份）
    # ----------------------------------------------------------
    # list_tables("glossaries")  # 術語表
    # list_tables("aliases")  # 別名表
    # backup_table("glossaries", 12, "聯絡電話_備份.json")
    # ----------------------------------------------------------

    # 主程式（術語表與別名表 - 整份上傳）
    # ----------------------------------------------------------
    # 先帶 dry_run=True 看差異，沒問題再拿掉
    # import_table("glossaries", 12, "聯絡電話.xlsx",
    #              {"term_col": "詞條", "definition_col": "定義"}, expected_name="聯絡電話", dry_run=True)
    # import_table("aliases", 5, "貨品俗稱.xlsx",
    #              {"canonical_col": "標準詞", "alias_col": "別名"}, expected_name="貨品俗稱", dry_run=True)
    # ----------------------------------------------------------

    # 主程式（對話 - 串流問答、接續對話、評分）
    # ----------------------------------------------------------
    # 要先填好檔案開頭的 EMBED_KEY 和 EMBED_ORIGIN。每問一題都會扣問答次數
    # first = ask_stream("請問服務時間？")
    # if first:
    #     ask_stream("那假日呢？", room_ref=first["room_ref"])  # 接續上一題
    #     rate_answer(first["log_ref"], "up", "回答很清楚")
    # ----------------------------------------------------------

    # 主程式（對話 - 一次回傳問答）
    # ----------------------------------------------------------
    # ask_once("請問服務時間？")
    # ----------------------------------------------------------

    # 主程式（歷史對話下載）
    # ----------------------------------------------------------
    # if export_history("2026-12-01T00:00:00+08:00", "2026-12-07T23:59:59+08:00", "history.jsonl"):
    #     for log in read_history("history.jsonl"):
    #         print(log["id"], log["human_time"], log["human_content"][:30], log["rating_type"])
    # 只要倒讚的，存成 Excel：
    # export_history("2026-12-01T00:00:00+08:00", "2026-12-07T23:59:59+08:00", "倒讚.xlsx",
    #                fmt="xlsx", rating_type="negative")
    # ----------------------------------------------------------
