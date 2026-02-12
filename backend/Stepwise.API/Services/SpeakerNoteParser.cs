using System.Text;

namespace Stepwise.API.Services;

/// <summary>
/// スピーカーノートのテキストを「# セクション名」フォーマットで構造化するユーティリティ。
/// </summary>
public static class SpeakerNoteParser
{
    public record ParsedNote(
        string Overview,
        Dictionary<string, string> Sections
    );

    /// <summary>
    /// スピーカーノートのテキストを概要とセクションに分解する。
    /// "# " で始まる行をセクションヘッダとして認識する。
    /// </summary>
    public static ParsedNote Parse(string? noteText)
    {
        if (string.IsNullOrWhiteSpace(noteText))
            return new ParsedNote("", new Dictionary<string, string>());

        var lines = noteText.Split('\n');
        var overview = new List<string>();
        var sections = new Dictionary<string, string>();
        string? currentSection = null;
        var currentBody = new List<string>();

        foreach (var line in lines)
        {
            if (line.StartsWith("# "))
            {
                // 前のセクションを保存
                if (currentSection != null)
                {
                    sections[currentSection] = string.Join("\n", currentBody).Trim();
                }

                currentSection = line[2..].Trim();
                currentBody.Clear();
            }
            else if (currentSection != null)
            {
                currentBody.Add(line);
            }
            else
            {
                overview.Add(line);
            }
        }

        // 最後のセクションを保存
        if (currentSection != null)
        {
            sections[currentSection] = string.Join("\n", currentBody).Trim();
        }

        return new ParsedNote(string.Join("\n", overview).Trim(), sections);
    }

    /// <summary>
    /// リージョン名に一致するセクションを検索する。
    /// 全角/半角を正規化した上で完全一致のみ行う。
    /// 部分一致は行わない（類似セクション名で誤マッチするため）。
    /// </summary>
    public static (string? SectionName, string? SectionContent) FindSection(
        ParsedNote parsed, string regionName)
    {
        if (string.IsNullOrWhiteSpace(regionName) || parsed.Sections.Count == 0)
            return (null, null);

        var normalizedRegion = NormalizeForMatch(regionName.Trim());

        foreach (var kvp in parsed.Sections)
        {
            if (string.Equals(NormalizeForMatch(kvp.Key), normalizedRegion, StringComparison.OrdinalIgnoreCase))
                return (kvp.Key, kvp.Value);
        }

        return (null, null);
    }

    /// <summary>
    /// 全角英数字・全角スペースを半角に正規化する。
    /// Ａ-Ｚ → A-Z, ａ-ｚ → a-z, ０-９ → 0-9, 全角スペース → 半角スペース
    /// </summary>
    internal static string NormalizeForMatch(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var c in s)
        {
            if (c >= '０' && c <= '９')
                sb.Append((char)(c - '０' + '0'));
            else if (c >= 'Ａ' && c <= 'Ｚ')
                sb.Append((char)(c - 'Ａ' + 'A'));
            else if (c >= 'ａ' && c <= 'ｚ')
                sb.Append((char)(c - 'ａ' + 'a'));
            else if (c == '\u3000') // 全角スペース
                sb.Append(' ');
            else
                sb.Append(c);
        }
        return sb.ToString();
    }
}
