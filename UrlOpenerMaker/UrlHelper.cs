using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace UrlOpenerMaker;

public static class UrlHelper
{
    /// <summary>
    /// URL を正規化します。スキームが省略されている場合は https:// を付与します。
    /// </summary>
    public static string NormalizeUrl(string? rawUrl)
    {
        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            return string.Empty;
        }

        string trimmed = rawUrl.Trim();

        // 既にスキームがあるかチェック (http://, https://, ftp://, ms-settings: など)
        if (!Regex.IsMatch(trimmed, @"^[a-zA-Z][a-zA-Z0-9\+\-\.]*://", RegexOptions.IgnoreCase))
        {
            trimmed = "https://" + trimmed;
        }

        return trimmed;
    }

    /// <summary>
    /// URL から適切な exe ファイル名（拡張子なし）を推測・提案します。
    /// </summary>
    public static string SuggestFileName(string? rawUrl)
    {
        string normalized = NormalizeUrl(rawUrl);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return "UrlOpener";
        }

        try
        {
            if (Uri.TryCreate(normalized, UriKind.Absolute, out var uri))
            {
                string host = uri.Host;

                // www. を除去
                if (host.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
                {
                    host = host.Substring(4);
                }

                // ドメインの主要部分を取得 (例: github.com -> Github, calendar.google.com -> CalendarGoogle)
                var parts = host.Split('.', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2)
                {
                    // 最後のTLD (com, net, jp, co.jp等) を除く
                    string mainPart = parts[0];
                    if (parts.Length > 2 && parts[parts.Length - 1].Length <= 3 && parts[parts.Length - 2].Length <= 3)
                    {
                        // co.jp など
                        mainPart = string.Join("", parts.Take(parts.Length - 2).Select(Capitalize));
                    }
                    else
                    {
                        mainPart = string.Join("", parts.Take(parts.Length - 1).Select(Capitalize));
                    }

                    string safeName = SanitizeFileName(mainPart);
                    if (!string.IsNullOrWhiteSpace(safeName))
                    {
                        return safeName;
                    }
                }
                else if (parts.Length == 1)
                {
                    return SanitizeFileName(Capitalize(parts[0]));
                }
            }
        }
        catch
        {
            // フォールバック
        }

        return "UrlOpener";
    }

    private static string Capitalize(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        if (text.Length == 1) return text.ToUpperInvariant();
        return char.ToUpperInvariant(text[0]) + text.Substring(1);
    }

    /// <summary>
    /// ファイル名として使用できない文字を除去・置換します。
    /// </summary>
    public static string SanitizeFileName(string name)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        string clean = new string(name.Where(c => !invalidChars.Contains(c)).ToArray());
        return Regex.Replace(clean, @"\s+", "");
    }
}
