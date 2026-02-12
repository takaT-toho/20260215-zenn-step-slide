using Microsoft.EntityFrameworkCore;
using Stepwise.API.Data;
using Stepwise.API.Entities;

namespace Stepwise.API.Services;

public class PinService : IPinService
{
    private readonly StepwiseDbContext _context;
    private readonly IMatchingService _matchingService;

    public PinService(StepwiseDbContext context, IMatchingService matchingService)
    {
        _context = context;
        _matchingService = matchingService;
    }

    public async Task<Pin> CreatePinAsync(Guid sessionId, Guid userId, int slideNumber, float x, float y)
    {
        await EnsureSessionAndUserExist(sessionId, userId);

        var pin = new Pin
        {
            Id = Guid.NewGuid(),
            SessionId = sessionId,
            UserId = userId,
            SlideNumber = slideNumber,
            X = x,
            Y = y,
            Type = PinType.Question,
            CreatedAt = DateTime.UtcNow
        };

        _context.Pins.Add(pin);
        await _context.SaveChangesAsync();

        return pin;
    }

    public async Task<Pin?> GetPinAsync(Guid pinId)
    {
        return await _context.Pins
            .Include(p => p.PinTags)
            .FirstOrDefaultAsync(p => p.Id == pinId);
    }

    public async Task<IEnumerable<Pin>> GetUserPinsAsync(Guid sessionId, Guid userId)
    {
        return await _context.Pins
            .Include(p => p.PinTags)
            .Where(p => p.SessionId == sessionId && p.UserId == userId)
            .ToListAsync();
    }

