// GufoFAQ API 的 C# 用戶端：資料上傳（含 QA 集）、文字萃取、術語表與別名表、對話、歷史對話下載。
// 只用 .NET 內建功能，不需要安裝套件。整個檔案可以直接複製到你的專案使用。
// 各支 API 的欄位與錯誤說明見 README.md。

using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

/// <summary>一題問答的結果。RoomRef 帶進下一題就能接續對話，LogRef 用來評分。</summary>
public sealed record AskResult(string Answer, JsonArray Sources, string? LogRef, string? RoomRef);

public sealed class GufoFaqClient : IDisposable
{
    private readonly HttpClient _http;
    private readonly string _baseUrl;
    private readonly string _apiKey;
    private readonly string _embedKey;
    private readonly string _embedOrigin;

    /// <param name="baseUrl">貴單位使用的網址，例如 https://your-host</param>
    /// <param name="apiKey">API 金鑰（sk_ 開頭）</param>
    /// <param name="embedKey">嵌入金鑰（wgt_ 開頭），只有對話 API 會用到</param>
    /// <param name="embedOrigin">該嵌入金鑰「允許網域」的其中一個</param>
    /// <param name="verifyTls">測試環境用自簽憑證時，可以暫時改成 false</param>
    public GufoFaqClient(string baseUrl, string apiKey, string embedKey = "", string embedOrigin = "", bool verifyTls = true)
    {
        _baseUrl = baseUrl.TrimEnd('/');
        _apiKey = apiKey;
        _embedKey = embedKey;
        _embedOrigin = embedOrigin;

        var handler = new HttpClientHandler();
        if (!verifyTls)
            handler.ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator;
        // 上傳是逐筆處理，資料量大時回應較久，逾時要設長一點
        _http = new HttpClient(handler) { Timeout = TimeSpan.FromMinutes(10) };
    }

    public void Dispose() => _http.Dispose();

    // ── 1. 資料上傳 API ──────────────────────────────────────────────────────

    /// <summary>建立資料集，回傳資料集編號；失敗回傳 null。</summary>
    public async Task<int?> CreateDatasetAsync(string name, string? description = null)
    {
        var data = await SendAsync(HttpMethod.Post, "/api/v1/datasets", JsonContent.Create(new { name, description }));
        if (data is null) return null;
        Console.WriteLine($"建立成功：id={data["id"]}  name={data["name"]}");
        return (int)data["id"]!;
    }

    /// <summary>列出帳號裡所有資料集。</summary>
    public async Task ListDatasetsAsync()
    {
        var data = await SendAsync(HttpMethod.Get, "/api/v1/datasets");
        if (data is null) return;
        // kind：file＝一般資料集（用 UploadRecordsAsync／UploadFilesAsync）；qa＝QA 集（用 ImportQaAsync）
        foreach (var ds in data.AsArray())
            Console.WriteLine($"id={ds!["id"]}  name={ds["name"]}  kind={ds["kind"]}  file_count={ds["file_count"]}");
    }

    /// <summary>刪除整個資料集（無法復原）。</summary>
    public async Task DeleteDatasetAsync(int datasetId)
    {
        var data = await SendAsync(HttpMethod.Delete, $"/api/v1/datasets/{datasetId}");
        if (data is not null) Console.WriteLine($"已刪除資料集 {data["deleted"]}");
    }

    /// <summary>上傳結構化資料，每一筆成為一份文件。整個請求不能超過 4 MB，資料量大時請分批。</summary>
    public async Task UploadRecordsAsync(int datasetId, IEnumerable<Dictionary<string, object?>> records, bool convertHtml = true)
    {
        var body = JsonContent.Create(new { records, convert_html = convertHtml });
        var data = await SendAsync(HttpMethod.Post, $"/api/v1/datasets/{datasetId}/records", body);
        if (data is not null) PrintResults(data);
    }

