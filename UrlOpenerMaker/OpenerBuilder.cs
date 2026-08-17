using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace UrlOpenerMaker;

public class BuildOptions
{
    public string TargetUrl { get; set; } = string.Empty;
    public string ExeOutputPath { get; set; } = string.Empty;
    public string? IconSourcePath { get; set; }
    public bool SelfContained { get; set; } = true;
    public bool GenerateSolution { get; set; } = true;
    public string? SolutionOutputDir { get; set; }
    public string RuntimeIdentifier { get; set; } = "win-x64";
    public string TargetFramework { get; set; } = "net10.0";
}

public class BuildResult
{
    public bool Success { get; set; }
    public string ExePath { get; set; } = string.Empty;
    public string? SolutionPath { get; set; }
    public string? SolutionDirPath { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
    public string FullLog { get; set; } = string.Empty;
}

public static class OpenerBuilder
{
    public static async Task<BuildResult> BuildAsync(
        BuildOptions options,
        IProgress<string>? logProgress = null,
        IProgress<double>? percentProgress = null,
        CancellationToken cancellationToken = default)
    {
        var logBuilder = new StringBuilder();

        void Log(string message)
        {
            logBuilder.AppendLine($"[{DateTime.Now:HH:mm:ss}] {message}");
            logProgress?.Report(message);
        }

        string normalizedUrl = UrlHelper.NormalizeUrl(options.TargetUrl);
        if (string.IsNullOrWhiteSpace(normalizedUrl))
        {
            return new BuildResult { Success = false, ErrorMessage = "開くURLが入力されていません。" };
        }

        if (string.IsNullOrWhiteSpace(options.ExeOutputPath))
        {
            return new BuildResult { Success = false, ErrorMessage = "出力先EXEファイルパスが指定されていません。" };
        }

        string projectName = Path.GetFileNameWithoutExtension(options.ExeOutputPath);
        if (string.IsNullOrWhiteSpace(projectName))
        {
            projectName = "UrlOpener";
        }
        projectName = UrlHelper.SanitizeFileName(projectName);

        string tempWorkDir = Path.Combine(Path.GetTempPath(), "UrlOpenerMaker_" + Guid.NewGuid().ToString("N"));

        try
        {
            percentProgress?.Report(10);
            Log($"作業フォルダを準備中: {tempWorkDir}");
            Directory.CreateDirectory(tempWorkDir);

            // 1. アイコンファイルの生成
            percentProgress?.Report(25);
            string icoPath = Path.Combine(tempWorkDir, "app.ico");
            if (!string.IsNullOrWhiteSpace(options.IconSourcePath) && File.Exists(options.IconSourcePath))
            {
                Log($"アイコン画像をマルチサイズ .ico に変換中: {options.IconSourcePath}");
                IconHelper.CreateIcoFile(options.IconSourcePath, icoPath);
            }
            else
            {
                Log("指定アイコンがないため、標準のURLオープナー用アイコンを生成中...");
                IconHelper.CreateDefaultIco(icoPath);
            }

            // 2. Program.cs の生成
            percentProgress?.Report(40);
            Log("C# ソースコード (Program.cs) を生成中...");
            string programCsContent = GenerateProgramCs(normalizedUrl);
            string programCsPath = Path.Combine(tempWorkDir, "Program.cs");
            await File.WriteAllTextAsync(programCsPath, programCsContent, Encoding.UTF8, cancellationToken);

            // 3. .csproj の生成
            percentProgress?.Report(50);
            Log($"プロジェクトファイル ({projectName}.csproj) を生成中...");
            string csprojContent = GenerateCsproj(options, projectName);
            string csprojPath = Path.Combine(tempWorkDir, $"{projectName}.csproj");
            await File.WriteAllTextAsync(csprojPath, csprojContent, Encoding.UTF8, cancellationToken);

            // 4. .slnx の生成
            percentProgress?.Report(60);
            Log($"Visual Studio ソリューションファイル ({projectName}.slnx) を生成中...");
            string slnxContent = GenerateSlnx(projectName);
            string slnxPath = Path.Combine(tempWorkDir, $"{projectName}.slnx");
            await File.WriteAllTextAsync(slnxPath, slnxContent, Encoding.UTF8, cancellationToken);

            // 5. dotnet publish の実行
            percentProgress?.Report(70);
            string publishOutDir = Path.Combine(tempWorkDir, "publish");
            Directory.CreateDirectory(publishOutDir);

            Log($"dotnet publish を実行中 (Self-Contained: {options.SelfContained}, RID: {options.RuntimeIdentifier})...");

            string selfContainedArg = options.SelfContained ? "--self-contained true" : "--self-contained false";
            string publishArgs = $"publish \"{csprojPath}\" -c Release -r {options.RuntimeIdentifier} {selfContainedArg} -p:PublishSingleFile=true -o \"{publishOutDir}\"";

            var processStartInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = publishArgs,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = tempWorkDir
            };

            using var process = new Process { StartInfo = processStartInfo };
            process.OutputDataReceived += (s, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                {
                    Log($"[dotnet stdout] {e.Data}");
                }
            };
            process.ErrorDataReceived += (s, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                {
                    Log($"[dotnet stderr] {e.Data}");
                }
            };

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            await process.WaitForExitAsync(cancellationToken);

            if (process.ExitCode != 0)
            {
                string errMsg = $"dotnet publish がエラーコード {process.ExitCode} で終了しました。";
                Log($"エラー: {errMsg}");
                return new BuildResult
                {
                    Success = false,
                    ErrorMessage = errMsg,
                    FullLog = logBuilder.ToString()
                };
            }

            // 6. 出力 exe のコピー
            percentProgress?.Report(85);
            string sourceExe = Path.Combine(publishOutDir, $"{projectName}.exe");
            if (!File.Exists(sourceExe))
            {
                // もし projectName.exe がない場合、出力フォルダ内の .exe を探す
                var exeFiles = Directory.GetFiles(publishOutDir, "*.exe");
                if (exeFiles.Length > 0)
                {
                    sourceExe = exeFiles[0];
                }
                else
                {
                    string errMsg = "ビルドされた .exe ファイルが見つかりませんでした。";
                    Log($"エラー: {errMsg}");
                    return new BuildResult
                    {
                        Success = false,
                        ErrorMessage = errMsg,
                        FullLog = logBuilder.ToString()
                    };
                }
            }

            string? exeTargetDir = Path.GetDirectoryName(options.ExeOutputPath);
            if (!string.IsNullOrEmpty(exeTargetDir) && !Directory.Exists(exeTargetDir))
            {
                Directory.CreateDirectory(exeTargetDir);
            }

            File.Copy(sourceExe, options.ExeOutputPath, true);
            Log($"実行ファイルを出力先に保存しました: {options.ExeOutputPath}");

            // 7. Visual Studio ソリューション (.slnx) およびソースコードの出力 (オプション)
            string? outSolutionPath = null;
            string? outSolutionDir = null;
            if (options.GenerateSolution)
            {
                percentProgress?.Report(92);
                string targetSolutionDir = options.SolutionOutputDir ?? Path.Combine(exeTargetDir ?? Directory.GetCurrentDirectory(), projectName + "_Source");
                if (!Directory.Exists(targetSolutionDir))
                {
                    Directory.CreateDirectory(targetSolutionDir);
                }

                outSolutionDir = targetSolutionDir;
                outSolutionPath = Path.Combine(targetSolutionDir, $"{projectName}.slnx");

                File.Copy(slnxPath, outSolutionPath, true);
                File.Copy(csprojPath, Path.Combine(targetSolutionDir, $"{projectName}.csproj"), true);
                File.Copy(programCsPath, Path.Combine(targetSolutionDir, "Program.cs"), true);
                File.Copy(icoPath, Path.Combine(targetSolutionDir, "app.ico"), true);

                Log($"Visual Studio ソリューション (.slnx) とプロジェクトソースを出力しました: {outSolutionPath}");
            }

            percentProgress?.Report(100);
            Log("すべての生成処理が正常に完了しました！");

            return new BuildResult
            {
                Success = true,
                ExePath = options.ExeOutputPath,
                SolutionPath = outSolutionPath,
                SolutionDirPath = outSolutionDir,
                FullLog = logBuilder.ToString()
            };
        }
        catch (Exception ex)
        {
            Log($"例外発生: {ex.Message}");
            return new BuildResult
            {
                Success = false,
                ErrorMessage = ex.Message,
                FullLog = logBuilder.ToString()
            };
        }
        finally
        {
            // 一時作業フォルダのクリーンアップ
            try
            {
                if (Directory.Exists(tempWorkDir))
                {
                    Directory.Delete(tempWorkDir, true);
                }
            }
            catch
            {
                // 一時ファイル削除失敗は無視
            }
        }
    }

