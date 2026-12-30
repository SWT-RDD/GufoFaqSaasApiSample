# API 使用說明文件

## 目錄
- [0. 共通說明](#0-共通說明)
  - [範例程式](#範例程式)、[網址](#網址)、[憑證](#憑證)、[請求格式](#請求格式)、[請求次數與額度](#請求次數與額度)、[回應錯誤處理](#回應錯誤處理)
- [1. 資料上傳 API](#1-資料上傳-api)
  - [與舊版對照](#與舊版對照)、[資料集編號](#資料集編號)
  - [1-1. 建立資料集](#1-1-建立資料集)：`POST /api/v1/datasets`
  - [1-2. 列出資料集](#1-2-列出資料集)：`GET /api/v1/datasets`
  - [1-3. 查詢單一資料集](#1-3-查詢單一資料集)：`GET /api/v1/datasets/{dataset_id}`
  - [1-4. 資料集改名](#1-4-資料集改名)：`PATCH /api/v1/datasets/{dataset_id}`
  - [1-5. 刪除資料集](#1-5-刪除資料集)：`DELETE /api/v1/datasets/{dataset_id}`
  - [1-6. 上傳結構化資料](#1-6-上傳結構化資料)：`POST /api/v1/datasets/{dataset_id}/records`
  - [1-7. 上傳檔案](#1-7-上傳檔案)：`POST /api/v1/datasets/{dataset_id}/files`（含 [每天整份上傳、只重算有變動的列](#row_key-說明每天整份上傳只重算有變動的列)）
  - [1-8. 列出資料](#1-8-列出資料)：`GET /api/v1/datasets/{dataset_id}/records`
  - [1-9. 刪除一筆資料](#1-9-刪除一筆資料)：`DELETE /api/v1/datasets/{dataset_id}/records/{file_id}`
  - [1-10. 上傳 QA 集](#1-10-上傳-qa-集)：`POST /api/v1/datasets/{dataset_id}/qa/import`（每天整份上傳、只重算有變動的題）
  - [資料處理狀態](#資料處理狀態)、[資料上傳錯誤列表](#資料上傳錯誤列表)、[注意事項](#注意事項)
- [2. 文字萃取 API（國家／時間）](#2-文字萃取-api國家時間)：`POST /api/extract/country-or-time`
  - [Mode 說明](#mode-說明)、[注意事項](#注意事項-1)
- [3. 術語表與別名表 API](#3-術語表與別名表-api)
  - [3-1. 列出表與編號](#3-1-列出表與編號)：`GET /api/v1/glossaries`、`GET /api/v1/aliases`
  - [3-2. 讀取內容](#3-2-讀取內容)：`GET /api/v1/glossaries/{table_id}/entries`、`GET /api/v1/aliases/{table_id}/entries`
  - [3-3. 上傳術語表](#3-3-上傳術語表)：`POST /api/v1/glossaries/{table_id}/import`
  - [3-4. 上傳別名表](#3-4-上傳別名表)：`POST /api/v1/aliases/{table_id}/import`
  - [3-5. 上傳規則與回應](#3-5-上傳規則與回應)（新增／修改／刪除的判斷、大量刪除防呆、錯誤列表）
- [4. 對話 API](#4-對話-api)
  - [4-1. 嵌入金鑰](#4-1-嵌入金鑰)
  - [4-2. 串流問答](#4-2-串流問答)：`POST /api/public/ask`（含網頁前端 JavaScript 範例）
  - [4-3. 一次回傳問答](#4-3-一次回傳問答)：`POST /api/public/faq`
  - [4-4. 評分、分享、歡迎語](#4-4-評分分享歡迎語)
  - [4-5. 對話錯誤列表](#4-5-對話錯誤列表)、[4-6. 嵌入小工具](#4-6-嵌入小工具)、[4-7. 與舊版對照](#4-7-與舊版對照)
- [5. 歷史對話下載 API](#5-歷史對話下載-api)
  - [5-1. 下載歷史對話](#5-1-下載歷史對話)：`GET /api/v1/history/export`（CSV、Excel、JSONL）

---

本文件說明外部程式可以呼叫的五組 API：

| API | 用途 | 使用的金鑰 |
| --- | --- | --- |
| [資料上傳 API](#1-資料上傳-api) | 建立資料集、上傳結構化資料或檔案、上傳 QA 集、列出與刪除資料 | API 金鑰（`sk_`） |
| [文字萃取 API](#2-文字萃取-api國家時間) | 從一段文字萃取國家及／或時間 | API 金鑰（`sk_`） |
| [術語表與別名表 API](#3-術語表與別名表-api) | 用 Excel 整份更新術語表、別名表的內容 | API 金鑰（`sk_`） |
| [對話 API](#4-對話-api) | 向問答機器人提問、評分、分享 | **嵌入金鑰**（`wgt_`） |
| [歷史對話下載 API](#5-歷史對話下載-api) | 下載帳號裡的歷史問答 | API 金鑰（`sk_`） |

範例程式有 Python 和 C# 兩種，見[範例程式](#範例程式)。

---

## 0. 共通說明

### 範例程式
| 語言 | 檔案 | 執行方式 |
| --- | --- | --- |
| Python | `sample.py` | `pip install -r requirements.txt`，再執行 `python sample.py` |
| C# | `csharp/` | 在 `csharp` 資料夾執行 `dotnet run`，不需要安裝套件 |

兩種範例都包含這五組 API。執行前先把檔案開頭的網址與金鑰換成你自己的，再把想執行那一段的註解拿掉。

C# 範例的補充說明：
- `GufoFaqClient.cs` 是呼叫 API 的程式，可以直接複製到你的專案；`Program.cs` 是使用範例。
- 專案設定為 .NET 10。使用 .NET 8 時，把 `GufoFaqApiSample.csproj` 的 `net10.0` 改成 `net8.0`。
- **自己寫上傳程式時請注意中文檔名**：`MultipartFormDataContent.Add(content, name, fileName)` 會把中文檔名轉成 `=?utf-8?B?…?=`，伺服器收到的就是這串文字，檔名和副檔名都會不對。請參考 `GufoFaqClient.cs` 的 `NewForm` 與 `AddFile`。

### 網址
所有 API 都打同一個網域，下文以 `https://<your-host>` 表示，請換成貴單位使用的網址。只支援 HTTPS。

### 憑證
> 這一節說明第 1～3、5 章用的 API 金鑰。第 4 章對話 API 用的是另一種，見[嵌入金鑰](#4-1-嵌入金鑰)。

每個請求都要帶 API 金鑰：

| KEY | VALUE |
| --- | --- |
| X-API-Key | 你的 API 金鑰（`sk_` 開頭） |

API 金鑰在後台「設定 → 萃取 API 金鑰」產生，只有租戶管理者能產生。**完整金鑰只在產生當下顯示一次**，之後只看得到末幾碼；重新產生後舊金鑰立即失效，請先把新金鑰換到所有呼叫的程式再重新產生。

> **API 金鑰只能從伺服器端呼叫**，不要寫進網頁前端程式。它是整個帳號共用的一把金鑰，拿到的人可以讀、改、刪帳號裡的所有資料集，也可以改掉所有術語表和別名表的內容、下載所有歷史對話。

### 請求格式
| KEY | VALUE |
| --- | --- |
| Content-Type | `application/json`（上傳檔案的 1-7、1-10、3-3、3-4 是 `multipart/form-data`） |

> 與舊版不同：憑證改放在標頭，不再放在 body 裡；body 直接送 JSON，不再包成 `jsonInputFile`、`extractCountryOrTimeVM` 這類表單欄位。
>
> body 必須是 UTF-8。在 Windows 命令列用 curl 送中文時，命令列可能不是用 UTF-8 送出，會收到 400「There was an error parsing the body」。請把 body 存成 UTF-8 檔案，改用 `--data-binary @body.json`。

### 請求次數與額度
| 項目 | 預設值 | 說明 |
| --- | --- | --- |
| API 金鑰的請求次數 | 每分鐘 120 次 | 第 1～3、5 章的 API **共用**；同一個來源 IP、同一個帳號各算一份，超過回 429 |
| 萃取次數 | 每日 100 次 | 每呼叫一次萃取 API 扣一次；**萃取不到或失敗也照扣** |
| 儲存空間 | 100 MB | 上傳的資料與檔案佔用的空間 |

萃取次數和儲存空間是新帳號的預設值，實際數字以貴帳號的方案為準；請求次數是系統統一的設定，不分帳號。每日額度以台北時間換日。

### 回應錯誤處理
成功的回應可能有本文件沒列出的欄位，請忽略，不要當成錯誤。

回應帶有 `X-Correlation-ID` 標頭（關聯編號）時，回報問題請一併提供。

錯誤訊息的語言跟著帳號的介面語言（繁體中文或英文）；金鑰錯誤這類還認不出帳號的錯誤，一律是繁體中文。

#### 錯誤格式
錯誤回應有以下幾種形狀，建議先看 HTTP 狀態碼，需要細分時再看 `code`：

| 形狀 | 範例 |
| --- | --- |
| 只有訊息 | `{"detail": "缺少或無效的 API 金鑰（X-API-Key）"}` |
| 錯誤代碼在 `detail` 裡 | `{"detail": {"code": "rate_limited", "detail": "請求過於頻繁，請稍後再試"}}` |
| 錯誤代碼在最外層 | `{"code": "upload_too_large", "detail": "本次請求內容超過上限 4 MB"}`<br>`{"error": "萃取次數不足", "code": "extraction_exceeded"}` |
| 欄位驗證失敗（422） | `{"detail": [{"type": "missing", "loc": ["body", "name"], "msg": "Field required"}]}` |

#### 共通錯誤列表
| HTTP | Code | Message | 說明 |
| --- | --- | --- | --- |
| 401 | | `{"error": "no api key"}` | 完全沒帶 `X-API-Key` |
| 401 | | 缺少或無效的 API 金鑰（X-API-Key） | API 金鑰錯誤或已被重新產生 |
| 403 | account_frozen | （無訊息） | 帳號已被凍結 |
| 403 | disclaimer_required | （無訊息） | 帳號尚未啟用，管理者需要先登入後台接受免責聲明 |
| 403 | subscription_expired | （無訊息） | 使用期已到期 |
| 403 | tenant_feature_disabled | 這個租戶沒有開通「data」功能 | 帳號沒有開通這項功能，`cap` 欄位會寫是哪一項：`data`（資料上傳、術語表與別名表）、`extract`（萃取）、`history`（歷史對話下載） |
| 413 | upload_too_large | 本次請求內容超過上限 4 MB | JSON body 超過 4 MB |
| 422 | | （見上方欄位驗證失敗的形狀） | 欄位缺漏、型別錯誤、超出長度 |
| 429 | rate_limited | 請求過於頻繁，請稍後再試 | 超過每分鐘請求次數。回應帶 `Retry-After`（秒），等待後重試 |
| 502 | | `{"error": "upstream unreachable"}` | 服務暫時連不上，請稍後重試 |
| 503 | database_unavailable | 資料庫目前無法連線，請稍後再試 | 回應帶 `Retry-After: 5` |

---

## 1. 資料上傳 API

### 與舊版對照
| 舊版 | 新版 |
| --- | --- |
| `JsonUploadInputApi`，`Action=0` 新增 | `POST /api/v1/datasets/{dataset_id}/records`，一筆資料就是一份文件 |
| `JsonUploadInputApi`，`Action=2` 用 `FileName` 刪除 | `DELETE /api/v1/datasets/{dataset_id}/records/{file_id}`，用上傳時拿到的編號刪除 |
| 同一份資料要更新：先刪再新增 | 帶 `external_key`，會直接取代舊版 |
| `ApiKey`（放在 body） | `X-API-Key` 標頭 |
| `FolderSn`（原始資料集編號） | 網址裡的 `{dataset_id}` |
| `FieldTitle`／`FieldTime`／`FieldContent` | `title`／`date`／`content` |
| `CusField`（固定三個字串） | `note1`～`note10`（要用幾個就填幾個） |
| 只能送 JSON 資料 | 另外可以直接上傳 pdf／docx／xlsx 檔案；也可以用 API 建立、改名、刪除資料集 |

### 資料集編號
資料集編號（`dataset_id`）可以從[列出資料集](#1-2-列出資料集)取得，也可以在後台打開資料集頁時從網址列看到，例如 `https://<your-host>/datasets/12` 的 `12`。

---

### 1-1. 建立資料集

#### URL
Post https://&lt;your-host&gt;/api/v1/datasets

#### 請求資料範例
##### Layer 1
| KEY | VALUE |
| --- | --- |
| body | json 格式，範例 |
| | { |
| | "name": "產品手冊", |
| | "description": "各型號產品的規格與保固說明" |
| | } |

##### Layer 2
| KEY | VALUE |
| --- | --- |
| name | 資料集名稱，必填，同一個帳號裡不能重複 |
| description | 資料集描述，選填。問答時會用它判斷問題該查哪一個資料集，建議寫清楚這個資料集裝的是什麼。**建立後無法用 API 修改** |

#### curl 請求範例
```bash
curl -X POST "https://<your-host>/api/v1/datasets" \
  -H "Content-Type: application/json" \
  -H "X-API-Key: your_api_key" \
  -d '{"name":"產品手冊","description":"各型號產品的規格與保固說明"}'
```
記得換掉 your_api_key

#### 回應資料範例
成功回 HTTP 201：
```json
{"id": 12, "index_name": "t3_1a2b3c4d", "name": "產品手冊"}
```

| KEY | VALUE |
| --- | --- |
| id | 資料集編號，之後上傳資料時要用，**建議存起來** |
| index_name | 系統內部的索引名稱 |
| name | 資料集名稱 |

> 新的資料集會自動加入後台「對話設定」，裡面的資料上傳並處理完成後（見[資料處理狀態](#資料處理狀態)）就能被問答查到。

#### 回應錯誤處理
| HTTP | Message | 說明 |
| --- | --- | --- |
| 400 | 資料集名稱不可為空 | `name` 是空的或只有空白 |
| 409 | 資料集名稱已存在 | 名稱重複 |
| 502 | GufoRAG 呼叫失敗（建立索引「…」）。請提供關聯編號 … 給維運人員查詢詳情。 | 建立失敗，沒有留下資料集，可以重試 |

---

### 1-2. 列出資料集

#### URL
Get https://&lt;your-host&gt;/api/v1/datasets

#### curl 請求範例
```bash
curl "https://<your-host>/api/v1/datasets" -H "X-API-Key: your_api_key"
```

#### 回應資料範例
```json
[
  {"id": 12, "name": "產品手冊", "index_name": "t3_1a2b3c4d", "group_id": null, "file_count": 3, "kind": "file"},
  {"id": 5, "name": "QA集", "index_name": "t3_5e6f7a8b", "group_id": 2, "file_count": 1, "kind": "qa"}
]
```

| KEY | VALUE |
| --- | --- |
| id | 資料集編號 |
| name | 資料集名稱 |
| index_name | 系統內部的索引名稱 |
| group_id | 所屬群組；用 API 建立的資料集是 `null` |
| file_count | 資料集裡有幾份資料或檔案 |
| kind | `file`＝一般資料集；`qa`＝QA 集 |

> 清單包含帳號裡所有資料集，也包含後台建立的 QA 集。QA 集（`kind` 是 `qa`）要用 [1-10. 上傳 QA 集](#1-10-上傳-qa-集)；用 1-6、1-7 上傳會回 409 `use_qa_import`。

---

### 1-3. 查詢單一資料集

#### URL
Get https://&lt;your-host&gt;/api/v1/datasets/{dataset_id}

回應欄位與[列出資料集](#1-2-列出資料集)的單筆相同。資料集不存在時回 404「找不到這個資料集」。

---

### 1-4. 資料集改名

#### URL
Patch https://&lt;your-host&gt;/api/v1/datasets/{dataset_id}

#### 請求資料範例
```json
{"name": "產品手冊（新版）"}
```

#### curl 請求範例
```bash
curl -X PATCH "https://<your-host>/api/v1/datasets/12" \
  -H "Content-Type: application/json" \
  -H "X-API-Key: your_api_key" \
  -d '{"name":"產品手冊（新版）"}'
```

#### 回應資料範例
回應欄位與[列出資料集](#1-2-列出資料集)的單筆相同。

#### 回應錯誤處理
| HTTP | Message | 說明 |
| --- | --- | --- |
| 400 | 資料集名稱不可為空 | |
| 404 | 找不到這個資料集 | |
| 409 | 資料集名稱已存在 | |

---

### 1-5. 刪除資料集
刪除整個資料集與裡面所有資料。**無法復原。**

#### URL
Delete https://&lt;your-host&gt;/api/v1/datasets/{dataset_id}

#### curl 請求範例
```bash
curl -X DELETE "https://<your-host>/api/v1/datasets/12" -H "X-API-Key: your_api_key"
```

#### 回應資料範例
```json
{"deleted": 12}
```

#### 回應錯誤處理
| HTTP | Message | 說明 |
| --- | --- | --- |
| 404 | 找不到這個資料集 | |
| 502 | 移除資料集失敗（index=…）。請提供關聯編號 … 給維運人員查詢詳情。 | 刪除失敗，資料集仍在，可以重試 |

> API 金鑰可以刪除帳號裡的任何資料集，包括後台建立的，請小心使用。

---

### 1-6. 上傳結構化資料
上傳一批資料，**每一筆資料會成為一份文件**。對應舊版的 `JsonUploadInputApi` 新增。

#### URL
Post https://&lt;your-host&gt;/api/v1/datasets/{dataset_id}/records

#### 請求資料範例
##### Layer 1
| KEY | VALUE |
| --- | --- |
| body | json 格式，範例 |
| | { |
| | "records": [{"external_key": "faq-001", "title": "退貨規定", "date": "2026-08-06", "content": "商品到貨七天內可申請退貨。", "category": "售後服務", "note1": "備註1"}], |
| | "convert_html": true |
| | } |

##### Layer 2
| KEY | VALUE |
| --- | --- |
| records | 要上傳的資料陣列，每一筆是一個物件（欄位見 Layer 3）。整個 body 不能超過 4 MB，資料量大時請分批送，建議一批幾千筆以內 |
| convert_html | `content` 是否從 HTML 轉成 Markdown，選填，預設 `true`。內容要逐字保留時填 `false` |

##### Layer 3（records 每一筆）
| KEY | VALUE |
| --- | --- |
| content | 內容欄位，**必填**，不能是空白。問答主要就是查這一欄 |
| title | 標題欄位，同時會當作這份資料在後台顯示的名稱（沒填則顯示「記錄1」「記錄2」…） |
| date | 日期欄位，格式見下方「日期格式」，可以用來篩選 |
| source | 來源欄位 |
| category | 分類欄位，可以用來篩選 |
| number | 數值欄位，請填數字，可以用來篩選 |
| flag | 是非欄位，請填 `true` 或 `false`，可以用來篩選 |
| tags | 標籤欄位，填逗號分隔的整數，例如 `"1,2,3"` |
| note1～note10 | 自訂文字欄位。若管理者在後台「標籤維度與檢索過濾」替這一欄設定了標籤字典，值必須是字典裡的代碼 |
| date2、date3 | 自訂日期欄位，格式同 `date`，沒寫時區時當作 UTC |
| internal_note | 內部註記，只存在後台，**不會被問答查到** |
| external_key | （選填）你這一側的資料主鍵，見下方說明。它不會出現在文件內容裡 |

> 只有 `content` 必填，其他欄位用不到就不要帶，或填 `null`；空字串會被當作沒填。欄位名稱要完全一樣（大小寫有別），打錯會在該筆回 `unknown_slot`。每一個欄位最多 32,767 字。

##### 日期格式
| 可以 | 不可以 |
| --- | --- |
| `2026-12-31`、`2026/12/31`、`2026.12.31`、`2026-1-5`、`20261231` | 年在後：`31/12/2026` |
| 後面接時間：`2026-12-31 10:00:00`、`2026-12-31T10:00:00+08:00` | 分隔符號混用：`2026-12/31` |
| `null` 或空字串（代表沒有日期） | 不存在的日期：`2026-02-30` |

##### external_key 說明
- 帶了 `external_key` 的資料，代表「這一份資料的最新版」：同一個資料集裡已經有同一個 `external_key` 的舊資料時，**舊資料會被取代**，不會多一份。
- 不帶就是單純新增；同一份資料送兩次就會有兩份。
- 需要重送或定期更新的資料，**強烈建議都帶 `external_key`**。
- 同一次請求裡不能有兩筆用同一個 `external_key`（前後空白不計），否則整個請求回 400。

#### curl 請求範例
```bash
curl -X POST "https://<your-host>/api/v1/datasets/12/records" \
  -H "Content-Type: application/json" \
  -H "X-API-Key: your_api_key" \
  -d '{"records":[{"external_key":"faq-001","title":"退貨規定","date":"2026-08-06","content":"商品到貨七天內可申請退貨。"}]}'
```
記得換掉 your_api_key 與資料集編號

#### 回應資料範例
**每一筆資料各自成功或失敗**，有幾筆失敗不影響其他筆，HTTP 仍是 200，請逐筆檢查 `results`。

##### Layer 1
| KEY | VALUE |
| --- | --- |
| body | json 格式，範例 |
| | { |
| | "imported": 1, |
| | "inserted": 1, |
| | "updated": 0, |
| | "failed": 1, |
| | "results": [ |
| | {"ok": true, "doc": 101, "updated": false, "replaced_file_id": null, "external_key": "faq-001", "replace_mode": null, "task_id": "8c1f...", "sync_state": {"state": "pending", "indexed_count": null, "failed_count": null, "reason": null}}, |
| | {"ok": false, "error": "content 欄位不可為空", "code": "content_required", "external_key": null} |
| | ], |
| | "health_scan": {"ok": true, "detail": null, "scan": {...}} |
| | } |

##### Layer 2
| KEY | VALUE |
| --- | --- |
| imported | 成功筆數（= inserted + updated） |
| inserted | 新增的筆數 |
| updated | 用 `external_key` 取代舊資料的筆數 |
| failed | 失敗的筆數 |
| results | 每一筆的結果，**順序與送出的 `records` 相同**，見 Layer 3 |
| health_scan | 上傳後系統自動做的資料檢查結果，僅供參考；`ok` 為 `false` 不影響這次上傳 |

##### Layer 3（results 每一筆）
| KEY | VALUE |
| --- | --- |
| ok | 這一筆是否成功 |
| doc | 這一筆在系統裡的編號，之後要刪除時用，**建議存起來** |
| updated | 這一筆是否取代了舊資料 |
| replaced_file_id | 被取代的舊資料編號，沒有則是 `null` |
| external_key | 這一筆的 `external_key`（去掉前後空白），沒帶是 `null`。**失敗的那一筆也有**，用來對回你那一側的資料 |
| replace_mode | 取代的方式：`rebuild`＝刪掉舊版、整份重建；`incremental`＝只重算有變動的列（只有 [1-7 帶 `row_key`](#row_key-說明每天整份上傳只重算有變動的列) 的 xlsx 會有）；新增時是 `null` |
| task_id | 系統內部的處理編號 |
| sync_state | 處理狀態，見 [資料處理狀態](#資料處理狀態) |
| error | 失敗原因（失敗時才有） |
| code | 錯誤代碼（失敗時才有），見 [資料上傳錯誤列表](#資料上傳錯誤列表) |
| unfilterable_empty_slots | 提示用：`date`、`category`、`number`、`flag` 這幾個篩選欄位中，這一筆沒填的那幾個，這一筆因此無法用它們篩選。不是錯誤 |
| dropped_links、unprocessable_tables | HTML 轉換時被拿掉的連結、無法轉換的表格（有才出現） |

---

### 1-7. 上傳檔案
直接上傳 pdf／docx／xlsx 檔案，一次可以傳多個。

#### URL
Post https://&lt;your-host&gt;/api/v1/datasets/{dataset_id}/files

#### 請求格式
| KEY | VALUE |
| --- | --- |
| Content-Type | multipart/form-data |
| X-API-Key | 你的 API 金鑰 |

#### 請求資料範例
| KEY | VALUE |
| --- | --- |
| files | 要上傳的檔案，可以重複帶多個。支援 `.pdf`、`.docx`、`.xlsx`；一次最多 200 個，單檔最大 50 MB，全部合計最大 200 MB |
| mapping | （選填，只對 xlsx 有效）json 字串，指定哪幾欄要放進哪個欄位，例如 `{"content": ["答案"], "title": ["問題"]}`。欄位名稱同 [1-6 Layer 3](#layer-3records-每一筆)，值是 xlsx 的欄名陣列，`content` 必填 |
| external_keys | （選填）json 字串，每個檔案的 `external_key`，例如 `{"手冊.pdf": "manual-v1"}`，鍵是檔名 |
| row_key | （選填，只對有帶 `mapping` 的 xlsx 有效）哪一個欄位當每一列的身分，例如 `note3`。見 [row_key 說明](#row_key-說明每天整份上傳只重算有變動的列) |
| convert_html | （選填）是否把 HTML 轉成 Markdown，預設 `true` |
| header_rows | （選填）xlsx 的表頭佔幾列，1～10，預設 1。大於 1 時 `mapping` 的欄名要用全形斜線串起來，例如 `"常見問題／問題"` |
| unpivot | （選填）xlsx 是交叉表時填 `true`，會攤平成一列一筆。這時 `mapping` 的欄名只能用 `"列標題"`、`"欄標題"`、`"值"` |
| unpivot_row_label_cols | （選填）交叉表的列標題在第幾欄，從 1 起算，可以重複帶多個，預設 1 |

##### 不同檔案怎麼處理
| 檔案 | 處理方式 |
| --- | --- |
| pdf、docx | 抽出全文放進 `content`，整份成為一份文件 |
| xlsx，有帶 `mapping` | 只讀第一張工作表，**每一列成為一份文件**（與後台的 Excel 匯入相同） |
| xlsx，沒帶 `mapping` | 整份成為一份文件，不分欄位；這種檔案不能帶 `external_key` |

##### row_key 說明（每天整份上傳、只重算有變動的列）
同一份 Excel 每天整份上傳時，帶 `row_key` 加 `external_keys`，系統只會重算新增、修改、刪除的那幾列，其他列不動；上傳期間舊資料照常查得到。

- `row_key` 填一個欄位名稱，這一欄的值就是每一列的身分，**通常放你那一側資料庫的編號**。可以用的欄位：`title`、`source`、`note1`～`note10`。
- 這一欄要在 `mapping` 裡指定來自哪一欄，例如 `mapping={"title":["問題"],"content":["答案"],"note3":["原始鍵"]}`、`row_key=note3`。
- 每一列都要有值、不可重複；有任何一列不符合，整個檔案不會匯入（`row_key_invalid`，訊息會列出是哪幾列）。前後空白不算，數字 `12345` 與文字 `12345` 視為同一個值。
- 同一筆資料每天都要用同一個值；刪掉的值不要再給另一筆資料用。
- 同一把 `external_key` 再上傳時，回應的 `replace_mode` 會是 `incremental`，`file_id` 不變。
- 下列情況會改成**整份重建一次**（`replace_mode` 是 `rebuild`，`file_id` 會換新）：第一次加上 `row_key`、換了 `row_key`、`mapping` 改變（包括某個日期、分類、數值、標記欄整欄都沒填）。之後再傳就會回到 `incremental`。
- 上傳日期（[1-8](#1-8-列出資料) 的 `uploaded_at`）保留第一次上傳那天，不會每天更新。

```bash
curl -X POST "https://<your-host>/api/v1/datasets/12/files" \
  -H "X-API-Key: your_api_key" \
  -F "files=@常見問題.xlsx" \
  -F 'mapping={"title":["問題"],"content":["答案"],"note3":["原始鍵"]}' \
  -F "row_key=note3" \
  -F 'external_keys={"常見問題.xlsx":"faq-daily"}'
```
每天上傳的檔名不同時，`external_keys` 的鍵要換成當天的檔名，值維持同一把（例如 `{"常見問題_1109.xlsx":"faq-daily"}`）。

#### curl 請求範例
上傳兩份文件：
```bash
curl -X POST "https://<your-host>/api/v1/datasets/12/files" \
  -H "X-API-Key: your_api_key" \
  -F "files=@手冊.pdf" \
  -F "files=@說明.docx" \
  -F 'external_keys={"手冊.pdf":"manual-v1"}'
```

上傳 Excel，每一列一筆：
```bash
curl -X POST "https://<your-host>/api/v1/datasets/12/files" \
  -H "X-API-Key: your_api_key" \
  -F "files=@常見問題.xlsx" \
  -F 'mapping={"title":["問題"],"content":["答案"],"category":["分類"]}'
```
記得換掉 your_api_key 與資料集編號

#### 回應資料範例
與 1-6 相同，**每一個檔案各自成功或失敗**，請逐筆檢查 `results`。

```json
{
  "inserted": 1,
  "updated": 1,
  "failed": 1,
  "results": [
    {"filename": "手冊.pdf", "ok": true, "file_id": 11, "updated": false, "replaced_file_id": null,
     "external_key": "manual-v1", "replace_mode": null,
     "task_id": "…", "sync_state": {"state": "pending", "indexed_count": null, "failed_count": null, "reason": null},
     "structure": {"pages": 12, "tables": 1, "table_rows": 8, "continuation_tables": 0, "suspected_table_pages": 0}},
    {"filename": "常見問題.xlsx", "ok": true, "file_id": 12, "connector": "excel", "data_count": 250, "updated": true,
     "replaced_file_id": 12, "external_key": "faq-daily", "replace_mode": "incremental",
     "task_id": "…", "sync_state": {"state": "pending", "indexed_count": null, "failed_count": null, "reason": null}},
    {"filename": "忽略.txt", "ok": false, "error": "僅支援 .pdf / .docx / .xlsx", "external_key": null}
  ],
  "health_scan": {"ok": true, "detail": null, "scan": {}}
}
```

| KEY | VALUE |
| --- | --- |
| filename | 檔名，用來對應是哪一個檔案 |
| file_id | 這個檔案在系統裡的編號，之後要刪除時用，**建議存起來** |
| connector | xlsx 才有：`excel`＝有帶 mapping，每列一筆；`folder`＝沒帶 mapping，整份一筆 |
| data_count | 有帶 mapping 的 xlsx 才有：送出的資料列數 |
| structure | pdf／docx 才有：頁數、段落數、表格數等，供確認內容有沒有完整抽出 |
| 其他欄位 | 同 1-6 Layer 3 |

> 回應裡沒有 `imported`，成功數請用 `inserted + updated`。

---

### 1-8. 列出資料
列出資料集裡的每一份資料與檔案。

#### URL
Get https://&lt;your-host&gt;/api/v1/datasets/{dataset_id}/records

#### curl 請求範例
```bash
curl "https://<your-host>/api/v1/datasets/12/records" -H "X-API-Key: your_api_key"
```

#### 回應資料範例
```json
{
  "dataset_id": 12,
  "files": [
    {"id": 101, "filename": "退貨規定", "file_type": "api", "connector_type": "excel",
     "size_bytes": 4877, "uploaded_at": "2026-10-05T03:12:45.123456Z", "record_count": 1}
  ]
}
```

| KEY | VALUE |
| --- | --- |
| id | 編號，就是上傳時拿到的 `doc` 或 `file_id` |
| filename | 名稱：結構化資料是 `title`（或「記錄N」），檔案是原始檔名 |
| file_type | `api`＝結構化資料、`pdf`、`word`、`xlsx` |
| connector_type | `excel` 或 `folder`（沒帶 mapping 的 xlsx） |
| size_bytes | 佔用的儲存空間（位元組） |
| uploaded_at | 上傳時間（UTC） |
| record_count | 包含幾筆資料；查不到時是 `null` |

依上傳時間由新到舊排列。

> 回應裡沒有 `external_key` 與資料內容，`external_key` 與編號的對應請自己保存。

---

### 1-9. 刪除一筆資料
刪除一份資料或一個檔案。對應舊版 `JsonUploadInputApi` 的刪除。

#### URL
Delete https://&lt;your-host&gt;/api/v1/datasets/{dataset_id}/records/{file_id}

`{file_id}` 換成上傳時拿到的 `doc`／`file_id`，或[列出資料](#1-8-列出資料)的 `id`。

#### curl 請求範例
```bash
curl -X DELETE "https://<your-host>/api/v1/datasets/12/records/101" -H "X-API-Key: your_api_key"
```

#### 回應資料範例
```json
{"deleted": 101}
```

> 有帶 mapping 的 xlsx 是一個檔案一個編號，刪除它會刪掉那個檔案的所有列。

#### 回應錯誤處理
| HTTP | Code | Message | 說明 |
| --- | --- | --- | --- |
| 404 | | 找不到這個資料集 | |
| 404 | | 找不到這個檔案 | 編號不在這個資料集裡 |
| 502 | | 從 GufoRAG 移除…失敗…。請提供關聯編號 … | 刪除失敗，資料仍在，可以重試 |

---

### 1-10. 上傳 QA 集
上傳一份 QA 集的 Excel：一列一題，問題放一欄、答案放一欄。QA 集的題目會被「QA 直答」逐字比對問題、逐字回覆答案。

QA 集要先在後台建立（API 不能建立 QA 集），用[列出資料集](#1-2-列出資料集)找到 `kind` 是 `qa` 的那一個編號。

#### URL
Post https://&lt;your-host&gt;/api/v1/datasets/{dataset_id}/qa/import

#### 請求格式
| KEY | VALUE |
| --- | --- |
| Content-Type | multipart/form-data |
| X-API-Key | 你的 API 金鑰 |

#### 請求資料範例
| KEY | VALUE |
| --- | --- |
| file | 要上傳的檔案，**一次一個**，只收 `.xlsx`，最大 50 MB、20 萬列 |
| question_col | 問題那一欄的欄名，必填 |
| answer_col | 答案那一欄的欄名，必填 |
| id_col | （選填）題目編號那一欄的欄名，通常是你那一側資料庫的編號。要每天只重算有變動的題時必填 |
| row_key | （選填）編號存放在哪個欄位：`source`、`note1`～`note10`（**不能用 `title`**，那是問題）。要與 `id_col` 一起帶 |
| external_key | （選填）這份檔固定的名字，例如 `QA集主檔`。帶了就取代同名的舊檔，不帶就每次新增一份。**有帶 `id_col` 時必填** |
| sheet_name | （選填）工作表名稱，預設第一張 |
| header_rows | （選填）表頭佔幾列，1～10，預設 1 |
| convert_html | （選填）是否把答案裡的 HTML 轉成 Markdown，預設 `true` |
| allow_mass_removal | （選填）預設 `false`。這次要刪掉的題數超過上一版 20% 時會被擋下，確認真的要刪時才帶 `true` 重送 |

##### 每天整份上傳
每天把資料庫裡的 QA **整份**匯出成一份 Excel（三欄：編號、問題、答案），用**同一組** `id_col`、`row_key`、`external_key` 上傳。系統用編號比對上一版：

- 這次有、上一版沒有的編號 ⇒ 新增
- 上一版有、這次沒有的編號 ⇒ **刪除**
- 同一個編號、問題或答案不同 ⇒ 修改
- 只重算這三種題目，其他題目不動，上傳期間舊題目照常查得到

規則：

- 每一列的問題、答案、編號都要有值，編號不可重複；有任何一列不符合，**整個檔案不會匯入**，訊息會列出是哪幾列。前後空白不算，數字 `12345` 與文字 `12345` 視為同一個編號。
- 同一題每天都要用同一個編號；刪掉的編號不要再給另一題用。
- 檔名每天不同沒關係，認的是 `external_key`。
- 全新的第一次上傳是新增（`replace_mode` 是 `null`）。原本沒帶編號、第一次改成帶編號，或換了 `row_key`、問題欄、答案欄的那一次，會**整份重建一次**（`replace_mode` 是 `rebuild`），重建的幾分鐘內 QA 直答查不到這個 QA 集，請挑離峰時段。之後再傳就是 `incremental`。
- **如果 `replace_mode` 每天都是 `rebuild` 或 `null`，代表沒有走到增量**，請檢查是不是漏帶 `id_col`／`row_key`／`external_key`，或每天帶的值不一樣。

##### 大量刪除防呆
這次上傳要刪掉的題數超過上一版的 **20%** 時，整批不處理，回 409 `qa_mass_removal`，資料完全不動。這是為了防止匯出時漏撈一大段資料、上傳後那些題目就從直答消失。

確認不是漏資料、真的要刪那麼多題時，同一份檔加 `allow_mass_removal=true` 重送。剛好 20%（例如 5 題刪 1 題）不會被擋。

##### 由 API 管理的 QA 集
QA 集裡只要有一份帶編號上傳的檔，後台的「匯入問答」就會被擋下（避免同一題出現兩份）。之後請一律從資料庫修改、用 API 上傳；在後台直接改題目內容，隔天整份上傳時會被蓋掉。

#### curl 請求範例
每天整份上傳：
```bash
curl -X POST "https://<your-host>/api/v1/datasets/5/qa/import" \
  -H "X-API-Key: your_api_key" \
  -F "file=@QA集_1124.xlsx" \
  -F "question_col=問題" \
  -F "answer_col=答案" \
  -F "id_col=編號" \
  -F "row_key=note3" \
  -F "external_key=QA集主檔"
```

確認要刪除超過 20% 的題目時，再加一行：
```bash
  -F "allow_mass_removal=true"
```
記得換掉 your_api_key 與資料集編號

#### 回應資料範例
成功時 HTTP 200，**整份檔成功或整份失敗**（與 1-7 逐檔回報不同）：

```json
{
  "dataset_id": 5,
  "file_id": 68,
  "inserted": 0,
  "updated": 1,
  "failed": 0,
  "data_count": 7,
  "external_key": "QA集主檔",
  "replace_mode": "incremental",
  "replaced_file_id": 68,
  "task_id": "…",
  "sync_state": {"state": "pending", "indexed_count": null, "failed_count": null, "reason": null},
  "row_changes": {
    "added": 1, "removed": 1, "modified": 1, "unchanged": 4,
    "added_ids": ["K7"], "removed_ids": ["K6"], "modified_ids": ["K1"],
    "truncated": false
  },
  "health_scan": {"ok": true, "detail": null, "scan": {}}
}
```

| KEY | VALUE |
| --- | --- |
| file_id | 這份檔在系統裡的編號。增量更新時不變 |
| inserted／updated | 這份檔是新增（`inserted` 1）還是取代舊檔（`updated` 1） |
| data_count | 這次送出的題數 |
| replace_mode | `incremental`＝只重算有變動的題；`rebuild`＝整份重建；`null`＝第一次上傳 |
| replaced_file_id | 被取代的舊檔編號；增量時與 `file_id` 相同 |
| sync_state | 背景建立索引的狀態，見[資料處理狀態](#資料處理狀態) |
| row_changes | 這次與上一版相比：新增、刪除、修改、未變各幾題，以及新增、刪除、修改的編號清單（每類最多 500 個，超過時 `truncated` 是 `true`）。第一次上傳、上一版沒有帶編號、或換了 `row_key` 時是 `null` |
| health_scan | 上傳後自動做的資料健檢結果 |
| dropped_links、unprocessable_tables | 答案裡的 HTML 轉換時拿掉了連結或表格才會出現 |

> 建議每次都把 `row_changes` 記下來，和你那一側當天的異動比對；數字不對時先不要再傳，把回應與關聯編號提供給我們。

#### 回應錯誤處理
整份檔沒有任何變動。`detail` 多半是 `{"code": …, "detail": …}`，少數讀檔錯誤只有一句文字，請兩種都處理（範例程式已處理）。

| HTTP | Code | Message | 說明 |
| --- | --- | --- | --- |
| 400 | not_a_qa_set | 此資料集不是 QA 集：畫面請用一般 Excel 匯入，資料 API 請用 /api/v1/datasets/{id}/files | 一般資料集請用 1-7 |
| 400 | only_xlsx | 僅支援 .xlsx 檔案 | |
| 400 | qa_columns_required | 問題欄與答案欄皆為必填 | |
| 400 | unknown_column | | 檔案裡找不到指定的欄名 |
| 400 | qa_question_required | 問題欄「問題」有 2 列是空的，請補齊後再匯入 | `rows` 列出是哪幾列（從表頭下一列起算；資料中間沒有整列空白時，就是 Excel 左邊的列號） |
| 400 | qa_answer_required | 答案欄「答案」有 1 列是空的，請補齊後再匯入 | 同上 |
| 400 | qa_row_key_incomplete | 編號欄 id_col 與存放槽 row_key 要一起指定，或兩個都不帶 | |
| 400 | bad_row_key | row_key「title」不能當列身分欄；可以用的欄位槽：…／編號欄 id_col「問題」不能和問題欄或答案欄同一欄 | |
| 400 | qa_row_key_needs_external_key | 有編號欄時必須帶 external_key… | 沒有固定名字就沒辦法和上一版比對 |
| 400 | row_key_invalid | 列身分欄「note3」每一列都要有值且不可重複：… | 編號有空白或重複，訊息列出是哪幾列 |
| 400 | row_key_slot_in_use | 欄位槽「note3」已被這個租戶的標籤維度或時效設定使用… | 請改用其他欄位當 `row_key` |
| 400 | content_empty_after_conversion | | 答案經 HTML 轉換後一個字都不剩，請改成文字或帶 `convert_html=false` |
| 400 | （無） | Excel 格式不符：至少需要一筆資料列／找不到工作表… | 檔案沒有資料、工作表名稱錯誤或檔案損毀 |
| 404 | | 找不到這個資料集 | |
| 409 | qa_mass_removal | 這次上傳會刪掉 3 題：上一版 6 題、這次 3 題，刪除 50%，超過 20% 的防呆門檻，整批未處理。確認無誤請帶 allow_mass_removal=true 重送 | 見[大量刪除防呆](#大量刪除防呆) |
| 409 | import_busy | 這個檔案正在被資料健檢或另一筆上傳處理，請稍後再傳一次 | 稍等幾秒再傳 |
| 413 | upload_too_large／storage_exceeded | | 檔案超過 50 MB，或帳號儲存空間不足 |
| 500 | internal_failure | 處理失敗。請提供關聯編號 … | 請提供關聯編號給我們 |
| 502 | （無） | …失敗…。請提供關聯編號 … | 背景系統暫時失敗，資料沒有變動，可以重試 |

---

### 資料處理狀態
上傳 API 回應時，資料已經存進系統並開始建立索引，但**建立索引是在背景進行的**，回應回來時多半還沒完成，資料可能要再等一下才能被問答查到。`sync_state` 告訴你送出當下的狀況：

| state | 說明 |
| --- | --- |
| pending | 還在處理中（最常見）。不代表成功，也不代表失敗 |
| succeeded | 已處理完成，沒有任何失敗 |
| failed | 處理失敗（部分失敗也算），`reason` 有說明與關聯編號 |
| unknown | 資料已送出，但查不到處理結果。**請先不要重送同一份資料**，把 `reason` 裡的關聯編號提供給我們確認 |

| KEY | VALUE |
| --- | --- |
| indexed_count | 已建立索引的文件數；`null` 代表還不知道（不等於 0） |
| failed_count | 失敗的文件數；`null` 代表還不知道 |
| reason | `failed`／`unknown` 時的說明 |

> `sync_state` 只在上傳的回應裡提供。資料需要重送時請帶 `external_key`，重送只會取代舊版，不會多出一份。

---

### 資料上傳錯誤列表
#### 整個請求失敗
| HTTP | Code | Message | 說明 |
| --- | --- | --- | --- |
| 400 | duplicate_external_key | 同一次請求裡「第 1 筆」與「第 2 筆」共用外部主鍵「K1」… | 同一次請求有重複的 `external_key` |
| 400 | bad_external_key | external_key 不可為空字串… | `external_key` 是空字串，不需要時請整個不要帶 |
| 400 | bad_external_keys | external_keys 必須是合法 JSON… | 上傳檔案時 `external_keys` 格式錯誤 |
| 400 | bad_mapping | mapping 必須是合法 JSON… | 上傳檔案時 `mapping` 格式錯誤 |
| 400 | bad_row_key | row_key「content」不能當列身分欄；可以用的欄位槽：… | `row_key` 不是 `title`、`source`、`note1`～`note10` 其中之一 |
| 400 | row_key_not_mapped | row_key「note5」在 mapping 裡沒有對應到任何來源欄… | `mapping` 沒有指定 `row_key` 那一欄來自哪一欄 |
| 400 | row_key_requires_mapping | row_key 只對帶 mapping 的 xlsx 有效… | 帶了 `row_key` 卻沒帶 `mapping` |
| 400 | too_many_import_files | 這次上傳的檔案有 201 筆，超過上限 200… | 一次超過 200 個檔案 |
| 404 | | 找不到這個資料集 | `dataset_id` 錯誤 |
| 409 | use_qa_import | 這是 QA 集，請用 QA 匯入：畫面請用「匯入問答」，資料 API 請用 /api/v1/datasets/{id}/qa/import… | 目標是 QA 集，請改用 [1-10](#1-10-上傳-qa-集) |
| 413 | upload_too_large | 檔案「x.pdf」超過上限 50 MB | 單檔超過 50 MB，或合計超過 200 MB。**排在前面、已經處理完的檔案仍會存進去** |

#### 單筆失敗（寫在 results 裡，HTTP 仍是 200）
| Code | Message | 說明 |
| --- | --- | --- |
| content_required | content 欄位不可為空 | 沒有 `content`，或只有空白 |
| unknown_slot | 未知的欄位槽：… | 欄位名稱打錯 |
| bad_external_key | external_key 必須是字串 | |
| bad_date_slot | 日期欄位槽的值不是合法的日期：… | 日期格式錯誤，見[日期格式](#日期格式) |
| date_out_of_filterable_range | | 日期超出 1677～2262 年 |
| bad_int_array_slot | | `tags` 不是逗號分隔的整數 |
| unknown_tag_code | | 值不在這一欄的標籤字典裡 |
| content_empty_after_conversion | 內容經 HTML 轉換後不剩任何文字… | 內容要逐字保留時請帶 `convert_html=false` |
| storage_exceeded | 儲存空間不足 | 帳號儲存空間用完，另外帶 `used_mb`、`limit_mb` |
| unknown_column | | xlsx 找不到 `mapping` 指定的欄名 |
| content_cell_required | | xlsx 有幾列的 `content` 是空的，`rows` 會列出是哪幾列 |
| external_key_unsupported | | 沒帶 mapping 的 xlsx 不能帶 `external_key` |
| row_key_invalid | 列身分欄「note3」每一列都要有值且不可重複：第 2 筆資料列（不含空白列）是空的；「K1」重複出現在… | `row_key` 那一欄有空白或重複的值，訊息會列出是哪幾列 |
| row_key_slot_in_use | 欄位槽「note3」已被這個租戶的標籤維度或時效設定使用… | 這個欄位在後台設成標籤或時效欄位了，請改用其他欄位當 `row_key` |
| import_busy | 這個檔案正在被資料健檢或另一筆上傳處理，請稍後再傳一次 | 稍等幾秒再傳一次 |
| （無） | 僅支援 .pdf / .docx / .xlsx | 不支援的檔案類型 |
| （無） | 無法解析 PDF 檔案：…／這個 PDF 有密碼保護… | 檔案損毀或加密 |
| （無） | 處理失敗。請提供關聯編號 … 給維運人員查詢詳情。 | 其他錯誤，請提供關聯編號給我們 |

### 注意事項
1. 每一個欄位最多 32,767 字。**pdf／docx 抽出的全文也算一個欄位**，約 50 頁以上的中文文件可能超過而失敗，請先分割檔案。
2. 掃描成圖片的 pdf 抽不到文字，仍會回成功，但內容是空的。
3. 用 API 建立的資料集，在後台只有租戶管理者能修改或刪除。
4. 上傳時是逐筆處理，資料量大時回應會比較久，請把 HTTP 用戶端的逾時設長一點。

---

## 2. 文字萃取 API（國家／時間）
從一段文字中萃取國家及／或時間。對應舊版的 `JsonUploadInputApi/ExtractCountryOrTime`。

### URL
Post https://&lt;your-host&gt;/api/extract/country-or-time

### 請求格式
| KEY | VALUE |
| --- | --- |
| Content-Type | application/json |
| X-API-Key | 你的 API 金鑰 |

### 請求資料範例
#### Layer 1
| KEY | VALUE |
| --- | --- |
| body | json 格式，範例 |
| | { |
| | "text": "2024年3月15日，美國總統在白宮發表演說", |
| | "mode": 3, |
| | "time_reference": "2024-03-15 10:00:00" |
| | } |

#### Layer 2
| KEY | 必填 | VALUE |
| --- | --- | --- |
| text | 是 | 要分析的文字，去掉頭尾空白後 2～5000 字 |
| mode | 是 | 萃取模式，**數字** `1`、`2` 或 `3`（舊版是字串） |
| time_reference | 否 | 發文時間參考，最多 200 字。提供的話可以更準確地判斷「明天」「下週三」這類相對時間 |

### Mode 說明
| Mode | 功能說明 | 回傳內容 |
| --- | --- | --- |
| 1 | 只萃取國家 | country（國家或「無」）<br>time 為 null |
| 2 | 只萃取時間 | time（時間或「無」）<br>country 為 null |
| 3 | 同時萃取國家和時間 | country（國家或「無」）<br>time（時間或「無」） |

### curl 請求範例
```bash
curl -X POST "https://<your-host>/api/extract/country-or-time" \
  -H "Content-Type: application/json" \
  -H "X-API-Key: your_api_key" \
  -d '{"text":"2024年3月15日，美國總統在白宮發表演說","mode":3,"time_reference":"2024-03-15 10:00:00"}'
```
記得換掉 your_api_key

### 回應資料範例
#### 成功回應格式
```json
{"country": "美國", "time": "2024-03-15 00:00:00"}
```

> 與舊版不同：結果直接放在最外層，不再包在 `JsonData` 字串裡；欄位名稱改成小寫 `country`、`time`。

#### 回應內容說明
| KEY | VALUE |
| --- | --- |
| country | 萃取到的國家名稱，或「無」（mode 為 2 時是 null） |
| time | 萃取到的時間，格式 `yyyy-MM-dd HH:mm:ss`，或「無」（mode 為 1 時是 null）。只有年或月時，會取該月 2 日，例如 `2000-01-02 00:00:00` |

#### 回傳範例說明
1. **Mode = 1（只萃取國家）**
   ```json
   {"country": "美國", "time": null}
   ```
2. **Mode = 2（只萃取時間）**
   ```json
   {"country": null, "time": "2024-03-15 00:00:00"}
   ```
3. **Mode = 3（同時萃取）**
   ```json
   {"country": "美國", "time": "2024-03-15 00:00:00"}
   ```
4. **沒有找到資訊時**
   ```json
   {"country": "無", "time": "無"}
   ```

### 回應錯誤處理
除了[共通錯誤](#共通錯誤列表)，還可能出現：

| HTTP | Code | Message | 說明 |
| --- | --- | --- | --- |
| 400 | | text 長度必須在 2 到 5000 字之間 | |
| 400 | | mode 必須為 1(國家)/2(時間)/3(兩者) | |
| 400 | | time_reference 為 201 字，超過上限 200… | |
| 429 | extraction_exceeded | 萃取次數不足 | 本期萃取次數用完，回應是 `{"error": "萃取次數不足", "code": "extraction_exceeded"}`，**沒有 `Retry-After`** |
| 500 | | `Internal Server Error`（純文字） | 萃取過程失敗，請稍後重試 |

### 注意事項
1. `text` 長度是去掉頭尾空白後計算，必須在 2～5000 字之間。
2. `mode` 必須是數字 1、2 或 3。
3. `time_reference` 為選填，提供發文時間可以更準確地判斷相對時間。
4. 若萃取不到資訊，會回傳「無」而不是 null（在該 mode 需要回傳的欄位中）。
5. 時間格式不保證完全符合 `yyyy-MM-dd HH:mm:ss`，請在程式裡做好解析失敗的處理。
6. 每次呼叫會消耗一次萃取次數，**萃取不到或失敗也照扣**，請注意額度。

---

## 3. 術語表與別名表 API
更新「術語表」與「別名表」的內容。做法是**每次上傳完整的一份 Excel**，系統和線上內容比對後整張取代。

- 表要先在後台建立。API 只能更新內容，不能建立、刪除表，也不能改表名和查詢說明。
- 更新**立即生效**，不需要等背景處理，也不佔儲存空間。
- 內容和線上相同時不會寫入，可以放心每天上傳。
- **沒有還原功能**。第一次上傳前，請先用[讀取內容](#3-2-讀取內容)把現有內容存一份。

| 表 | 用途 | 一列是什麼 |
| --- | --- | --- |
| 術語表 | 問答時用詞條查定義 | 一個詞條和它的定義 |
| 別名表 | 把不同說法對應到同一個標準詞 | 一組「標準詞＋別名」。一個標準詞有三個別名就寫三列 |

### 3-1. 列出表與編號

#### URL
Get https://&lt;your-host&gt;/api/v1/glossaries（術語表）

Get https://&lt;your-host&gt;/api/v1/aliases（別名表）

#### curl 請求範例
```bash
curl "https://<your-host>/api/v1/glossaries" -H "X-API-Key: your_api_key"
```

#### 回應資料範例
術語表：
```json
[{"id": 12, "name": "聯絡電話", "entry_count": 5, "updated_at": "2026-10-13T07:32:26.463082+00:00"}]
```

別名表：
```json
[{"id": 5, "name": "貨品俗稱", "entry_count": 192, "alias_count": 239, "updated_at": "2026-08-22T00:23:56.550345+00:00"}]
```

| KEY | VALUE |
| --- | --- |
| id | 表的編號，上傳時要用。改表名或更新內容都不會變，刪掉重建才會換新 |
| name | 表名 |
| entry_count | 術語表是詞條數；別名表是標準詞的數量 |
| alias_count | 別名表才有：別名的數量 |
| updated_at | 最後更新時間（UTC） |

> **術語表和別名表各自編號**：術語表 5 號和別名表 5 號是不同的表。

---

### 3-2. 讀取內容

#### URL
Get https://&lt;your-host&gt;/api/v1/glossaries/{table_id}/entries

Get https://&lt;your-host&gt;/api/v1/aliases/{table_id}/entries

#### curl 請求範例
```bash
curl "https://<your-host>/api/v1/glossaries/12/entries" -H "X-API-Key: your_api_key"
```

#### 回應資料範例
一次回傳整張表，不分頁。

術語表：
```json
{"id": 12, "name": "聯絡電話", "entries": [{"term": "證書申請", "definition": "請撥分機 793"}]}
```

別名表：
```json
{"id": 5, "name": "貨品俗稱", "entries": [{"canonical": "行動電話", "aliases": ["手機", "大哥大"]}]}
```

---

### 3-3. 上傳術語表

#### URL
Post https://&lt;your-host&gt;/api/v1/glossaries/{table_id}/import

#### 請求格式
| KEY | VALUE |
| --- | --- |
| Content-Type | multipart/form-data |
| X-API-Key | 你的 API 金鑰 |

#### 請求資料範例
| KEY | VALUE |
| --- | --- |
| file | 要上傳的檔案，**一次一個**，只收 `.xlsx`，最大 50 MB |
| term_col | 詞條那一欄的欄名，必填。每格最多 200 字 |
| definition_col | 定義那一欄的欄名，必填。每格最多 2,000 字 |

另外可以帶下列選填欄位，**3-4 上傳別名表也相同**：

| KEY | VALUE |
| --- | --- |
| dry_run | 填 `true` 只比對、不寫入，用來先看會改哪些。預設 `false` |
| expected_name | 這張表應該叫什麼名字，和線上表名不符就拒收。**建議每次都帶**，避免編號填錯蓋掉別張表 |
| max_removal_ratio | 大量刪除的門檻，0～1，預設 `0.2`（20%）。內容穩定的表建議調嚴，例如 `0.02` |
| allow_mass_removal | 預設 `false`。確認真的要刪那麼多時，才帶 `true` 重送 |
| sheet_name | 工作表名稱，預設第一張 |
| header_rows | 表頭佔幾列，1～10，預設 1。大於 1 時欄名要用全形斜線串起來，例如 `聯絡／電話` |

#### curl 請求範例
```bash
curl -X POST "https://<your-host>/api/v1/glossaries/12/import" \
  -H "X-API-Key: your_api_key" \
  -F "file=@聯絡電話.xlsx" \
  -F "term_col=詞條" \
  -F "definition_col=定義" \
  -F "expected_name=聯絡電話" \
  -F "dry_run=true"
```
看過差異沒問題後，拿掉 `dry_run` 再送一次。記得換掉 your_api_key 與表的編號。

---

### 3-4. 上傳別名表

#### URL
Post https://&lt;your-host&gt;/api/v1/aliases/{table_id}/import

#### 請求資料範例
請求格式與選填欄位同 [3-3](#3-3-上傳術語表)，必填的兩欄改成：

| KEY | VALUE |
| --- | --- |
| canonical_col | 標準詞那一欄的欄名，必填。每格最多 200 字 |
| alias_col | 別名那一欄的欄名，必填。每格最多 200 字，**一格只放一個別名** |

Excel 範例：

| 標準詞 | 別名 |
| --- | --- |
| 行動電話 | 手機 |
| 行動電話 | 大哥大 |

同一個標準詞的各列會自動合併，不必排在一起，每個標準詞最多 50 個別名。

#### curl 請求範例
```bash
curl -X POST "https://<your-host>/api/v1/aliases/5/import" \
  -H "X-API-Key: your_api_key" \
  -F "file=@貨品俗稱.xlsx" \
  -F "canonical_col=標準詞" \
  -F "alias_col=別名" \
  -F "expected_name=貨品俗稱"
```

---

### 3-5. 上傳規則與回應

#### 怎麼判斷新增、修改、刪除
| | 用什麼認出同一筆 | 新增 | 修改 | 刪除 |
| --- | --- | --- | --- | --- |
| 術語表 | 詞條 | 線上沒有這個詞條 | 詞條相同、定義不同 | 線上有、檔案沒有 |
| 別名表 | 「標準詞＋別名」這一組 | 線上沒有這一組 | 沒有這一類，改一個別名算一刪一增 | 線上有、檔案沒有 |

> **檔案裡沒有的就會被刪除**，每次都要上傳完整的一份，不能只送有變動的幾筆。

列的順序、前後空白、換行格式不同，不算修改。

#### 檔案規則
有任何一列不符合，**整份都不處理**，線上內容不動，並列出是哪幾列。

- 指定的兩欄每一列都要有值。
- **詞條、標準詞、別名必須是文字格**，數字格會被拒收。因為 Excel 把 `09021000007` 存成數字時會變成 `9021000007`，成了另一個詞。用程式產生 Excel 時，請把值寫成字串。術語表的定義可以是數字格。
- 詞條不可重複；別名表裡同一組「標準詞＋別名」不可重複。
- 一張表最多 20,000 筆（別名表算標準詞的數量）。

#### 大量刪除的防呆
要刪除的筆數**超過**線上筆數的 20%（或你帶的 `max_removal_ratio`）時，整份不處理，回 409 `table_mass_removal`。這是為了防止匯出時漏撈資料、上傳後大量詞條消失。剛好等於門檻不會被擋。別名表以「標準詞＋別名」的組數計算。

確認不是漏資料、真的要刪那麼多時，加 `allow_mass_removal=true` 重送。

#### 回應資料範例
成功時 HTTP 200：
```json
{
  "id": 12,
  "name": "聯絡電話",
  "dry_run": false,
  "written": true,
  "entry_count": 6,
  "changes": {
    "added": 1, "removed": 0, "modified": 1, "unchanged": 4,
    "added_items": ["帳號申請"], "removed_items": [], "modified_items": ["證書申請"],
    "truncated": false
  },
  "blocked_by": []
}
```

| KEY | VALUE |
| --- | --- |
| written | 這次有沒有寫入。內容和線上相同，或是試跑時，都是 `false` |
| entry_count | 檔案裡的筆數（別名表是標準詞的數量） |
| changes | 新增、刪除、修改、未變各幾筆，以及前三類的清單。每類最多列 500 個，超過時 `truncated` 是 `true`。別名表以「標準詞＋別名」的組數計算，清單的每一項是 `{"canonical": "行動電話", "alias": "手機"}` |
| blocked_by | 試跑才會有值：`["mass_removal"]` 代表正式上傳時會被大量刪除防呆擋下 |

> 試跑不會檢查下方「code 是空的」那幾種 400，所以試跑通過，正式上傳仍可能被拒收。被拒收時線上內容不變。

#### 回應錯誤處理
任何錯誤都不會只更新一部分。

| HTTP | Code | Message | 說明 |
| --- | --- | --- | --- |
| 400 | only_xlsx | 僅支援 .xlsx 檔案 | |
| 400 | table_columns_required | 兩個欄名皆為必填，而且不能是同一欄 | |
| 400 | table_column_not_found | 檔案裡找不到這些欄：… | 訊息會列出檔案實際有哪些欄名 |
| 400 | table_file_invalid | | 檔案沒有資料、找不到工作表或檔案損毀 |
| 400 | table_cell_blank | 「詞條」有 2 列是空的，整批未處理，請補齊後再上傳 | `rows` 列出是哪幾列，最多 500 個（資料中間沒有整列空白時，就是 Excel 左邊的列號）。以下有列號的錯誤都相同 |
| 400 | table_cell_not_text | 「詞條」有 2 列不是文字格，整批未處理… | 有 `rows`，見[檔案規則](#檔案規則) |
| 400 | table_cell_too_long | 「定義」有 1 列超過 2000 字的上限，整批未處理 | 有 `rows` |
| 400 | table_row_duplicated | 有 1 列與前面的列重複，整批未處理，請移除重複後再上傳 | 有 `rows` |
| 400 | table_too_many_aliases | 有標準詞的別名超過 50 個，多出 3 列，整批未處理 | 有 `rows` |
| 400 | table_too_many_entries | | 超過 20,000 筆 |
| 400 | （無） | 例如：別名 '手機' 在第 1 筆指向 '行動電話'、在第 3 筆指向 '智慧型手機'——同一張表內必須自洽 | 內容互相衝突，`detail` 是一句文字，會寫出是哪一筆。常見原因：同一個別名對到兩個標準詞、一個別名同時是另一筆的標準詞、別名和自己的標準詞相同，或忽略大小寫、全半形與結尾標點後變成重複 |
| 404 | | 找不到這張術語表／找不到別名表 | 編號錯誤，或把術語表的編號用在別名表 |
| 409 | table_name_mismatch | 這個編號的表名是「…」，與 expected_name「…」不符，未處理 | 編號填錯，或表在後台改過名字 |
| 409 | table_mass_removal | 這次上傳會刪掉 3 筆：線上有 6 筆，刪除 50.0%，超過 20% 的防呆門檻，整批未處理… | 見[大量刪除的防呆](#大量刪除的防呆) |
| 409 | table_write_busy | 這張表有另一次上傳正在進行，請稍後重送 | 同一張表同時只能有一次上傳 |
| 413 | upload_too_large | | 檔案超過 50 MB |
| 502 | （無） | GufoRAG 呼叫失敗…。請提供關聯編號 … | 背景系統暫時失敗，請稍後重送同一份檔案 |

#### 每天自動更新的建議做法
1. 用 [3-1](#3-1-列出表與編號) 查一次編號，和表名一起寫進程式設定，每次上傳都帶 `expected_name`。
2. 第一次先帶 `dry_run=true`，確認 `changes` 符合預期再正式上傳。
3. 每天上傳完整的一份，把回應的 `changes` 記下來。
4. 上傳後，後台畫面上改過的內容會被檔案蓋掉，**請改在來源端修改**。反過來，後台若有人開著舊畫面再存檔，也會蓋掉剛上傳的內容。

---

## 4. 對話 API
讓你自己的網頁或程式向問答機器人提問。回答用的資料集、模型、提示詞都由後台「設定 → 對話設定」決定，用的是**前台預設**的設定檔，呼叫時不能指定。

| 做法 | 適合 |
| --- | --- |
| [嵌入小工具](#4-6-嵌入小工具) | 網頁要一個現成的對話視窗，不想自己接 API |
| [串流問答](#4-2-串流問答) | 自己做畫面，答案要逐字顯示 |
| [一次回傳問答](#4-3-一次回傳問答) | 伺服器端程式，或不需要逐字顯示 |

### 4-1. 嵌入金鑰
對話 API 用的是**嵌入金鑰**（`wgt_` 開頭），放在 `X-Widget-Token` 標頭。其他章節用的 API 金鑰（`sk_` 開頭）不能用來對話，會收到 401。

| | 嵌入金鑰 | API 金鑰 |
| --- | --- | --- |
| 開頭 | `wgt_` | `sk_` |
| 標頭 | `X-Widget-Token` | `X-API-Key` |
| 用途 | 對話 API | 資料上傳、萃取、術語表與別名表、歷史對話下載 |
| 能不能放在網頁前端 | 可以，靠允許網域限制 | **不可以** |

產生方式：租戶管理者到後台「設定 → 嵌入金鑰管理」，填名稱與**允許網域**後產生。

允許網域是必填，一行一個，格式是 `https://網域`（可帶埠號），不可以帶路徑。系統用請求的 `Origin` 標頭比對，沒有 `Origin` 時改看 `Referer`：

- **從網頁呼叫**：瀏覽器會自動帶 `Origin`，不用另外處理。網頁的網域要在允許清單裡。可以跨網域呼叫。
- **從伺服器端呼叫**：要**自己帶 `Origin` 標頭**，值是允許網域的其中一個，否則會收到 403。

撤銷金鑰後，用它的網頁會立即停止回答，而且不能復原，只能換一把新的。

#### 請求次數與額度
| 項目 | 說明 |
| --- | --- |
| 請求次數 | 預設每分鐘 600 次，整個帳號的嵌入金鑰合計，和 API 金鑰的次數分開算。超過回 429 `rate_limited` |
| 問答次數 | 每問一題扣一次，額度依貴帳號的方案。**開始處理後就算失敗也不退還**，請不要自動連續重試。用完回 429 `quota_exceeded` |

---

### 4-2. 串流問答

#### URL
Post https://&lt;your-host&gt;/api/public/ask

#### 請求格式
| KEY | VALUE |
| --- | --- |
| Content-Type | application/json |
| X-Widget-Token | 你的嵌入金鑰 |
| Origin | 允許網域的其中一個（瀏覽器會自動帶，伺服器端要自己帶） |

#### 請求資料範例
```json
{
  "query": "請問服務時間？",
  "room_ref": null
}
```

| KEY | VALUE | 必填 |
| --- | --- | --- |
| query | 問題，不可空白，最多 2000 字 | 是 |
| room_ref | 接續對話用，填上一題回傳的 `room_ref`。不帶或 `null` 代表開始新對話 | 否 |

只收這兩個欄位，**多帶其他欄位會回 422**。

#### curl 請求範例
```bash
curl -N -X POST "https://<your-host>/api/public/ask" \
  -H "X-Widget-Token: your_embed_key" \
  -H "Origin: https://www.example.com" \
  -H "Content-Type: application/json" \
  --data-binary @question.json
```

#### 回應資料範例
成功時 `Content-Type` 是 `text/event-stream`。每筆事件是一行 `data: ` 加 JSON，事件之間隔一個空行：

```
data: {"chunk_type": "message", "content": "服務時間是", "data": {}}

data: {"chunk_type": "message", "content": "週一至週五 9:00–18:00。[[1]]", "data": {}}

data: {"chunk_type": "chat_room", "content": "", "data": {"search_results": [{"source_no": 1, "doc_name": "服務時間", "data_source": "常見問題.xlsx", "score": 0.92}], "suggest_questions": ["假日有服務嗎？"], "log_ref": "…", "room_ref": "…"}}

data: {"chunk_type": "end", "content": "", "data": {}}
```

依 `chunk_type` 處理：

| chunk_type | 內容 | 怎麼處理 |
| --- | --- | --- |
| message | `content` 是一小段答案 | 依序接起來就是完整答案，格式是 Markdown |
| chat_room | `data` 是這一題的附帶資料，見下表 | 存下 `log_ref` 和 `room_ref` |
| end | 結束。答案被內容政策擋下時，`data.blocked` 是 `true` | 可忽略，以連線結束為準 |
| error | `content` 是錯誤訊息，含關聯編號 | 顯示錯誤。已經收到的答案可能不完整 |
| status、agent_tool_call、agent_tool_result | 處理進度 | 可忽略 |

請忽略不認得的 `chunk_type` 和欄位。

`chat_room` 的 `data`：

| KEY | VALUE |
| --- | --- |
| room_ref | 接續對話用。下一題放進請求的 `room_ref`，**每次都換成最新的一個** |
| log_ref | 這一題的代號，[評分](#評分)與[分享](#分享)要用 |
| search_results | 答案參考的來源，見下表。可能是空的 |
| suggest_questions | 建議的下一個問題（字串陣列）。後台沒開啟時是空的 |
| answer_source | `qa_direct` 代表答案直接取自 QA 集；`null` 代表由模型產生 |
| grounding_no_answer | `true` 代表資料裡找不到答案 |

`search_results` 每一筆：

| KEY | VALUE |
| --- | --- |
| source_no | 來源編號，對應答案裡的 `[[1]]` 標記 |
| doc_name | 文件名稱 |
| data_source | 來源檔名，可能是空字串 |
| score | 相關程度分數 |
| document_id | 文件編號（64 字元的字串），可用來辨識是不是同一份文件 |
| chunk_index | 命中這份文件的第幾段，從 0 開始 |
| search_mode | 這次使用的檢索方式，例如 `hybrid`。請不要依它的值寫判斷 |
| last_modified | 這筆資料的更新時間，ISO 8601 格式、含時區。可能是 `null` |

> 本章的回應範例只列出前四個欄位，實際回應每筆都會有上面這些欄位。用不到的可以忽略。

> 答案裡的 `[[1]]` 是引用標記，數字對應 `source_no`。前端可以換成來源連結；不需要的話請自行移除，不要直接顯示給使用者。

#### 網頁前端範例（JavaScript）
**不能用 `EventSource`**，它不支援 POST，也不能帶標頭。請用 `fetch` 讀串流：

```javascript
const BASE_URL = "https://<your-host>";
const EMBED_KEY = "your_embed_key";
let roomRef = null; // 接續對話用，開始新對話時設回 null

async function ask(query, onText) {
  const resp = await fetch(`${BASE_URL}/api/public/ask`, {
    method: "POST",
    headers: { "Content-Type": "application/json", "X-Widget-Token": EMBED_KEY },
    body: JSON.stringify({ query, room_ref: roomRef }),
  });

  // 還沒開始回答就失敗時，回的是一般 JSON，不是串流
  if (!(resp.headers.get("content-type") || "").includes("text/event-stream")) {
    const body = await resp.json().catch(() => ({}));
    throw new Error(`HTTP ${resp.status}: ${JSON.stringify(body)}`);
  }

  const reader = resp.body.getReader();
  const decoder = new TextDecoder();
  let buffer = "";
  let answer = "";
  let info = {};

  const handle = (frame) => {
    if (!frame.startsWith("data:")) return;
    const chunk = JSON.parse(frame.slice(5));
    if (chunk.chunk_type === "message") {
      answer += chunk.content;
      onText(answer); // 每收到一段就更新畫面
    } else if (chunk.chunk_type === "chat_room") {
      info = chunk.data;
      if (info.room_ref) roomRef = info.room_ref;
    } else if (chunk.chunk_type === "error") {
      throw new Error(chunk.content);
    }
  };

  while (true) {
    const { done, value } = await reader.read();
    buffer += done ? decoder.decode() : decoder.decode(value, { stream: true });
    const frames = buffer.split("\n\n");
    buffer = frames.pop(); // 最後一段可能還沒收完，留到下一次
    frames.forEach(handle);
    if (done) break;
  }
  if (buffer.trim()) handle(buffer.trim());

  return { answer, sources: info.search_results || [], logRef: info.log_ref };
}
```

答案是模型產生的 Markdown，轉成 HTML 顯示前**請先過濾不安全的標籤**，避免 XSS。

---

### 4-3. 一次回傳問答
處理完才一次回傳，請求格式與[串流問答](#4-2-串流問答)完全相同。回答可能需要數十秒，逾時請設長一點。

#### URL
Post https://&lt;your-host&gt;/api/public/faq

#### curl 請求範例
```bash
curl -X POST "https://<your-host>/api/public/faq" \
  -H "X-Widget-Token: your_embed_key" \
  -H "Origin: https://www.example.com" \
  -H "Content-Type: application/json" \
  --data-binary @question.json
```

#### 回應資料範例
```json
{
  "answer": "服務時間是週一至週五 9:00–18:00。[[1]]",
  "sources": [
    {
      "source_no": 1,
      "doc_name": "服務時間",
      "data_source": "常見問題.xlsx",
      "score": 0.92,
      "document": {"title": "服務時間", "content": "週一至週五 9:00–18:00", "search": "週一至週五 9:00–18:00"}
    }
  ],
  "log_ref": "…",
  "room_ref": "…"
}
```

| KEY | VALUE |
| --- | --- |
| answer | 完整答案（Markdown），一樣含 `[[1]]` 引用標記 |
| sources | 答案參考的來源，欄位同 `search_results` |
| sources[].document | **只有這支 API 有**：來源的內容。`search` 是命中的那一段原文，其餘是上傳資料時的欄位（`title`、`content`、`note1` 等） |
| log_ref、room_ref | 同串流問答。可能是 `null` |

這支 API 不回傳建議問題。

> `document` 會包含該筆資料的備註欄。若備註有不想公開的內容，請不要把 `sources` 原樣轉給使用者。

---

### 4-4. 評分、分享、歡迎語
都要帶 `X-Widget-Token`，網域規則相同。

#### 評分
Post https://&lt;your-host&gt;/api/public/rating/{log_ref}

```json
{"rating": "up", "feedback": "回答很清楚"}
```

| KEY | VALUE | 必填 |
| --- | --- | --- |
| rating | `up`（好評）或 `down`（負評） | 是 |
| feedback | 文字意見，最多 2000 字 | 否 |

HTTP 200 就是成功。

#### 分享
Post https://&lt;your-host&gt;/api/public/share

```json
{"log_ref": "…"}
```

回傳 `{"token": "shr_…"}`，分享網址是 `https://<your-host>/shared/{token}`。**拿到網址的人不用登入就能看到這一題的問題和答案。**同一題重複分享會拿到同一個網址。

#### 歡迎語
Get https://&lt;your-host&gt;/api/public/welcome

回傳 `{"content": "…"}`，是後台設定的開場白；沒設定時回系統預設的一句。

---

### 4-5. 對話錯誤列表
開始回答前的錯誤，會回對應的 HTTP 狀態碼和 JSON。串流開始後才出錯時，**HTTP 已經是 200**，要看有沒有 `error` 事件。

| HTTP | Code | 說明 | 建議處理 |
| --- | --- | --- | --- |
| 400 | | 對話參照無效：`room_ref` 不正確 | 清掉 `room_ref`，重新開始對話 |
| 400 | | 檢索過濾條件組不出來 | 請管理者檢查後台的標籤過濾設定 |
| 401 | | 沒帶嵌入金鑰、金鑰錯誤或已撤銷 | 檢查 `X-Widget-Token` |
| 403 | | 這個來源網域不在允許清單裡 | 檢查允許網域；伺服器端呼叫檢查 `Origin` |
| 403 | account_frozen、disclaimer_required、subscription_expired | 帳號目前不能使用，見[共通錯誤列表](#共通錯誤列表) | 請管理者處理 |
| 403 | tenant_feature_disabled | 帳號沒有開通問答功能（分享則是沒有開通歷史紀錄） | 請管理者處理 |
| 404 | | 評分、分享：`log_ref` 不正確 | 使用該題回傳的 `log_ref` |
| 409 | no indexes | 帳號還沒有任何資料集 | 請管理者建立資料集 |
| 409 | no datasets selected | 前台預設的設定檔沒有選任何資料集 | 請管理者到「對話設定」選資料集 |
| 409 | chat_config_rejected | 對話設定有欄位不合法，訊息會指出是哪一欄 | 請管理者修正後重新儲存 |
| 409 | upstream_rejected | 只有一次回傳問答：這個請求無法處理 | 清掉 `room_ref` 再試一次，仍失敗請回報 |
| 422 | | 問題空白、超過 2000 字，或帶了不支援的欄位 | 修正請求 |
| 429 | rate_limited | 請求太頻繁 | 依 `Retry-After` 秒數等待後重試 |
| 429 | quota_exceeded | 問答次數用完 | **重試沒有用**，請管理者處理 |
| 429 | upstream_rate_limited | 只有一次回傳問答：系統當日用量已滿 | 稍後再試 |
| 502 | chat_error 或無 | 背景系統失敗 | 稍後再試，持續發生請提供關聯編號回報 |
| 503 | upstream_unavailable 或無 | 背景系統暫時連不上 | 依 `Retry-After` 秒數等待後重試 |

---

### 4-6. 嵌入小工具
不想自己接 API 時，在網頁的 `</body>` 前貼上這一行，就會出現完整的對話視窗：

```html
<script src="https://<your-host>/widget.js" data-widget-token="your_embed_key" defer></script>
```

| 屬性 | 說明 | 必填 |
| --- | --- | --- |
| data-widget-token | 嵌入金鑰。網頁的網域要在允許清單裡 | 是 |
| data-title | 視窗標題 | 否 |
| data-lang | 介面語言：`en` 是英文，其他值或不填是繁體中文 | 否 |

網站若有設定 CSP（內容安全政策），要加上下列來源，否則視窗的樣式或圖示會被瀏覽器擋下：

| 指令 | 要允許的來源 |
| --- | --- |
| script-src | `https://<your-host>` |
| connect-src | `https://<your-host>` |
| img-src | `https://<your-host>`、`data:` |
| style-src | `'unsafe-inline'` |

---

### 4-7. 與舊版對照
舊版的 `CompletionBot` 對話 API **不能只換金鑰**，網址、請求和回應格式都不同。

| | 舊版 | 新版 |
| --- | --- | --- |
| 金鑰 | `ApiKey`，放在請求內容，和上傳共用一把 | 嵌入金鑰，放在 `X-Widget-Token` 標頭，另有允許網域 |
| 請求格式 | 表單欄位 `jsonChatRoomVM`，裡面是 JSON 字串 | 直接送 JSON |
| 問題 | `ChatLogs` 最後一筆的 `HumanContent` | `query` |
| 問題長度 | 3～3000 字 | 1～2000 字 |
| 接續對話 | `LogChatLogHistorySN`（數字） | `room_ref`（字串，每次換成最新的） |
| 串流問答 | 兩步：POST `SimplifiedStreamingFAQ` 取得編號，再 GET `SimplifiedStreamingFAQ/{編號}` | 一步：POST `/api/public/ask` |
| 串流內容 | 每筆是一段文字，以 `"[END]"` 結束 | 每筆是 JSON 事件，連線結束就是結束 |
| 一次回傳 | `SimplifiedFAQ`，答案在 `JsonData` 裡的 `ChatLogs` 最後一筆 `AIContent` | `/api/public/faq` 的 `answer` |
| 答案格式 | `ResponseFormat` 可選 Markdown 或 HTML | 只有 Markdown |
| 來源 | `RequireSearchResults` 設為 1 才回 `SearchResults` | 固定回傳；要來源內文請用 `/api/public/faq` |
| 指定資料集或設定檔 | `jsonFolders`、`jsonCollections`、`SettingProfileSN` | 不能指定，由後台前台預設的設定檔決定 |
| 評分 | PATCH `SimplifiedRating`，`RatingType` 1 好評、2 負評、3 無意見 | POST `/api/public/rating/{log_ref}`，`up`、`down`，沒有無意見 |
| 錯誤 | 多半是 HTTP 400 加數字代碼 | 依狀態碼區分，見[對話錯誤列表](#4-5-對話錯誤列表) |
---

## 5. 歷史對話下載 API
下載帳號裡的歷史問答，內容和後台「歷史紀錄」頁的匯出相同。

- 範圍是**整個帳號**的問答，包含前台訪客和後台人員的提問，不能只下載某一位使用者的。
- 批次回歸測試產生的問答不包含在內。
- 帳號要開通「歷史紀錄」功能。

> 回應包含使用者的提問原文，可能有個人資料，請妥善保存下載的檔案。

### 5-1. 下載歷史對話

#### URL
Get https://&lt;your-host&gt;/api/v1/history/export

#### 請求參數
參數放在網址的查詢字串。

| KEY | 必填 | VALUE |
| --- | --- | --- |
| start_time | 是 | 起始時間（含），見[時間格式](#時間格式) |
| end_time | 是 | 結束時間（含）。晚於現在時以現在為準 |
| format | 否 | `csv`（預設）、`xlsx`、`jsonl`，差別見[檔案格式](#檔案格式) |
| keyword | 否 | 只要提問或回答含這段文字的，至少 2 個字 |
| tag | 否 | 提問來源：`frontend`（前台）、`backend`（後台）、`ab_test`（AB 測試）。**填錯不會報錯**，只會查不到資料 |
| rating_type | 否 | 滿意度：`positive`（讚）、`negative`（倒讚）、`unrated`（未評分） |
| answer_source | 否 | 答案來源：`qa_direct`（QA 直答）、`generated`（模型生成） |
| with_header | 否 | `true` 時在 CSV 最前面加一段統計（區間、製表時間、筆數、滿意度）和一行空白，之後才是欄名。只能搭配 `csv` |

帶了表格以外的參數會回 422，不會被忽略。

##### 時間格式
ISO 8601，例如 `2026-12-01T00:00:00+08:00`。

- **沒寫時區就當成 UTC**，和台北時間差 8 小時，建議一律寫上 `+08:00`。
- `+` 在網址裡要編碼成 `%2B`，否則會收到 400「時間格式錯誤」。用程式的參數功能（例如 `requests` 的 `params`）會自動編碼。
- 只寫日期等於那一天的 00:00。要包含 12 月 31 日整天，請寫 `2026-12-31T23:59:59+08:00`。

##### 限制
| 項目 | 上限 |
| --- | --- |
| 一次的時間區間 | 31 天 |
| 最早的起始時間 | 366 天前 |
| 一次的筆數 | `csv`、`jsonl` 50,000 筆；`xlsx` 5,000 筆 |
| 請求次數 | 每分鐘 6 次，和後台頁面的匯出合併計算 |

筆數和請求次數是系統統一的設定，不分帳號。

#### curl 請求範例
```bash
curl -G "https://<your-host>/api/v1/history/export" \
  -H "X-API-Key: your_api_key" \
  --data-urlencode "start_time=2026-12-01T00:00:00+08:00" \
  --data-urlencode "end_time=2026-12-07T23:59:59+08:00" \
  --data-urlencode "format=jsonl" \
  -o history.jsonl
```

#### 回應資料範例
成功時回應內容就是檔案本身，不是 JSON 包裝。失敗時才是 JSON，**請先看 HTTP 狀態碼再存檔**。

##### 檔案格式
| format | Content-Type | 說明 |
| --- | --- | --- |
| csv | `text/csv; charset=utf-8` | 一列一則問答，可以直接用 Excel 開。檔案開頭有 BOM，用程式讀請以 `utf-8-sig` 解碼 |
| xlsx | `application/vnd.openxmlformats-officedocument.spreadsheetml.sheet` | 四張工作表：對話、執行步驟、工具呼叫、搜尋結果，用「對話編號」對應 |
| jsonl | `application/x-ndjson` | 一行一則問答的 JSON，欄位最完整，**給程式讀建議用這個** |

三種格式都是新的在前。

區間內沒有資料時一樣回 200：`csv` 和 `xlsx` 只有欄名，`jsonl` 是空檔案。

##### CSV 與 Excel「對話」工作表的欄位
| 欄位 | 說明 |
| --- | --- |
| 對話編號 | 一則問答的編號，不會重複 |
| 聊天室編號 | 同一段連續對話的編號相同 |
| 使用者提問、AI回覆 | 問與答的全文 |
| 使用者類型 | 前台、後台、AB測試 |
| 滿意度、意見回饋 | 讚、倒讚，未評分是空白 |
| 對話時間、回覆時間 | UTC |
| 命中文件數、主要來源文件 | 搜尋找到的資料筆數、第一筆的檔名。**包含找到但沒有提供給 AI 的資料**，所以可能比 `jsonl` 的 `search_results` 多 |
| 是否誠實查無 | `否`、`是：查了沒有命中`、`未查：被規則擋下` |
| 答案來源 | QA 直答、模型生成 |
| 總Token、輸入Token、輸出Token | 用量 |
| 首字延遲(ms)、總延遲(ms) | 回應時間 |

另有對話模式、合規命中、執行步驟、QA 直答判定等欄位；帳號設定了歸因欄位時，會接在「是否誠實查無」後面。**請用欄名找欄位，不要用第幾欄**。

CSV 裡以 `=`、`+`、`-`、`@`、定位字元或歸位字元開頭的內容，前面會多一個單引號 `'`，避免 Excel 當成公式執行。需要原文請用 `jsonl`。

Excel 一格最多 32,767 字。「對話」工作表超過的內容會截斷，並在格子最後註明；另外三張工作表的長內容會分成多列，看「分段」欄。需要完整內容請用 `jsonl`。

##### jsonl 的主要欄位
```json
{"id": 1024, "chat_room_id": 356, "human_time": "2026-12-01T02:15:30+00:00", "human_content": "進口許可證怎麼申請？", "ai_content": "請至…", "tag": "frontend", "answer_source": null, "rating_type": "positive", "rating_feedback": null, "total_tokens": 5210, "search_results": [{"title": "進口須知", "content": "…"}]}
```

| KEY | VALUE |
| --- | --- |
| id | 對話編號 |
| chat_room_id | 聊天室編號 |
| human_time | 提問時間（UTC） |
| human_content、ai_content | 問與答的全文 |
| tag | `frontend`、`backend`、`ab_test` |
| answer_source | `qa_direct`＝QA 直答；`null`＝模型生成 |
| rating_type、rating_feedback | `positive`、`negative`，未評分是 `null`；使用者填的意見 |
| search_results | 提供給 AI 參考的資料，含標題與內容 |
| total_tokens、input_tokens、output_tokens | 用量 |

上表以外的欄位請忽略，不要因為多出欄位就當成錯誤。

如果最後一行是 `{"truncated": true, ...}`，代表超過筆數上限、資料不完整，請縮小區間重新下載。CSV 和 Excel 則是最後一列會有「資料未完整」的說明。

#### 回應錯誤處理
| HTTP | Code | Message | 說明 |
| --- | --- | --- | --- |
| 400 | | 匯出需指定 start_time 與 end_time | 兩個時間都要帶 |
| 400 | | 時間格式錯誤（需 ISO 格式） | 多半是 `+` 沒有編碼成 `%2B` |
| 400 | | 起始時間需早於現在 | |
| 400 | | 結束時間需晚於起始時間 | |
| 400 | | 只提供 31 日內的問答記錄下載 | 區間超過 31 天，請分段下載 |
| 400 | | 只提供一年內的問答記錄下載 | 起始時間太早 |
| 400 | | 此範圍資料量過大（…） | 超過筆數上限，請縮小區間，或把 `xlsx` 改成 `csv`、`jsonl` |
| 400 | | 這個範圍裡有單筆問答的內容超過上游一次能回傳的長度上限… | 請縮小區間，避開那一則問答 |
| 400 | | 關鍵字至少需要 2 個字（前後空白不計） | |
| 400 | | 統計表頭（with_header）只有 CSV 匯出支援… | `with_header=true` 只能搭配 `csv` |
| 403 | tenant_feature_disabled | 這個租戶沒有開通「history」功能 | 帳號沒有開通歷史紀錄 |
| 422 | | （欄位驗證失敗的形狀） | 參數名稱或值不對，看 `loc` 是哪一個 |
| 429 | rate_limited | 請求過於頻繁，請稍後再試 | 依 `Retry-After` 等待後重試 |
| 502 | | …失敗…。請提供關聯編號 … | 背景系統暫時失敗，請稍後重試 |

其他錯誤見[共通錯誤列表](#共通錯誤列表)。

`csv` 和 `jsonl` 是邊查邊傳，**下載到一半連線中斷時，已收到的部分不完整**，請整份重新下載。建議先存成暫存檔，收完再改成正式檔名（範例程式就是這樣做）。

#### 每天自動下載的建議做法
1. 每天下載前一天的 `jsonl`，用 `id` 當主鍵存進自己的資料庫。
2. **評分可能在問答之後才補上**。需要滿意度的話，每天改成下載最近 7 天，同一個 `id` 用新的蓋掉舊的。
3. 第一次要補歷史資料時，以 31 天為一段分次下載，每分鐘不要超過 6 次。
