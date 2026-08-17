using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace UrlOpenerMaker;

public static class IconHelper
{
    private static readonly int[] StandardSizes = [16, 24, 32, 48, 64, 128, 256];

    /// <summary>
    /// 指定された画像ファイルまたはアイコンファイルから、高品質なマルチサイズ .ico ファイルを生成します。
    /// </summary>
    public static void CreateIcoFile(string sourceImagePath, string targetIcoPath)
    {
        if (string.IsNullOrWhiteSpace(sourceImagePath) || !File.Exists(sourceImagePath))
        {
            throw new FileNotFoundException("ソース画像ファイルが見つかりません。", sourceImagePath);
        }

        string ext = Path.GetExtension(sourceImagePath).ToLowerInvariant();

        // 既存のicoファイルの場合
        if (ext == ".ico")
        {
            // 有効なICOか検証し、問題なければコピー
            try
            {
                using var testIcon = new Icon(sourceImagePath);
                File.Copy(sourceImagePath, targetIcoPath, true);
                return;
            }
            catch
            {
                // もし破損等でIcon読み込み失敗したら画像として再エンコードを試みる
            }
        }

        using var sourceImage = Image.FromFile(sourceImagePath);
        CreateIcoFromImage(sourceImage, targetIcoPath);
    }

    /// <summary>
    /// Image オブジェクトからマルチサイズ .ico ファイルを生成して保存します。
    /// </summary>
    public static void CreateIcoFromImage(Image sourceImage, string targetIcoPath)
    {
        var frames = new List<(int Size, byte[] PngBytes)>();

        foreach (int size in StandardSizes)
        {
            using var resizedBmp = ResizeImage(sourceImage, size, size);
            using var ms = new MemoryStream();
            resizedBmp.Save(ms, ImageFormat.Png);
            frames.Add((size, ms.ToArray()));
        }

        WriteIcoStream(frames, targetIcoPath);
    }

    /// <summary>
    /// デフォルトの綺麗なWeb/URLアイコンを生成して .ico として保存します。
    /// </summary>
    public static void CreateDefaultIco(string targetIcoPath)
    {
        using var baseBmp = new Bitmap(256, 256, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(baseBmp))
        {
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);

            // 背景の角丸正方形 (モダンなブルー〜インディゴグラデーション)
            var rect = new Rectangle(12, 12, 232, 232);
            using var path = CreateRoundedRectanglePath(rect, 48);
            using var brush = new LinearGradientBrush(
                new Point(0, 0),
                new Point(256, 256),
                Color.FromArgb(255, 37, 99, 235),   // #2563EB Blue
                Color.FromArgb(255, 79, 70, 229)    // #4F46E5 Indigo
            );
            g.FillPath(brush, path);

            // 枠線の微かなハイライト
            using var pen = new Pen(Color.FromArgb(80, 255, 255, 255), 3f);
            g.DrawPath(pen, path);

            // 地球/Webシンボル (白)
            using var iconPen = new Pen(Color.White, 12f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };

            // 外側の円
            g.DrawEllipse(iconPen, 64, 64, 128, 128);

            // 経線 (中央の楕円)
            g.DrawEllipse(iconPen, 88, 64, 80, 128);

            // 緯線 (中央の横線)
            g.DrawLine(iconPen, 64, 128, 192, 128);

            // 上下の緯線
            g.DrawArc(iconPen, 68, 76, 120, 70, 200, 140);
            g.DrawArc(iconPen, 68, 110, 120, 70, 20, 140);
        }

        CreateIcoFromImage(baseBmp, targetIcoPath);
    }

    private static Bitmap ResizeImage(Image image, int width, int height)
    {
        var destBitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        destBitmap.SetResolution(image.HorizontalResolution, image.VerticalResolution);

        using var g = Graphics.FromImage(destBitmap);
        g.SmoothingMode = SmoothingMode.HighQuality;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.CompositingQuality = CompositingQuality.HighQuality;
        g.Clear(Color.Transparent);

        // アスペクト比を維持して中央配置
        float scale = Math.Min((float)width / image.Width, (float)height / image.Height);
        int targetW = Math.Max(1, (int)(image.Width * scale));
        int targetH = Math.Max(1, (int)(image.Height * scale));
        int offsetX = (width - targetW) / 2;
        int offsetY = (height - targetH) / 2;

        using var wrapMode = new ImageAttributes();
        wrapMode.SetWrapMode(WrapMode.TileFlipXY);
        g.DrawImage(image, new Rectangle(offsetX, offsetY, targetW, targetH), 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, wrapMode);

        return destBitmap;
    }

    private static GraphicsPath CreateRoundedRectanglePath(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        int diameter = radius * 2;
        var arc = new Rectangle(rect.Location, new Size(diameter, diameter));

        path.AddArc(arc, 180, 90);
        arc.X = rect.Right - diameter;
        path.AddArc(arc, 270, 90);
        arc.Y = rect.Bottom - diameter;
        path.AddArc(arc, 0, 90);
        arc.X = rect.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>
    /// Windows ICO ファイルフォーマット仕様に準拠して書き出します (Vista以降対応 PNGフレーム埋め込み)
    /// </summary>
    private static void WriteIcoStream(List<(int Size, byte[] PngBytes)> frames, string outputPath)
    {
        string? dir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        using var fs = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None);
        using var bw = new BinaryWriter(fs);

        // ICONDIR Header
        bw.Write((ushort)0); // Reserved. Must be 0.
        bw.Write((ushort)1); // Image type: 1 for icon (.ico)
        bw.Write((ushort)frames.Count); // Number of images

        // Calculate offset to first image data
        // Header = 6 bytes, Entry = 16 bytes each
        int currentOffset = 6 + (16 * frames.Count);

        // ICONDIRENTRY list
        foreach (var frame in frames)
        {
            byte widthByte = frame.Size >= 256 ? (byte)0 : (byte)frame.Size;
            byte heightByte = frame.Size >= 256 ? (byte)0 : (byte)frame.Size;

            bw.Write(widthByte);           // Width
            bw.Write(heightByte);          // Height
            bw.Write((byte)0);             // Color count (0 for 256+ colors)
            bw.Write((byte)0);             // Reserved
            bw.Write((ushort)1);           // Color planes
            bw.Write((ushort)32);          // Bits per pixel (32-bit ARGB PNG)
            bw.Write((uint)frame.PngBytes.Length); // Size of image data in bytes
            bw.Write((uint)currentOffset); // Offset of image data from beginning of file

            currentOffset += frame.PngBytes.Length;
        }

        // Image Data blocks (PNG bytes)
        foreach (var frame in frames)
        {
            bw.Write(frame.PngBytes);
        }

        bw.Flush();
    }
}
