# UrlOpenerMaker

URLとアイコン画像を指定すると、既定のブラウザでそのURLを開くだけの単体 `.exe` と Visual Studio 用の新しいソリューション形式 `.slnx` を生成する Windows アプリ（WPF / .NET 10）です。

## 主な機能

- **URLダイレクト起動 .exe の生成**: ダブルクリックすると既定ブラウザで指定URLを即座に開き、自身はウィンドウを出さずに軽量終了します。
- **画像からマルチ解像度アイコン自動生成**: PNG / JPG / BMP / GIF / ICO / WEBP 等の各種画像ファイルを 16×16 〜 256×256px の高品質マルチ解像度 `.ico` に自動変換して埋め込みます。
- **Visual Studio用ソリューション (.slnx) の生成**: Visual Studio 2022+ / 2026+ で採用されている新しい XML 形式ソリューションファイル (`.slnx`) と、プロジェクトファイル (`.csproj`)、C# ソースコード (`Program.cs`)、アイコン (`app.ico`) の一式を自動出力。後から Visual Studio で開いて再ビルドやカスタマイズが可能です。
- **単体実行可能 (Self-Contained Single File)**: .NET ランタイムが未インストールの Windows PC でもそのまま実行できる自己完結型 exe の出力に対応。
- **ドラッグ＆ドロップ対応**: 画像ファイルや URL をアプリウィンドウにドラッグ＆ドロップするだけで即座に設定可能。

## 動作環境

- Windows 10 / 11
- .NET 10 SDK（`dotnet` コマンドが使用可能な環境）

## 起動方法

### コマンドラインから起動する場合

```bash
cd UrlOpenerMaker
dotnet run
```

または、ソリューション全体から起動:

```bash
dotnet run --project UrlOpenerMaker
```

### Visual Studio から起動する場合

ルートディレクトリにある `UrlOpenerMaker.slnx` を Visual Studio で開いて実行（F5）してください。

---

## 使い方

1. **Step 1: 開くURL を入力**
   - 開きたい Web サイトの URL を入力します（例: `https://github.com` や `notion.so`）。
   - `http://` や `https://` を省略した場合は自動的に `https://` が補完されます。
   - 「📋 貼付」ボタンでクリップボードから素早く入力、「🌐 テスト」ボタンでブラウザでの動作確認ができます。
2. **Step 2: アイコン画像 を指定**
   - 「📁 画像を選択...」からお好みの画像（PNG / JPG / BMP / GIF / ICO / WEBP）を選択するか、ウィンドウへ直接ドラッグ＆ドロップします。
   - 未指定の場合は標準の URL オープナー用アイコンが自動生成されます。
3. **Step 3: 出力設定**
   - **出力先 (.exe)**: 保存先ファイルパスを指定します（URLを入力すると自動で分かりやすいファイル名が提案されます）。
   - **単体で動作する.exeを作る (推奨・既定ON)**: チェックを付けるとランタイム不要の単独 exe になります。
   - **Visual Studio用ソリューション (.slnx) とプロジェクトソースを出力する (既定ON)**: チェックを付けると、指定フォルダに `.slnx` を含むプロジェクト一式が出力されます。
   - **ターゲット環境**: `win-x64`（標準）、`win-arm64`（Snapdragon / Copilot+ PC等）、`win-x86` を選択可能。
4. **Step 4: 「🚀 .exe と .slnx を生成する」をクリック**
   - 自動的にバックグラウンドでマルチサイズ ICO 生成と `dotnet publish` が実行され、実行ファイルとソリューションが出力されます。
   - 完了後は「📂 出力フォルダを開く」「🚀 生成した.exeを実行する」「💻 Visual Studioで.slnxを開く」からすぐに利用できます。

---

## テスト実行

単体テストおよびビルド統合テストを実行するには以下のコマンドを実行します:

```bash
dotnet run --project UrlOpenerMaker.Tests
```
