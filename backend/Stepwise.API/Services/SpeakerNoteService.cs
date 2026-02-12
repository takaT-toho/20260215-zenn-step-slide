using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Stepwise.API.Data;

namespace Stepwise.API.Services;

public class SpeakerNoteService : ISpeakerNoteService
{
    private readonly StepwiseDbContext _context;
    private const int MaxFullTextLength = 500;

    public SpeakerNoteService(StepwiseDbContext context)
    {
        _context = context;
    }

    public async Task<SlideContext> GetSlideContextAsync(Guid sessionId, int slideNumber, string? regionName)
    {
        var fallback = new SlideContext($"スライド{slideNumber}", null);

        // Session → SlideSet → SpeakerNotes を取得
        var session = await _context.Sessions
            .AsNoTracking()
            .Where(s => s.Id == sessionId)
            .Select(s => new { s.SlideSetId })
            .FirstOrDefaultAsync();

        if (session?.SlideSetId == null)
            return fallback;

        var speakerNotesJson = await _context.SlideSets
            .AsNoTracking()
            .Where(ss => ss.Id == session.SlideSetId)
            .Select(ss => ss.SpeakerNotes)
            .FirstOrDefaultAsync();

        if (string.IsNullOrEmpty(speakerNotesJson))
            return fallback;

        // JSON → Dictionary<int, string>
        Dictionary<int, string>? notesDict;
        try
        {
            notesDict = JsonSerializer.Deserialize<Dictionary<int, string>>(speakerNotesJson);
        }
        catch
        {
            return fallback;
        }

        if (notesDict == null || !notesDict.TryGetValue(slideNumber, out var noteText) || string.IsNullOrWhiteSpace(noteText))
            return fallback;

        // パース
        var parsed = SpeakerNoteParser.Parse(noteText);

        // リージョン名なしの場合: ノート全文をコンテキストに
        if (string.IsNullOrWhiteSpace(regionName))
        {
            var fullText = TruncateText(noteText, MaxFullTextLength);
            return new SlideContext(fullText, null);
        }

        // リージョン名ありの場合: セクションを検索（正規化 + 完全一致のみ）
        var (_, sectionContent) = SpeakerNoteParser.FindSection(parsed, regionName);

        if (sectionContent != null)
        {
            // セクション一致: overview をスライド説明、セクション本文を背景情報として返す
            var slideDesc = !string.IsNullOrWhiteSpace(parsed.Overview)
                ? parsed.Overview
                : $"スライド{slideNumber}";
            return new SlideContext(slideDesc, sectionContent);
        }

        // セクション不一致: ノート全文をフォールバック（セクション情報なし）
        var fullContext = TruncateText(noteText, MaxFullTextLength);
        return new SlideContext(fullContext, null);
    }

    private static string TruncateText(string text, int maxLength)
    {
        if (text.Length <= maxLength)
            return text;
        return text[..maxLength] + "...";
    }
}
