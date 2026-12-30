// GufoFAQ API 範例程式（C#）。
//
// 使用方式：先改好下面的設定，把想執行那一段的註解拿掉，再到這個資料夾執行
//     dotnet run
//
// 各支 API 的欄位與錯誤說明見 README.md。

using System.Text;

Console.OutputEncoding = Encoding.UTF8; // Windows 主控台才能正確顯示中文

// ── 共用設定 ─────────────────────────────────────────────────────────────
// 正式使用時請把金鑰放在環境變數或密碼管理工具，不要寫在程式碼裡
using var client = new GufoFaqClient(
    baseUrl: "https://your-host",              // 換成貴單位使用的網址
    apiKey: "your_api_key",                    // 後台「設定 → 萃取 API 金鑰」
    embedKey: "your_embed_key",                // 對話 API 才需要：後台「設定 → 嵌入金鑰管理」
    embedOrigin: "https://www.example.com");   // 對話 API 才需要：該金鑰「允許網域」的其中一個


// 主程式（資料上傳 - 列出資料集）
// ----------------------------------------------------------
await client.ListDatasetsAsync();
// ----------------------------------------------------------


// 主程式（資料上傳 - 建立資料集）
// ----------------------------------------------------------
// var newDatasetId = await client.CreateDatasetAsync("API 範例資料集", "示範用的常見問題");
// ----------------------------------------------------------


// 主程式（資料上傳 - 上傳結構化資料）
// ----------------------------------------------------------
// await client.UploadRecordsAsync(1234, [ // 換成你的資料集編號
//     new()
//     {
//         ["external_key"] = "faq-001", // 選填：同一個主鍵再送一次會取代舊版，不會多一份
//         ["title"] = "標題1",
//         ["date"] = "2026-08-06",
//         ["content"] = "我是內容1", // 必填
//         ["note1"] = "備註1",
//     },
//     new()
//     {
//         // 沒帶 external_key：單純新增，重送就會多一份
//         ["title"] = "標題2",
//         ["content"] = "我是內容2",
//     },
// ]);
// ----------------------------------------------------------


// 主程式（資料上傳 - 上傳檔案）
// ----------------------------------------------------------
// await client.UploadFilesAsync(1234, ["手冊.pdf", "說明.docx"],
//     externalKeys: new() { ["手冊.pdf"] = "manual-v1" });
//
// 每天整份上傳同一份 Excel、只重算有變動的列：用一欄當每一列的身分（例如你那一側的資料庫編號）
// await client.UploadFilesAsync(1234, ["常見問題_1109.xlsx"],
//     mapping: new() { ["title"] = ["問題"], ["content"] = ["答案"], ["note3"] = ["原始鍵"] },
//     externalKeys: new() { ["常見問題_1109.xlsx"] = "faq-daily" }, // 每天同一把外部主鍵
//     rowKey: "note3");
// ----------------------------------------------------------


// 主程式（資料上傳 - 上傳 QA 集）
// ----------------------------------------------------------
// 每天把資料庫裡的 QA 整份匯出成 Excel（三欄：編號、問題、答案），用同一組參數上傳
// await client.ImportQaAsync(1234, "QA集_1124.xlsx", // 換成 QA 集的編號（列出資料集時 kind=qa 的那一個）
//     questionCol: "問題", answerCol: "答案", idCol: "編號", rowKey: "note3",
//     externalKey: "QA集主檔"); // 每天同一個
// 被擋下（qa_mass_removal）且確認真的要刪那麼多題時，再加上 allowMassRemoval: true
// ----------------------------------------------------------


// 主程式（資料上傳 - 列出與刪除）
// ----------------------------------------------------------
// await client.ListRecordsAsync(1234);
// await client.DeleteRecordAsync(1234, 101); // 換成上傳時拿到的編號
// await client.DeleteDatasetAsync(1234);     // 刪除整個資料集，無法復原
// ----------------------------------------------------------


// 主程式（文字萃取）：1＝只萃取國家、2＝只萃取時間、3＝兩者
// ----------------------------------------------------------
// await client.ExtractCountryOrTimeAsync("2024年3月15日，美國總統在白宮發表演說", 3);
// await client.ExtractCountryOrTimeAsync("明天下午3點將舉行記者會", 2, timeReference: "2026-10-05 10:00:00");
// ----------------------------------------------------------


// 主程式（術語表與別名表 - 查編號與備份）
// ----------------------------------------------------------
// await client.ListTablesAsync("glossaries"); // 術語表
// await client.ListTablesAsync("aliases");    // 別名表
// await client.BackupTableAsync("glossaries", 12, "聯絡電話_備份.json");
// ----------------------------------------------------------


// 主程式（術語表與別名表 - 整份上傳）
// ----------------------------------------------------------
// 先帶 dryRun: true 看差異，沒問題再拿掉
// await client.ImportGlossaryAsync(12, "聯絡電話.xlsx", termCol: "詞條", definitionCol: "定義",
//     expectedName: "聯絡電話", dryRun: true);
// await client.ImportAliasAsync(5, "貨品俗稱.xlsx", canonicalCol: "標準詞", aliasCol: "別名",
//     expectedName: "貨品俗稱", dryRun: true);
// ----------------------------------------------------------


// 主程式（對話 - 串流問答、接續對話、評分）。每問一題都會扣問答次數
// ----------------------------------------------------------
// var first = await client.AskStreamAsync("請問服務時間？");
// if (first is not null)
// {
//     await client.AskStreamAsync("那假日呢？", first.RoomRef); // 接續上一題
//     if (first.LogRef is not null) await client.RateAnswerAsync(first.LogRef, "up", "回答很清楚");
// }
// ----------------------------------------------------------


// 主程式（對話 - 一次回傳問答）
// ----------------------------------------------------------
// await client.AskOnceAsync("請問服務時間？");
// ----------------------------------------------------------


// 主程式（歷史對話下載）
// ----------------------------------------------------------
// var taipei = TimeSpan.FromHours(8);
// var start = new DateTimeOffset(2026, 12, 1, 0, 0, 0, taipei);
// var end = new DateTimeOffset(2026, 12, 7, 23, 59, 59, taipei);
// if (await client.ExportHistoryAsync(start, end, "history.jsonl"))
// {
//     foreach (var log in GufoFaqClient.ReadHistory("history.jsonl"))
//         Console.WriteLine($"{log["id"]} {log["human_time"]} {log["human_content"]} {log["rating_type"]}");
// }
// 只要倒讚的，存成 Excel：
// await client.ExportHistoryAsync(start, end, "倒讚.xlsx", "xlsx", new() { ["rating_type"] = "negative" });
// ----------------------------------------------------------
