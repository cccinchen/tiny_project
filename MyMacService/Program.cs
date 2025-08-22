using System.Text;
using System.Text.RegularExpressions;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseDefaultFiles();  // 讓 "/" 自動對應到 wwwroot/index.html
app.UseStaticFiles();   // 開放 wwwroot 靜態檔

// 確保 Data 目錄存在（用來存 txt）
string dataDir = Path.Combine(app.Environment.ContentRootPath, "data");
Directory.CreateDirectory(dataDir);

// 正規化/清理
string NormalizeMac(string mac) => Regex.Replace(mac ?? "", "[^0-9A-Fa-f]", "").ToUpperInvariant();
string SanitizeName(string name)
{
    var invalid = Path.GetInvalidFileNameChars();
    return new string((name ?? "").Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim();
}

// 表單接收端：/save（POST）
app.MapPost("/save", async (HttpRequest req) =>
{
    var form = await req.ReadFormAsync();
    var macRaw  = form["mac"].ToString().Trim();
    var nameRaw = form["name"].ToString().Trim();

    if (string.IsNullOrWhiteSpace(macRaw) || string.IsNullOrWhiteSpace(nameRaw))
        return Results.BadRequest("MAC 和名稱都必填");

    var mac  = NormalizeMac(macRaw);
    var name = SanitizeName(nameRaw);
    if (mac.Length != 12) return Results.BadRequest("MAC 格式不正確");

    var fileName = $"{mac}-{name}.txt";
    var filePath = Path.Combine(dataDir, fileName);

    var content = $"MAC: {macRaw}\r\nName: {nameRaw}\r\nSaved: {DateTime.Now:yyyy-MM-dd HH:mm:ss}";
    await File.WriteAllTextAsync(filePath, content);

    return Results.Ok($"已儲存 {fileName}");
});

// ✅ List API：列舉 Data 目錄下所有檔案
//app.MapGet("/List", () =>
//{
//    if (!Directory.Exists(dataDir))
//        return Results.Ok(new List<object>());

//    var files = Directory.GetFiles(dataDir, "*.txt");
//    var list = files.Select(f =>
//    {
//        string fileName = Path.GetFileName(f);
//        string content = File.ReadAllText(f).Trim();

//        // 嘗試解析 MAC 與 Name
//        var parts = content.Split(',', 2);
//        string mac = parts.Length > 0 ? parts[0] : "";
//        string name = parts.Length > 1 ? parts[1] : "";

//        // 回傳 json 格式
//        // return new { File = fileName, MAC = mac, Name = name };

//        // 回傳 純文字，第一欄：PC名稱；第二欄：MAC；分隔符號：\t(Tab)；每筆資料一列，用\n換行
//        return $"{name}\t{mac}\n";
//    });

//    // 回傳 json 格式
//    // return Results.Ok(list);

//    // 回傳 純文字，第一欄：PC名稱；第二欄：MAC；分隔符號：\t(Tab)；每筆資料一列，用\n換行
//    string output = string.Join("\n", list);
//    return Results.Text(output, "text/plain", Encoding.UTF8);
//});

app.MapGet("/List", () =>
{
    if (!Directory.Exists(dataDir))
        return Results.Text("", "text/plain", Encoding.UTF8);

    var files = Directory.GetFiles(dataDir, "*.txt");
    var lines = files.Select(f =>
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var line in File.ReadAllLines(f))
        {
            var parts = line.Split(':', 2);
            if (parts.Length == 2)
            {
                string key = parts[0].Trim();
                string value = parts[1].Trim();
                dict[key] = value;
            }
        }

        string mac = dict.ContainsKey("MAC") ? dict["MAC"] : "";
        string name = dict.ContainsKey("Name") ? dict["Name"] : "";

        return $"{name}\t{mac}";
    });

    string output = string.Join("\n", lines);
    return Results.Text(output, "text/plain", Encoding.UTF8);
});


// 健康檢查（可選）
app.MapGet("/health", () => Results.Ok(new { ok = true }));

app.Run();
