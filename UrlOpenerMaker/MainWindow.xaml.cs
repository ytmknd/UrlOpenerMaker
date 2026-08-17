using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace UrlOpenerMaker;

public partial class MainWindow : Window
{
    private string? _selectedIconPath;
    private string? _lastGeneratedExePath;
    private string? _lastGeneratedSolutionPath;
    private string? _lastGeneratedSolutionDirPath;
    private bool _isUserModifiedExePath;
    private CancellationTokenSource? _buildCts;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += MainWindow_Loaded;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        UpdateDefaultIconPreview();
        UpdateSuggestedOutputPaths();
    }

    private void UpdateDefaultIconPreview()
    {
        try
        {
            // 一時的にデフォルトアイコンを作成してプレビュー
            string tempIco = Path.Combine(Path.GetTempPath(), "UrlOpenerMaker_DefaultPreview.ico");
            IconHelper.CreateDefaultIco(tempIco);

            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(tempIco, UriKind.Absolute);
            bitmap.EndInit();
            bitmap.Freeze();

            ImgIconPreview.Source = bitmap;
            TxtIconPlaceholder.Visibility = Visibility.Collapsed;
        }
        catch
        {
            TxtIconPlaceholder.Visibility = Visibility.Visible;
        }
    }

    private void LoadIconImage(string filePath)
    {
        if (!File.Exists(filePath)) return;

        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(filePath, UriKind.Absolute);
            bitmap.EndInit();
            bitmap.Freeze();

            ImgIconPreview.Source = bitmap;
            TxtIconPlaceholder.Visibility = Visibility.Collapsed;

            _selectedIconPath = filePath;
            TxtIconPath.Text = filePath;
            TxtIconInfo.Text = $"{Path.GetFileName(filePath)} ({bitmap.PixelWidth}x{bitmap.PixelHeight}px)";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"アイコン画像の読み込みに失敗しました:\n{ex.Message}", "エラー", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void UpdateSuggestedOutputPaths()
    {
        if (_isUserModifiedExePath) return;

        string url = TxtUrl.Text;
        string suggestedName = UrlHelper.SuggestFileName(url);

        // デスクトップまたはアプリと同じディレクトリの Output フォルダ
        string defaultDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "UrlOpeners");
        string exePath = Path.Combine(defaultDir, $"{suggestedName}.exe");
        string solDir = Path.Combine(defaultDir, $"{suggestedName}_Source");

        TxtExePath.Text = exePath;
        TxtSolutionDir.Text = solDir;
    }

    private void TxtUrl_TextChanged(object sender, TextChangedEventArgs e)
    {
        UpdateSuggestedOutputPaths();
    }

    private void BtnPasteUrl_Click(object sender, RoutedEventArgs e)
    {
        if (Clipboard.ContainsText())
        {
            string clipText = Clipboard.GetText().Trim();
            if (!string.IsNullOrEmpty(clipText))
            {
                TxtUrl.Text = clipText;
            }
        }
    }

    private void BtnTestUrl_Click(object sender, RoutedEventArgs e)
    {
        string normalized = UrlHelper.NormalizeUrl(TxtUrl.Text);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            MessageBox.Show("開くURLを入力してください。", "案内", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = normalized,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"URLを開けませんでした:\n{ex.Message}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnBrowseIcon_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = "アイコン用画像を選択",
            Filter = "画像ファイル (*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico)|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico|PNG 画像 (*.png)|*.png|アイコンファイル (*.ico)|*.ico|すべてのファイル (*.*)|*.*"
        };

        if (dlg.ShowDialog(this) == true)
        {
            LoadIconImage(dlg.FileName);
        }
    }

    private void BtnResetIcon_Click(object sender, RoutedEventArgs e)
    {
        _selectedIconPath = null;
        TxtIconPath.Text = "(標準アイコンを使用)";
        TxtIconInfo.Text = "PNG / JPG / BMP / GIF / ICO 対応（自動で16〜256pxマルチ解像度ICOに変換）";
        UpdateDefaultIconPreview();
    }

    private void BtnBrowseExe_Click(object sender, RoutedEventArgs e)
    {
        string currentExe = TxtExePath.Text;
        string initialDir = !string.IsNullOrWhiteSpace(currentExe) ? Path.GetDirectoryName(currentExe) ?? "" : "";
        string initialFile = !string.IsNullOrWhiteSpace(currentExe) ? Path.GetFileName(currentExe) : "UrlOpener.exe";

        var dlg = new SaveFileDialog
        {
            Title = "出力先EXEファイルを選択",
            Filter = "実行可能ファイル (*.exe)|*.exe",
            InitialDirectory = Directory.Exists(initialDir) ? initialDir : Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            FileName = initialFile
        };

        if (dlg.ShowDialog(this) == true)
        {
            TxtExePath.Text = dlg.FileName;
            _isUserModifiedExePath = true;

            // ソリューションフォルダも合わせて更新
            string dir = Path.GetDirectoryName(dlg.FileName) ?? "";
            string name = Path.GetFileNameWithoutExtension(dlg.FileName);
            TxtSolutionDir.Text = Path.Combine(dir, $"{name}_Source");
        }
    }

    private void BtnBrowseSolutionDir_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog
        {
            Title = "ソリューション出力先フォルダを選択",
            InitialDirectory = Directory.Exists(TxtSolutionDir.Text) ? TxtSolutionDir.Text : Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
        };

        if (dlg.ShowDialog(this) == true)
        {
            TxtSolutionDir.Text = dlg.FolderName;
        }
    }

    private void ChkGenerateSolution_Changed(object sender, RoutedEventArgs e)
    {
        if (PanelSolutionDir != null)
        {
            PanelSolutionDir.Visibility = (ChkGenerateSolution.IsChecked == true) ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private async void BtnGenerate_Click(object sender, RoutedEventArgs e)
    {
        string url = TxtUrl.Text;
        string normalizedUrl = UrlHelper.NormalizeUrl(url);

        if (string.IsNullOrWhiteSpace(normalizedUrl))
        {
            MessageBox.Show("開くURLを入力してください。", "入力エラー", MessageBoxButton.OK, MessageBoxImage.Warning);
            TxtUrl.Focus();
            return;
        }

        string exePath = TxtExePath.Text.Trim();
        if (string.IsNullOrWhiteSpace(exePath))
        {
            MessageBox.Show("出力先EXEファイルパスを指定してください。", "入力エラー", MessageBoxButton.OK, MessageBoxImage.Warning);
            TxtExePath.Focus();
            return;
        }

        if (!exePath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            exePath += ".exe";
            TxtExePath.Text = exePath;
        }

        string rid = (CmbRuntime.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "win-x64";
        bool selfContained = ChkSelfContained.IsChecked == true;
        bool generateSolution = ChkGenerateSolution.IsChecked == true;
        string? solDir = generateSolution ? TxtSolutionDir.Text.Trim() : null;

        var options = new BuildOptions
        {
            TargetUrl = normalizedUrl,
            ExeOutputPath = exePath,
            IconSourcePath = _selectedIconPath,
            SelfContained = selfContained,
            GenerateSolution = generateSolution,
            SolutionOutputDir = string.IsNullOrWhiteSpace(solDir) ? null : solDir,
            RuntimeIdentifier = rid
        };

        // UI 状態変更
        SetUiStateBuilding(true);
        BorderSuccess.Visibility = Visibility.Collapsed;
        TxtBuildLog.Clear();

        var logProgress = new Progress<string>(msg =>
        {
            TxtStatus.Text = msg;
            TxtBuildLog.AppendText(msg + Environment.NewLine);
            TxtBuildLog.ScrollToEnd();
        });

        var percentProgress = new Progress<double>(percent =>
        {
            ProgressBarBuild.Value = percent;
        });

        _buildCts = new CancellationTokenSource();

        try
        {
            var result = await OpenerBuilder.BuildAsync(options, logProgress, percentProgress, _buildCts.Token);

            if (result.Success)
            {
                _lastGeneratedExePath = result.ExePath;
                _lastGeneratedSolutionPath = result.SolutionPath;
                _lastGeneratedSolutionDirPath = result.SolutionDirPath;

                TxtStatus.Text = $"生成完了！ ({Path.GetFileName(result.ExePath)})";
                BorderSuccess.Visibility = Visibility.Visible;
                BtnOpenSolution.Visibility = !string.IsNullOrEmpty(result.SolutionPath) ? Visibility.Visible : Visibility.Collapsed;
            }
            else
            {
                TxtStatus.Text = "生成に失敗しました。";
                ExpanderLog.IsExpanded = true;
                MessageBox.Show($"生成中にエラーが発生しました:\n{result.ErrorMessage}\n\n詳細は「詳細ビルドログ」をご確認ください。", "ビルド失敗", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        catch (Exception ex)
        {
            TxtStatus.Text = $"エラー: {ex.Message}";
            ExpanderLog.IsExpanded = true;
            MessageBox.Show($"予期せぬ例外が発生しました:\n{ex.Message}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            SetUiStateBuilding(false);
            _buildCts = null;
        }
    }

    private void SetUiStateBuilding(bool isBuilding)
    {
        BtnGenerate.IsEnabled = !isBuilding;
        ProgressBarBuild.Visibility = isBuilding ? Visibility.Visible : Visibility.Collapsed;
        ProgressBarBuild.Value = 0;

        if (isBuilding)
        {
            BtnGenerate.Content = "⏳ 生成中...";
            TxtStatus.Text = "ビルドを開始しています...";
        }
        else
        {
            BtnGenerate.Content = "🚀  .exe と .slnx を生成する";
        }
    }

    private void BtnOpenOutputFolder_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(_lastGeneratedExePath) && File.Exists(_lastGeneratedExePath))
        {
            Process.Start("explorer.exe", $"/select,\"{_lastGeneratedExePath}\"");
        }
        else
        {
            string dir = Path.GetDirectoryName(TxtExePath.Text) ?? "";
            if (Directory.Exists(dir))
            {
                Process.Start("explorer.exe", $"\"{dir}\"");
            }
        }
    }

    private void BtnRunGeneratedExe_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(_lastGeneratedExePath) && File.Exists(_lastGeneratedExePath))
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = _lastGeneratedExePath,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"実行に失敗しました:\n{ex.Message}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void BtnOpenSolution_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(_lastGeneratedSolutionPath) && File.Exists(_lastGeneratedSolutionPath))
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = _lastGeneratedSolutionPath,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"ソリューションを開けませんでした:\n{ex.Message}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        else if (!string.IsNullOrEmpty(_lastGeneratedSolutionDirPath) && Directory.Exists(_lastGeneratedSolutionDirPath))
        {
            Process.Start("explorer.exe", $"\"{_lastGeneratedSolutionDirPath}\"");
        }
    }

    private void BtnCopyLog_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(TxtBuildLog.Text))
        {
            Clipboard.SetText(TxtBuildLog.Text);
            MessageBox.Show("ログをクリップボードにコピーしました。", "完了", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void Window_DragOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop) || e.Data.GetDataPresent(DataFormats.Text) || e.Data.GetDataPresent(DataFormats.UnicodeText))
        {
            e.Effects = DragDropEffects.Copy;
        }
        else
        {
            e.Effects = DragDropEffects.None;
        }
        e.Handled = true;
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files != null && files.Length > 0)
            {
                string filePath = files[0];
                string ext = Path.GetExtension(filePath).ToLowerInvariant();

                // 画像ファイルまたはアイコンの場合
                if (ext is ".png" or ".jpg" or ".jpeg" or ".bmp" or ".gif" or ".ico" or ".webp")
                {
                    LoadIconImage(filePath);
                }
                // .url 形式のショートカットの場合
                else if (ext == ".url")
                {
                    try
                    {
                        var lines = File.ReadAllLines(filePath);
                        foreach (var line in lines)
                        {
                            if (line.StartsWith("URL=", StringComparison.OrdinalIgnoreCase))
                            {
                                TxtUrl.Text = line.Substring(4).Trim();
                                break;
                            }
                        }
                    }
                    catch { }
                }
            }
        }
        else if (e.Data.GetDataPresent(DataFormats.Text))
        {
            string? text = e.Data.GetData(DataFormats.Text) as string;
            if (!string.IsNullOrWhiteSpace(text))
            {
                TxtUrl.Text = text.Trim();
            }
        }
    }
}