    private static string GenerateProgramCs(string targetUrl)
    {
        // URL内の特殊文字（バックスラッシュや引用符）をエスケープ
        string escapedUrl = targetUrl.Replace("\"", "\\\"");

        return $$"""
// <auto-generated>
// This code was generated by UrlOpenerMaker.
// Target URL: {{targetUrl}}
// </auto-generated>

using System;
using System.Diagnostics;

namespace UrlOpener;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        const string TargetUrl = "{{escapedUrl}}";

        try
        {
            // 既定のブラウザでURLを開く
            var psi = new ProcessStartInfo
            {
                FileName = TargetUrl,
                UseShellExecute = true
            };
            Process.Start(psi);
        }
        catch
        {
            // UseShellExecute が失敗した場合の cmd /c start フォールバック
            try
            {
                var psiFallback = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c start \"\" \"{TargetUrl}\"",
                    CreateNoWindow = true,
                    UseShellExecute = false
                };
                Process.Start(psiFallback);
            }
            catch
            {
                // 何もしないで終了
            }
        }
    }
}
""";
    }

    private static string GenerateCsproj(BuildOptions options, string projectName)
    {
        string selfContainedStr = options.SelfContained ? "true" : "false";

        return $"""
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>{options.TargetFramework}</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <ApplicationIcon>app.ico</ApplicationIcon>
    <AssemblyName>{projectName}</AssemblyName>
    
    <!-- 単一実行可能ファイル (.exe) 設定 -->
    <PublishSingleFile>true</PublishSingleFile>
    <SelfContained>{selfContainedStr}</SelfContained>
    <RuntimeIdentifier>{options.RuntimeIdentifier}</RuntimeIdentifier>
    <EnableCompressionInSingleFile>true</EnableCompressionInSingleFile>
    <IncludeNativeLibrariesForSelfExtract>true</IncludeNativeLibrariesForSelfExtract>
    <PublishReadyToRun>false</PublishReadyToRun>
    <PublishTrimmed>false</PublishTrimmed>
  </PropertyGroup>

  <ItemGroup>
    <Content Include="app.ico">
      <CopyToOutputDirectory>Never</CopyToOutputDirectory>
    </Content>
  </ItemGroup>

</Project>
""";
    }

    public static string GenerateSlnx(string projectName)
    {
        return $"""
<Solution>
  <Project Path="{projectName}.csproj" />
</Solution>
""";
    }
}
