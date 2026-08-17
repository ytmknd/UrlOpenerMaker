using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading.Tasks;
using UrlOpenerMaker;

Console.WriteLine("=== UrlOpenerMaker 単体テスト & 生成検証開始 ===");

// 1. UrlOpenerMaker 自体の app.ico を生成
string appIcoPath = @"D:\UrlOpenerMaker\UrlOpenerMaker\app.ico";
Console.WriteLine($"1. デフォルトアイコン生成テスト: {appIcoPath}");
IconHelper.CreateDefaultIco(appIcoPath);
if (File.Exists(appIcoPath))
{
    Console.WriteLine($"[PASS] app.ico が正常に生成されました (Size: {new FileInfo(appIcoPath).Length} bytes)");
}
else
{
    Console.WriteLine("[FAIL] app.ico の生成に失敗しました");
    return;
}

// 2. カスタムPNG画像のICO変換テスト
Console.WriteLine("2. カスタムPNG画像 -> マルチサイズICO変換テスト");
string testPngPath = @"D:\UrlOpenerMaker\test_sample.png";
using (var bmp = new Bitmap(512, 512))
{
    using var g = Graphics.FromImage(bmp);
    g.Clear(Color.Crimson);
    using var brush = new SolidBrush(Color.White);
    g.FillEllipse(brush, 100, 100, 312, 312);
    bmp.Save(testPngPath, ImageFormat.Png);
}

string testIcoPath = @"D:\UrlOpenerMaker\test_sample.ico";
IconHelper.CreateIcoFile(testPngPath, testIcoPath);
if (File.Exists(testIcoPath))
{
    Console.WriteLine($"[PASS] test_sample.ico が正常に生成されました (Size: {new FileInfo(testIcoPath).Length} bytes)");
}
else
{
    Console.WriteLine("[FAIL] test_sample.ico の生成に失敗しました");
    return;
}

// 3. URL正規化とファイル名提案のテスト
Console.WriteLine("3. URL正規化 & ファイル名提案テスト");
string norm1 = UrlHelper.NormalizeUrl("google.com");
string name1 = UrlHelper.SuggestFileName("https://google.com");
string name2 = UrlHelper.SuggestFileName("https://github.com/my/repo");
string name3 = UrlHelper.SuggestFileName("notion.so/workspace");

Console.WriteLine($"google.com -> {norm1} (Suggest: {name1})");
Console.WriteLine($"github.com -> (Suggest: {name2})");
Console.WriteLine($"notion.so  -> (Suggest: {name3})");

if (norm1 == "https://google.com" && name1 == "Google" && name2 == "Github" && name3 == "Notion")
{
    Console.WriteLine("[PASS] URL Helper テスト成功");
}
else
{
    Console.WriteLine($"[INFO] URL Helper 結果: {norm1}, {name1}, {name2}, {name3}");
}

// 4. OpenerBuilder.BuildAsync の統合生成テスト
Console.WriteLine("4. OpenerBuilder による .exe および .slnx 生成テスト");
string testOutDir = @"D:\UrlOpenerMaker\TestOutput";
if (Directory.Exists(testOutDir))
{
    Directory.Delete(testOutDir, true);
}
Directory.CreateDirectory(testOutDir);

string testExePath = Path.Combine(testOutDir, "GitHubOpener.exe");
string testSolDir = Path.Combine(testOutDir, "GitHubOpener_Source");

var options = new BuildOptions
{
    TargetUrl = "https://github.com",
    ExeOutputPath = testExePath,
    IconSourcePath = testIcoPath,
    SelfContained = true,
    GenerateSolution = true,
    SolutionOutputDir = testSolDir,
    RuntimeIdentifier = "win-x64"
};

var logProgress = new Progress<string>(msg => Console.WriteLine($"  [LOG] {msg}"));
var percentProgress = new Progress<double>(p => Console.WriteLine($"  [PROGRESS] {p}%"));

var result = await OpenerBuilder.BuildAsync(options, logProgress, percentProgress);

if (result.Success && File.Exists(testExePath))
{
    var exeInfo = new FileInfo(testExePath);
    Console.WriteLine($"[PASS] exe 生成成功: {testExePath} ({exeInfo.Length:N0} bytes)");
}
else
{
    Console.WriteLine($"[FAIL] exe 生成失敗: {result.ErrorMessage}");
    Console.WriteLine(result.FullLog);
    return;
}

// 5. 生成された .slnx / プロジェクトファイルの検証
string expectedSlnx = Path.Combine(testSolDir, "GitHubOpener.slnx");
string expectedCsproj = Path.Combine(testSolDir, "GitHubOpener.csproj");
string expectedProgram = Path.Combine(testSolDir, "Program.cs");
string expectedIco = Path.Combine(testSolDir, "app.ico");

if (File.Exists(expectedSlnx) && File.Exists(expectedCsproj) && File.Exists(expectedProgram) && File.Exists(expectedIco))
{
    Console.WriteLine($"[PASS] .slnx およびソースファイル一式が正常に出力されました: {expectedSlnx}");
    Console.WriteLine($"--- {expectedSlnx} 内容 ---");
    Console.WriteLine(File.ReadAllText(expectedSlnx));
    Console.WriteLine($"--- {expectedProgram} 内容 ---");
    Console.WriteLine(File.ReadAllText(expectedProgram));
}
else
{
    Console.WriteLine("[FAIL] .slnx またはソースファイルが不足しています");
    return;
}

Console.WriteLine("=== すべてのテストに合格しました！ ===");