    /// <summary>上傳 pdf／docx／xlsx 檔案。</summary>
    /// <param name="mapping">只對 xlsx 有效，例如 { "title": ["問題"], "content": ["答案"] }，帶了就是每一列一筆</param>
    /// <param name="externalKeys">{ "檔名": "外部主鍵" }，帶了就會取代同主鍵的舊檔案</param>
    /// <param name="rowKey">哪一個欄位當每一列的身分，例如 note3。與 externalKeys 一起用時，每天整份上傳只會重算有變動的列</param>
    public async Task UploadFilesAsync(
        int datasetId,
        IEnumerable<string> paths,
        Dictionary<string, string[]>? mapping = null,
        Dictionary<string, string>? externalKeys = null,
        string? rowKey = null,
        int headerRows = 1)
    {
        using var form = NewForm();
        AddField(form, "header_rows", headerRows.ToString());
        if (mapping is not null) AddField(form, "mapping", JsonSerializer.Serialize(mapping));
        if (externalKeys is not null) AddField(form, "external_keys", JsonSerializer.Serialize(externalKeys));
        AddField(form, "row_key", rowKey);
        foreach (var path in paths) AddFile(form, "files", path);

        var data = await SendAsync(HttpMethod.Post, $"/api/v1/datasets/{datasetId}/files", form);
        if (data is not null) PrintResults(data);
    }

    /// <summary>
    /// 上傳一份 QA 集的 Excel（一次一個 .xlsx），每一列一題。
    /// 每天整份上傳、只重算有變動的題：同時帶 idCol、rowKey、externalKey，而且每天都用同一組。
    /// </summary>
    /// <param name="idCol">你那一側的題目編號欄</param>
    /// <param name="rowKey">編號存放的欄位，例如 note3</param>
    /// <param name="externalKey">這份檔固定的名字</param>
    /// <param name="allowMassRemoval">刪除超過上一版 20% 會被擋下（409 qa_mass_removal），確認不是漏資料時才帶 true 重送</param>
    public async Task ImportQaAsync(
        int datasetId,
        string path,
        string questionCol,
        string answerCol,
        string? idCol = null,
        string? rowKey = null,
        string? externalKey = null,
        bool allowMassRemoval = false,
        string? sheetName = null,
        int headerRows = 1,
        bool convertHtml = true)
    {
        using var form = NewForm();
        AddField(form, "question_col", questionCol);
        AddField(form, "answer_col", answerCol);
        AddField(form, "id_col", idCol);
        AddField(form, "row_key", rowKey);
        AddField(form, "external_key", externalKey);
        AddField(form, "allow_mass_removal", allowMassRemoval ? "true" : "false");
        AddField(form, "sheet_name", sheetName);
        AddField(form, "header_rows", headerRows.ToString());
        AddField(form, "convert_html", convertHtml ? "true" : "false");
        AddFile(form, "file", path);

        var data = await SendAsync(HttpMethod.Post, $"/api/v1/datasets/{datasetId}/qa/import", form);
        if (data is null) return;

        // replace_mode：incremental＝只重算有變動的題；rebuild＝整份重建；空白＝第一次上傳（新增）
        Console.WriteLine($"成功  檔案編號={data["file_id"]}  題數={data["data_count"]}  "
            + $"取代方式={data["replace_mode"]}  處理狀態={data["sync_state"]?["state"]}");
        if (data["row_changes"] is not JsonObject changes)
        {
            // 第一次上傳、上一版沒有帶編號，或換了編號欄位時算不出差異
            Console.WriteLine("  這次沒有可比對的上一版，不列出差異");
            return;
        }
        Console.WriteLine($"  新增 {changes["added"]} 題、刪除 {changes["removed"]} 題、"
            + $"修改 {changes["modified"]} 題、未變 {changes["unchanged"]} 題");
        PrintList("新增的編號", changes["added_ids"]);
        PrintList("刪除的編號", changes["removed_ids"]);
        PrintList("修改的編號", changes["modified_ids"]);
        if ((bool)changes["truncated"]!) Console.WriteLine("  （編號清單每類最多列 500 個，超過的沒有列出）");
    }

    /// <summary>列出資料集裡的每一份資料與檔案。</summary>
    public async Task ListRecordsAsync(int datasetId)
    {
        var data = await SendAsync(HttpMethod.Get, $"/api/v1/datasets/{datasetId}/records");
        if (data is null) return;
        foreach (var f in data["files"]!.AsArray())
            Console.WriteLine($"id={f!["id"]}  {f["filename"]}  type={f["file_type"]}  records={f["record_count"]}  {f["uploaded_at"]}");
    }