    public async Task<bool> DeletePinAsync(Guid pinId, Guid userId)
    {
        var pin = await _context.Pins.FindAsync(pinId);
        if (pin == null || pin.UserId != userId)
            return false;

        _context.Pins.Remove(pin);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task AssignTagAsync(Guid pinId, int tagId)
    {
        // Verify Pin exists
        var pin = await _context.Pins.FindAsync(pinId);
        if (pin == null)
        {
            throw new ArgumentException($"Pin with ID {pinId} not found");
        }

        // Check if tag assignment already exists
        var existingPinTag = await _context.PinTags.FindAsync(pinId, tagId);
        if (existingPinTag != null)
        {
            return; // Already assigned, no-op
        }

        var pinTag = new PinTag
        {
            PinId = pinId,
            TagId = tagId,
            AssignedAt = DateTime.UtcNow
        };

        _context.PinTags.Add(pinTag);
        await _context.SaveChangesAsync();
    }

    public async Task<PinCluster?> CheckForMatchAsync(Guid pinId)
    {
        var pin = await _context.Pins
            .Include(p => p.PinTags)
            .FirstOrDefaultAsync(p => p.Id == pinId);

        if (pin == null || !pin.PinTags.Any())
            return null;

        // Get session to check if it uses SlideSet
        var session = await _context.Sessions.FindAsync(pin.SessionId);

        // Check if pin is within a predefined region
        // Use SlideSetRegions if session has a SlideSetId, otherwise use legacy Regions
        (float X1, float Y1, float X2, float Y2)? regionBounds = null;

        if (session?.SlideSetId != null)
        {
            // Use SlideSetRegions
            var slideSetRegion = await _context.SlideSetRegions
                .FirstOrDefaultAsync(r =>
                    r.SlideSetId == session.SlideSetId &&
                    r.SlideNumber == pin.SlideNumber &&
                    pin.X >= r.X1 && pin.X <= r.X2 &&
                    pin.Y >= r.Y1 && pin.Y <= r.Y2);

            if (slideSetRegion != null)
            {
                regionBounds = (slideSetRegion.X1, slideSetRegion.Y1, slideSetRegion.X2, slideSetRegion.Y2);
            }
        }
        else
        {
            // Use legacy Regions
            var region = await _context.Regions
                .FirstOrDefaultAsync(r =>
                    r.SessionId == pin.SessionId &&
                    r.SlideNumber == pin.SlideNumber &&
                    pin.X >= r.X1 && pin.X <= r.X2 &&
                    pin.Y >= r.Y1 && pin.Y <= r.Y2);

            if (region != null)
            {
                regionBounds = (region.X1, region.Y1, region.X2, region.Y2);
            }
        }

        // Find matches: same session, slide, share a tag, and either:
        // - Same region (if pin is in a region)
        // - Close proximity (if pin is not in a region)
        foreach (var pinTag in pin.PinTags)
        {
            List<Pin> matchedPins;

            if (regionBounds != null)
            {
                var bounds = regionBounds.Value;
                // Region-based matching: match all pins within the same region
                matchedPins = await _context.Pins
                    .Include(p => p.PinTags)
                    .Where(p => p.SessionId == pin.SessionId
                        && p.SlideNumber == pin.SlideNumber
                        && p.Id != pin.Id
                        && p.Type == PinType.Question // Only match question pins
                        && p.X >= bounds.X1 && p.X <= bounds.X2
                        && p.Y >= bounds.Y1 && p.Y <= bounds.Y2
                        && p.PinTags.Any(pt => pt.TagId == pinTag.TagId))
                    .ToListAsync();
            }
            else
            {
                // Position-based matching: match pins within tolerance
                matchedPins = await _context.Pins
                    .Include(p => p.PinTags)
                    .Where(p => p.SessionId == pin.SessionId
                        && p.SlideNumber == pin.SlideNumber
                        && p.Id != pin.Id
                        && p.Type == PinType.Question // Only match question pins
                        && Math.Abs(p.X - pin.X) <= StepwiseConstants.MatchingTolerance
                        && Math.Abs(p.Y - pin.Y) <= StepwiseConstants.MatchingTolerance
                        && p.PinTags.Any(pt => pt.TagId == pinTag.TagId))
                    .ToListAsync();
            }

            if (matchedPins.Count >= 1) // 2 or more people total (1 matched + self)
            {
                return await _matchingService.CreateOrUpdateClusterAsync(
                    pin.SessionId, pin.SlideNumber, pinTag.TagId, pin, matchedPins);
            }
        }

        return null;
    }

    // 気になるマークを作成
    public async Task<Pin> CreateAttentionMarkAsync(Guid sessionId, Guid userId, int slideNumber, float x, float y)
    {
        await EnsureSessionAndUserExist(sessionId, userId);

        var pin = new Pin
        {
            Id = Guid.NewGuid(),
            SessionId = sessionId,
            UserId = userId,
            SlideNumber = slideNumber,
            X = x,
            Y = y,
            Type = PinType.Attention,
            CreatedAt = DateTime.UtcNow
        };

        _context.Pins.Add(pin);
        await _context.SaveChangesAsync();

        return pin;
    }

    // ヒートマップ用の集計データを取得
    public async Task<IEnumerable<AttentionHeatmapPoint>> GetAttentionHeatmapAsync(Guid sessionId, int slideNumber)
    {
        var attentionMarks = await _context.Pins
            .Where(p => p.SessionId == sessionId
                && p.SlideNumber == slideNumber
                && p.Type == PinType.Attention)
            .ToListAsync();

        if (!attentionMarks.Any())
            return Enumerable.Empty<AttentionHeatmapPoint>();

        // グループ化: 近い位置のマークを集約
        var groups = new List<AttentionHeatmapPoint>();
        var processed = new HashSet<Guid>();

        foreach (var mark in attentionMarks)
        {
            if (processed.Contains(mark.Id)) continue;

            // 近くのマークを探す
            var nearby = attentionMarks
                .Where(m => !processed.Contains(m.Id)
                    && Math.Abs(m.X - mark.X) <= StepwiseConstants.HeatmapGroupingTolerance
                    && Math.Abs(m.Y - mark.Y) <= StepwiseConstants.HeatmapGroupingTolerance)
                .ToList();

            foreach (var m in nearby)
                processed.Add(m.Id);

            // 中心点を計算
            var centerX = nearby.Average(m => m.X);
            var centerY = nearby.Average(m => m.Y);

            groups.Add(new AttentionHeatmapPoint
            {
                X = centerX,
                Y = centerY,
                Count = nearby.Count,
                Intensity = Math.Min(1.0f, 0.15f + (nearby.Count - 1) * 0.15f) // 0.15から始まり、人数に応じて濃くなる
            });
        }

        return groups;
    }

    // 気になるマークを通常のピンに変換
    public async Task<Pin> ConvertAttentionToQuestionAsync(Guid pinId)
    {
        var pin = await _context.Pins.FindAsync(pinId);
        if (pin == null)
            throw new ArgumentException($"Pin with ID {pinId} not found");

        if (pin.Type != PinType.Attention)
            throw new InvalidOperationException("Only attention marks can be converted");

        pin.Type = PinType.Question;
        await _context.SaveChangesAsync();

        return pin;
    }

    // 興味ヒートマップ: 他ユーザーのピン・質問位置を集計
    public async Task<IEnumerable<AttentionHeatmapPoint>> GetInterestHeatmapAsync(Guid sessionId, int slideNumber)
    {
        // 全ユーザーのピン（question + custom）を取得
        var pins = await _context.Pins
            .Where(p => p.SessionId == sessionId && p.SlideNumber == slideNumber
                && (p.Type == PinType.Question || p.Type == PinType.Custom))
            .ToListAsync();

        // 質問の位置を取得
        var questions = await _context.Questions
            .Where(q => q.SessionId == sessionId && q.SlideNumber == slideNumber)
            .ToListAsync();

        // 位置を統合
        var allPoints = pins.Select(p => (p.X, p.Y))
            .Concat(questions.Select(q => (q.X, q.Y)))
            .ToList();

        if (!allPoints.Any()) return Enumerable.Empty<AttentionHeatmapPoint>();

        // グリッドベースの集計（5%セル）
        const float cellSize = StepwiseConstants.HeatmapCellSize;
        var grid = new Dictionary<(int, int), int>();

        foreach (var (x, y) in allPoints)
        {
            var key = ((int)(x / cellSize), (int)(y / cellSize));
            grid[key] = grid.GetValueOrDefault(key) + 1;
        }

        var maxCount = grid.Values.Max();

        return grid.Select(kvp => new AttentionHeatmapPoint
        {
            X = kvp.Key.Item1 * cellSize + cellSize / 2,
            Y = kvp.Key.Item2 * cellSize + cellSize / 2,
            Count = kvp.Value,
            Intensity = Math.Min(0.35f, 0.15f + (float)kvp.Value / maxCount * 0.2f)
        });
    }

    // 付近のピン・質問を取得
    public async Task<NearbyItemsResult> GetNearbyItemsAsync(Guid sessionId, int slideNumber, float x, float y, float radius = StepwiseConstants.NearbyItemsRadius)
    {
        // 付近のピン（タグ付きのquestionタイプのみ）を取得
        var pins = await _context.Pins
            .Include(p => p.PinTags)
            .Where(p => p.SessionId == sessionId
                && p.SlideNumber == slideNumber
                && p.Type == PinType.Question
                && p.PinTags.Any()
                && Math.Abs(p.X - x) <= radius
                && Math.Abs(p.Y - y) <= radius)
            .ToListAsync();

        // タグ情報を取得
        var tagIds = pins.SelectMany(p => p.PinTags.Select(pt => pt.TagId)).Distinct().ToList();
        var tags = await _context.Tags.Where(t => tagIds.Contains(t.Id)).ToDictionaryAsync(t => t.Id);

        // ピンをタグごとにグループ化
        var pinGroups = pins
            .SelectMany(p => p.PinTags.Select(pt => new { Pin = p, TagId = pt.TagId }))
            .GroupBy(x => x.TagId)
            .Select(g => new NearbyPin
            {
                Id = g.First().Pin.Id,
                TagId = g.Key,
                TagName = tags.TryGetValue(g.Key, out var tag) ? tag.NameJa : "不明",
                ContributorCount = g.Select(x => x.Pin.UserId).Distinct().Count(),
                X = g.Average(x => x.Pin.X),
                Y = g.Average(x => x.Pin.Y)
            })
            .ToList();

        // 付近の質問を取得
        var questions = await _context.Questions
            .Where(q => q.SessionId == sessionId
                && q.SlideNumber == slideNumber
                && Math.Abs(q.X - x) <= radius
                && Math.Abs(q.Y - y) <= radius)
            .Select(q => new NearbyQuestion
            {
                Id = q.Id,
                Content = q.Content,
                ContributorCount = q.ContributorCount,
                X = q.X,
                Y = q.Y
            })
            .ToListAsync();

        // Bug fix: 同じ位置に質問が既にある場合、ピングループを除外する
        // （PostQuestionDirect でピンと質問が同時作成された場合、質問のみ表示する）
        var filteredPinGroups = pinGroups
            .Where(pg => !questions.Any(q =>
                Math.Abs(q.X - pg.X) <= StepwiseConstants.SimilarPinRadius
                && Math.Abs(q.Y - pg.Y) <= StepwiseConstants.SimilarPinRadius))
            .ToList();

        return new NearbyItemsResult
        {
            Pins = filteredPinGroups,
            Questions = questions
        };
    }

    public async Task<SimilarPinsResult> FindSimilarPinsAsync(Guid pinId, int tagId, Guid excludeUserId)
    {
        var pin = await _context.Pins.FindAsync(pinId);
        if (pin == null)
            return new SimilarPinsResult();

        var tag = await _context.Tags.FindAsync(tagId);
        var tagName = tag?.NameJa ?? "不明";

        var similarPins = await _context.Pins
            .Include(p => p.PinTags)
            .Where(p => p.SessionId == pin.SessionId
                && p.SlideNumber == pin.SlideNumber
                && p.Id != pin.Id
                && p.UserId != excludeUserId
                && p.Type == PinType.Question
                && p.PinTags.Any(pt => pt.TagId == tagId)
                && Math.Abs(p.X - pin.X) <= StepwiseConstants.SimilarPinRadius
                && Math.Abs(p.Y - pin.Y) <= StepwiseConstants.SimilarPinRadius)
            .ToListAsync();

        return new SimilarPinsResult
        {
            UniqueUserCount = similarPins.Select(p => p.UserId).Distinct().Count(),
            TagName = tagName
        };
    }

    public async Task<string> GetTagNameAsync(int tagId)
    {
        var tag = await _context.Tags.FindAsync(tagId);
        return tag?.NameJa ?? "質問";
    }

    public async Task<int> CountNearbyPinUsersAsync(Guid sessionId, int slideNumber, float x, float y, int tagId)
    {
        return await _context.Pins
            .Where(p => p.SessionId == sessionId
                && p.SlideNumber == slideNumber
                && p.Type == PinType.Question
                && p.PinTags.Any(pt => pt.TagId == tagId)
                && Math.Abs(p.X - x) <= StepwiseConstants.SimilarPinRadius
                && Math.Abs(p.Y - y) <= StepwiseConstants.SimilarPinRadius)
            .Select(p => p.UserId)
            .Distinct()
            .CountAsync();
    }

    public async Task<bool> IsSessionActiveAsync(Guid sessionId)
    {
        var session = await _context.Sessions.FindAsync(sessionId);
        return session?.IsActive ?? false;
    }

    public async Task UpdateSessionActivityAsync(Guid sessionId)
    {
        var session = await _context.Sessions.FindAsync(sessionId);
        if (session != null)
        {
            session.LastActivityAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }

    public async Task<int> GetSessionParticipantCountAsync(Guid sessionId)
    {
        return await _context.Users
            .Where(u => u.Pins.Any(p => p.SessionId == sessionId))
            .CountAsync();
    }

    public async Task<SessionInfoDto?> GetSessionInfoAsync(Guid sessionId)
    {
        var session = await _context.Sessions
            .Include(s => s.SlideSet)
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session == null) return null;

        var totalSlides = session.SlideSet?.TotalSlides ?? session.TotalSlides;
        var slideAspectRatio = session.SlideSet?.SlideAspectRatio ?? session.SlideAspectRatio;

        return new SessionInfoDto
        {
            TotalSlides = totalSlides,
            SlideAspectRatio = slideAspectRatio,
            CurrentSlide = session.CurrentSlide,
            IsActive = session.IsActive
        };
    }

    public async Task<bool> ChangeSlideAsync(Guid sessionId, int slideNumber)
    {
        var session = await _context.Sessions
            .Include(s => s.SlideSet)
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session == null) return false;

        var totalSlides = session.SlideSet?.TotalSlides ?? session.TotalSlides;
        if (slideNumber < 1 || slideNumber > totalSlides)
            return false;

        session.CurrentSlide = slideNumber;
        session.LastActivityAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<Guid?> FindOriginalPinCreatorAsync(Guid sessionId, int slideNumber, float x, float y, int tagId)
    {
        return await _context.Pins
            .Where(p => p.SessionId == sessionId
                && p.SlideNumber == slideNumber
                && p.Type == PinType.Question
                && p.PinTags.Any(pt => pt.TagId == tagId)
                && Math.Abs(p.X - x) <= StepwiseConstants.SimilarPinRadius
                && Math.Abs(p.Y - y) <= StepwiseConstants.SimilarPinRadius)
            .OrderBy(p => p.CreatedAt)
            .Select(p => (Guid?)p.UserId)
            .FirstOrDefaultAsync();
    }

    public async Task<List<Guid>> FindRiderUserIdsAsync(Guid sessionId, int slideNumber, float x, float y, int tagId, Guid excludeUserId)
    {
        return await _context.Pins
            .Where(p => p.SessionId == sessionId
                && p.SlideNumber == slideNumber
                && p.Type == PinType.Question
                && p.UserId != excludeUserId
                && p.PinTags.Any(pt => pt.TagId == tagId)
                && Math.Abs(p.X - x) <= StepwiseConstants.SimilarPinRadius
                && Math.Abs(p.Y - y) <= StepwiseConstants.SimilarPinRadius)
            .Select(p => p.UserId)
            .Distinct()
            .ToListAsync();
    }

    // セッションとユーザーの存在確認（共通処理）
    private async Task EnsureSessionAndUserExist(Guid sessionId, Guid userId)
    {
        var session = await _context.Sessions.FindAsync(sessionId);
        if (session == null)
        {
            session = new Session
            {
                Id = sessionId,
                Title = "Auto-created Session",
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };
            _context.Sessions.Add(session);
        }

        var user = await _context.Users.FindAsync(userId);
        if (user == null)
        {
            user = new User
            {
                Id = userId,
                CreatedAt = DateTime.UtcNow,
                LastActiveAt = DateTime.UtcNow
            };
            _context.Users.Add(user);
        }
    }
}
