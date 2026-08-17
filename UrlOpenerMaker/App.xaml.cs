using System;
using System.IO;
using System.Windows;

namespace UrlOpenerMaker;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // 未処理の例外ハンドリング
        AppDomain.CurrentDomain.UnhandledException += (s, args) =>
        {
            if (args.ExceptionObject is Exception ex)
            {
                MessageBox.Show($"致命的なエラーが発生しました:\n{ex.Message}\n\nスタックトレース:\n{ex.StackTrace}",
                    "UrlOpenerMaker エラー", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        };

        DispatcherUnhandledException += (s, args) =>
        {
            MessageBox.Show($"UIスレッドでエラーが発生しました:\n{args.Exception.Message}\n\nスタックトレース:\n{args.Exception.StackTrace}",
                "UrlOpenerMaker エラー", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };
    }
}