    /// <summary>刪除一份資料或一個檔案。fileId 是上傳時拿到的 doc／file_id。</summary>
    public async Task DeleteRecordAsync(int datasetId, int fileId)
    {
        var data = await SendAsync(HttpMethod.Delete, $"/api/v1/datasets/{datasetId}/records/{fileId}");
        if (data is not null) Console.WriteLine($"已刪除 {data["deleted"]}");
    }

    // ── 2. 文字萃取 API ──────────────────────────────────────────────────────

    /// <summary>萃取國家及／或時間。mode：1＝國家、2＝時間、3＝兩者。每次呼叫扣一次萃取次數。</summary>
    public async Task ExtractCountryOrTimeAsync(string text, int mode, string? timeReference = null)
    {
        var body = JsonContent.Create(new { text, mode, time_reference = timeReference });
        var data = await SendAsync(HttpMethod.Post, "/api/extract/country-or-time", body);
        if (data is null) return;
        Console.WriteLine("=== 萃取結果 ===");
        Console.WriteLine($"國家: {data["country"]}");
        Console.WriteLine($"時間: {data["time"]}");
    }

    // ── 3. 術語表與別名表 API ────────────────────────────────────────────────

    /// <summary>列出表與編號。kind："glossaries"＝術語表、"aliases"＝別名表，兩種各自編號。</summary>
    public async Task ListTablesAsync(string kind)
    {
        var data = await SendAsync(HttpMethod.Get, $"/api/v1/{kind}");
        if (data is null) return;
        foreach (var t in data.AsArray())
            Console.WriteLine($"id={t!["id"]}  name={t["name"]}  筆數={t["entry_count"]}  更新時間={t["updated_at"]}");
    }

    /// <summary>把整張表的內容存成 json 檔。上傳沒有還原功能，第一次上傳前請先存一份。</summary>
    public async Task BackupTableAsync(string kind, int tableId, string path)
    {
        var data = await SendAsync(HttpMethod.Get, $"/api/v1/{kind}/{tableId}/entries");
        if (data is null) return;
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // 中文照原樣寫，不轉成 \uXXXX
        };
        await File.WriteAllTextAsync(path, data.ToJsonString(options));
        Console.WriteLine($"已存檔：{data["name"]}  {data["entries"]!.AsArray().Count} 筆 → {path}");
    }

    /// <summary>上傳完整的一份術語表 Excel，整張取代。檔案裡沒有的詞條會被刪除。</summary>
    public Task ImportGlossaryAsync(int tableId, string path, string termCol, string definitionCol,
        string? expectedName = null, bool dryRun = false, double? maxRemovalRatio = null,
        bool allowMassRemoval = false, string? sheetName = null, int headerRows = 1) =>
        ImportTableAsync("glossaries", tableId, path, ("term_col", termCol), ("definition_col", definitionCol),
            expectedName, dryRun, maxRemovalRatio, allowMassRemoval, sheetName, headerRows);

    /// <summary>上傳完整的一份別名表 Excel（一列一個別名），整張取代。檔案裡沒有的會被刪除。</summary>
    public Task ImportAliasAsync(int tableId, string path, string canonicalCol, string aliasCol,
        string? expectedName = null, bool dryRun = false, double? maxRemovalRatio = null,
        bool allowMassRemoval = false, string? sheetName = null, int headerRows = 1) =>
        ImportTableAsync("aliases", tableId, path, ("canonical_col", canonicalCol), ("alias_col", aliasCol),
            expectedName, dryRun, maxRemovalRatio, allowMassRemoval, sheetName, headerRows);

    private async Task ImportTableAsync(
        string kind, int tableId, string path, (string Name, string Value) col1, (string Name, string Value) col2,
        string? expectedName, bool dryRun, double? maxRemovalRatio, bool allowMassRemoval, string? sheetName, int headerRows)
    {
        using var form = NewForm();
        AddField(form, col1.Name, col1.Value);
        AddField(form, col2.Name, col2.Value);
        AddField(form, "expected_name", expectedName); // 表名不符就拒收，避免編號填錯蓋掉別張表，建議都帶
        AddField(form, "dry_run", dryRun ? "true" : "false");
        AddField(form, "max_removal_ratio", maxRemovalRatio?.ToString(System.Globalization.CultureInfo.InvariantCulture));
        AddField(form, "allow_mass_removal", allowMassRemoval ? "true" : "false");
        AddField(form, "sheet_name", sheetName);
        AddField(form, "header_rows", headerRows.ToString());
        AddFile(form, "file", path);

        var data = await SendAsync(HttpMethod.Post, $"/api/v1/{kind}/{tableId}/import", form);
        if (data is null) return;

        var changes = data["changes"]!;
        var state = (bool)data["dry_run"]! ? "試跑，沒有寫入" : (bool)data["written"]! ? "已寫入" : "內容相同，沒有寫入";
        Console.WriteLine($"{data["name"]}：{state}");
        Console.WriteLine($"  新增 {changes["added"]}、刪除 {changes["removed"]}、修改 {changes["modified"]}、未變 {changes["unchanged"]}");
        PrintList("新增", changes["added_items"]);
        PrintList("刪除", changes["removed_items"]);
        PrintList("修改", changes["modified_items"]);
        if ((bool)changes["truncated"]!) Console.WriteLine("  （清單每類最多列 500 個，超過的沒有列出）");
        if (data["blocked_by"]!.AsArray().Any(x => (string?)x == "mass_removal"))
            Console.WriteLine("  注意：刪除比例超過門檻，正式上傳會被擋下");
    }

    // ── 4. 對話 API ──────────────────────────────────────────────────────────

    /// <summary>串流問答：邊收邊印。失敗回傳 null。每問一題扣一次問答次數。</summary>
    /// <param name="roomRef">帶上一題回傳的 RoomRef 就能接續對話，不帶則是新對話</param>
    public async Task<AskResult?> AskStreamAsync(string query, string? roomRef = null)
    {
        using var request = NewAskRequest("/api/public/ask", new { query, room_ref = roomRef });
        // ResponseHeadersRead：收到標頭就開始讀，不等整個回答結束
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        // 還沒開始回答就失敗時，回的是一般 JSON，不是串流
        if (!response.IsSuccessStatusCode || response.Content.Headers.ContentType?.MediaType != "text/event-stream")
        {
            await PrintErrorAsync(response);
            return null;
        }

        var answer = new StringBuilder();
        JsonNode? info = null;
        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(), Encoding.UTF8);
        while (await reader.ReadLineAsync() is { } line)
        {
            if (!line.StartsWith("data:", StringComparison.Ordinal)) continue;
            var chunk = JsonNode.Parse(line["data:".Length..])!;
            switch ((string?)chunk["chunk_type"])
            {
                case "message":
                    answer.Append((string?)chunk["content"]);
                    Console.Write((string?)chunk["content"]);
                    break;
                case "chat_room":
                    info = chunk["data"];
                    break;
                case "error": // 串流開始後才出錯：HTTP 已經是 200，只能從這裡得知
                    Console.WriteLine($"\n回答中斷：{chunk["content"]}");
                    return null;
            }
        }
        Console.WriteLine();

        var sources = info?["search_results"] as JsonArray ?? [];
        foreach (var s in sources) Console.WriteLine($"  [{s!["source_no"]}] {s["doc_name"]}");
        return new AskResult(answer.ToString(), sources, (string?)info?["log_ref"], (string?)info?["room_ref"]);
    }

    /// <summary>一次回傳問答：等處理完才回傳，Sources 另外帶來源內容（document）。失敗回傳 null。</summary>
    public async Task<AskResult?> AskOnceAsync(string query, string? roomRef = null)
    {
        using var request = NewAskRequest("/api/public/faq", new { query, room_ref = roomRef });
        var data = await SendAsync(request);
        if (data is null) return null;
        Console.WriteLine(data["answer"]);
        return new AskResult((string)data["answer"]!, data["sources"] as JsonArray ?? [],
            (string?)data["log_ref"], (string?)data["room_ref"]);
    }

    /// <summary>評分：rating 是 "up"（好評）或 "down"（負評），logRef 是問答回傳的值。</summary>
    public async Task RateAnswerAsync(string logRef, string rating, string? feedback = null)
    {
        using var request = NewAskRequest($"/api/public/rating/{Uri.EscapeDataString(logRef)}", new { rating, feedback });
        using var response = await _http.SendAsync(request);
        if (response.IsSuccessStatusCode) Console.WriteLine("評分成功");
        else await PrintErrorAsync(response);
    }

    // ── 5. 歷史對話下載 API ──────────────────────────────────────────────────

    /// <summary>下載一段時間的歷史對話並存檔，成功回傳 true。</summary>
    /// <param name="format">jsonl（給程式讀）、csv、xlsx</param>
    /// <param name="filters">選填的篩選條件 keyword、tag、rating_type、answer_source</param>
    public async Task<bool> ExportHistoryAsync(DateTimeOffset startTime, DateTimeOffset endTime, string path,
        string format = "jsonl", Dictionary<string, string>? filters = null)
    {
        var query = new Dictionary<string, string>(filters ?? [])
        {
            // DateTimeOffset 一定帶時區，不會被當成 UTC
            ["start_time"] = startTime.ToString("yyyy-MM-dd'T'HH:mm:sszzz", System.Globalization.CultureInfo.InvariantCulture),
            ["end_time"] = endTime.ToString("yyyy-MM-dd'T'HH:mm:sszzz", System.Globalization.CultureInfo.InvariantCulture),
            ["format"] = format,
        };
        // EscapeDataString 會把時間裡的「+」編成 %2B，沒有編碼會收到 400
        var queryString = string.Join("&", query.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));

        using var request = NewApiKeyRequest(HttpMethod.Get, $"/api/v1/history/export?{queryString}");
        // 檔案可能很大，邊收邊存，不整份放進記憶體
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        if (!response.IsSuccessStatusCode)
        {
            await PrintErrorAsync(response);
            return false;
        }

        // 先寫到暫存檔，收完才改名：中途斷線時不會留下一份看起來完整的檔案
        var part = path + ".part";
        await using (var file = File.Create(part))
            await response.Content.CopyToAsync(file);
        File.Move(part, path, overwrite: true);
        Console.WriteLine($"已存檔：{path}（{new FileInfo(path).Length:N0} bytes）");
        return true;
    }

    /// <summary>讀 jsonl 檔，一則問答一個物件。檔案不完整時丟出例外，避免把缺漏的資料當成全部。</summary>
    public static List<JsonObject> ReadHistory(string path)
    {
        var logs = new List<JsonObject>();
        foreach (var line in File.ReadLines(path))
        {
            var row = JsonNode.Parse(line)!.AsObject();
            if (row.ContainsKey("truncated"))
                throw new InvalidDataException("超過筆數上限，資料不完整，請縮小時間區間重新下載");
            logs.Add(row);
        }
        return logs;
    }

    // ── 共用 ─────────────────────────────────────────────────────────────────

    private HttpRequestMessage NewApiKeyRequest(HttpMethod method, string path, HttpContent? content = null)
    {
        var request = new HttpRequestMessage(method, _baseUrl + path) { Content = content };
        request.Headers.Add("X-API-Key", _apiKey);
        return request;
    }

    private HttpRequestMessage NewAskRequest(string path, object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, _baseUrl + path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-Widget-Token", _embedKey);
        // 從伺服器端呼叫要自己帶 Origin，值必須是嵌入金鑰的允許網域之一
        request.Headers.Add("Origin", _embedOrigin);
        return request;
    }

    private async Task<JsonNode?> SendAsync(HttpMethod method, string path, HttpContent? content = null)
    {
        using var request = NewApiKeyRequest(method, path, content);
        return await SendAsync(request);
    }

    /// <summary>送出請求並解析 JSON；失敗時印出錯誤並回傳 null。</summary>
    private async Task<JsonNode?> SendAsync(HttpRequestMessage request)
    {
        using var response = await _http.SendAsync(request);
        if (response.IsSuccessStatusCode) return JsonNode.Parse(await response.Content.ReadAsStringAsync());
        await PrintErrorAsync(response);
        return null;
    }

    private static MultipartFormDataContent NewForm() =>
        // 中文檔名要用 UTF-8 送出，.NET 預設的標頭編碼不支援中文
        new() { HeaderEncodingSelector = (_, _) => Encoding.UTF8 };

    private static void AddField(MultipartFormDataContent form, string name, string? value)
    {
        if (!string.IsNullOrEmpty(value)) form.Add(new StringContent(value), name);
    }

    private static void AddFile(MultipartFormDataContent form, string name, string path)
    {
        var file = new StreamContent(File.OpenRead(path)); // form 釋放時會一起關閉
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        // 不能用 form.Add(file, name, fileName)：.NET 會把中文檔名轉成 =?utf-8?B?…?=，伺服器認不得。
        // 自己寫這個標頭，檔名才會原樣送出
        file.Headers.TryAddWithoutValidation("Content-Disposition",
            $"form-data; name=\"{name}\"; filename=\"{Path.GetFileName(path)}\"");
        form.Add(file);
    }

    /// <summary>印出上傳結果。每一筆各自成功或失敗，HTTP 200 不代表每一筆都成功。</summary>
    private static void PrintResults(JsonNode data)
    {
        Console.WriteLine($"新增 {data["inserted"]} 筆、取代 {data["updated"]} 筆、失敗 {data["failed"]} 筆");
        var results = data["results"]!.AsArray();
        for (var i = 0; i < results.Count; i++)
        {
            var r = results[i]!;
            var name = (string?)r["filename"] ?? $"第 {i + 1} 筆";
            // external_key：這一筆的外部主鍵（沒帶是 null），失敗的那一筆也有
            var key = r["external_key"] is { } k ? $"  外部主鍵={k}" : "";
            if ((bool)r["ok"]!)
            {
                // doc（結構化資料）或 file_id（檔案）就是之後刪除要用的編號，建議存起來
                // replace_mode：incremental＝只重算有變動的列；rebuild＝整份重建；null＝新增
                var mode = r["replace_mode"] is { } m ? $"  取代方式={m}" : "";
                Console.WriteLine($"  {name}：成功  編號={r["doc"] ?? r["file_id"]}  處理狀態={r["sync_state"]?["state"]}{key}{mode}");
            }
            else
            {
                var code = r["code"] is { } c ? $"Code={c}  " : "";
                Console.WriteLine($"  {name}：失敗  {code}{r["error"]}{key}");
            }
        }
    }

    private static void PrintList(string label, JsonNode? items)
    {
        if (items is not JsonArray { Count: > 0 } list) return;
        // 編號和詞條是字串；別名表的每一項是 {"canonical": ..., "alias": ...}
        var texts = list.Select(x => x is JsonObject o ? $"{o["canonical"]}←{o["alias"]}" : x!.ToString());
        Console.WriteLine($"  {label}：{string.Join("、", texts)}");
    }

    /// <summary>印出錯誤。錯誤回應有幾種形狀（見 README「錯誤格式」），這裡全部收成 code ＋ 訊息。</summary>
    private static async Task PrintErrorAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        string? code = null, message = text;
        JsonNode? rows = null;
        JsonNode? body = null;
        try { body = JsonNode.Parse(text); }
        catch (JsonException) { } // 不是 JSON 就印原文

        if (body is JsonObject obj)
        {
            switch (obj["detail"])
            {
                case JsonObject detail: // {"detail": {"code": ..., "detail": ...}}
                    code = detail["code"]?.ToString();
                    message = detail["detail"]?.ToString();
                    rows = detail["rows"]; // 內容不合格時會列出是哪幾列（含表頭列數）
                    break;
                case JsonArray errors: // 422 欄位驗證失敗
                    code = "validation_error";
                    message = string.Join("; ", errors.Select(e =>
                        $"{string.Join(".", e!["loc"]!.AsArray().Select(x => x!.ToString()))}: {e["msg"]}"));
                    break;
                default: // {"detail": "..."}、{"code": ..., "detail": ...}、{"error": ..., "code": ...}
                    code = obj["code"]?.ToString();
                    message = (obj["detail"] ?? obj["error"])?.ToString();
                    break;
            }
        }

        Console.WriteLine($"失敗  HTTP {(int)response.StatusCode}{(code is null ? "" : $", Code: {code}")}, Message: {message}");
        if (rows is not null) Console.WriteLine($"  有問題的列：{rows.ToJsonString()}");
        if (response.Headers.TryGetValues("Retry-After", out var retry))
            Console.WriteLine($"  請在 {retry.First()} 秒後重試");
        if (response.Headers.TryGetValues("X-Correlation-ID", out var id))
            Console.WriteLine($"  關聯編號：{id.First()}（回報問題時請提供）");
    }
}
