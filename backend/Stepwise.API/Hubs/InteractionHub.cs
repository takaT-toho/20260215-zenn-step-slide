using Microsoft.AspNetCore.SignalR;
using Stepwise.API.Services;
using Stepwise.API.Entities;
using Stepwise.LlmAdapter;

namespace Stepwise.API.Hubs;

public class InteractionHub : Hub
{
    private readonly IPinService _pinService;
    private readonly IHighFiveService _highFiveService;
    private readonly IQuestionService _questionService;
    private readonly ILlmProvider _llmProvider;
    private readonly ISpeakerNoteService _speakerNoteService;
    private readonly ILogger<InteractionHub> _logger;

    public InteractionHub(
        IPinService pinService,
        IHighFiveService highFiveService,
        IQuestionService questionService,
        ILlmProvider llmProvider,
        ISpeakerNoteService speakerNoteService,
        ILogger<InteractionHub> logger)
    {
        _pinService = pinService;
        _highFiveService = highFiveService;
        _questionService = questionService;
        _llmProvider = llmProvider;
        _speakerNoteService = speakerNoteService;
        _logger = logger;
    }

    // ──────────────────────────────────────────────
    // Connection lifecycle
    // ──────────────────────────────────────────────

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("Client connected: {ConnectionId}", Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("Client disconnected: {ConnectionId}", Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    // ──────────────────────────────────────────────
    // Session management
    // ──────────────────────────────────────────────

    public async Task JoinSession(string sessionId)
    {
        if (!TryParseGuid(sessionId, out var sessionGuid, "session ID")) return;

        await Groups.AddToGroupAsync(Context.ConnectionId, sessionId);

        // セッション情報を送信
        var sessionInfo = await _pinService.GetSessionInfoAsync(sessionGuid);
        if (sessionInfo != null)
        {
            await Clients.Caller.SendAsync("SessionInfo", new
            {
                TotalSlides = sessionInfo.TotalSlides,
                HasSlides = sessionInfo.HasSlides,
                SlideAspectRatio = sessionInfo.SlideAspectRatio,
                CurrentSlide = sessionInfo.CurrentSlide,
                IsActive = sessionInfo.IsActive
            });
        }
        else
        {
            _logger.LogWarning("Session not found: {SessionId}", sessionId);
        }

        var participantCount = await _pinService.GetSessionParticipantCountAsync(sessionGuid);
        await Clients.Group(sessionId).SendAsync("ParticipantCountUpdated", participantCount);

        // 興味ヒートマップを送信（現在のスライドのデータ）
        var currentSlide = sessionInfo?.CurrentSlide ?? 1;
        var interestHeatmap = await _pinService.GetInterestHeatmapAsync(sessionGuid, currentSlide);
        await Clients.Caller.SendAsync("InterestHeatmapUpdated", new
        {
            slideNumber = currentSlide,
            points = interestHeatmap.Select(p => new { p.X, p.Y, p.Count, p.Intensity })
        });
    }

    public async Task LeaveSession(string sessionId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, sessionId);
    }

    public async Task ChangeSlide(string sessionId, int slideNumber)
    {
        if (!TryParseGuid(sessionId, out var sessionGuid, "session ID")) return;
        if (!await EnsureSessionActiveAsync(sessionGuid)) return;

        var success = await _pinService.ChangeSlideAsync(sessionGuid, slideNumber);
        if (!success)
        {
            await SendErrorAsync("Invalid slide number");
            return;
        }

        _logger.LogInformation("Slide changed to {SlideNumber} in session {SessionId}", slideNumber, sessionId);

        await Clients.OthersInGroup(sessionId).SendAsync("SlideChanged", new
        {
            SlideNumber = slideNumber
        });
    }

    // ──────────────────────────────────────────────
    // Pin operations
    // ──────────────────────────────────────────────

    public async Task PinSlide(string sessionId, int slideNumber, float x, float y)
    {
        var userId = GetUserId();
        if (!TryParseGuid(sessionId, out var sessionGuid, "session ID")) return;
        if (!await EnsureSessionActiveAsync(sessionGuid)) return;

        if (slideNumber < 1 || x < 0 || x > 100 || y < 0 || y > 100)
        {
            await SendErrorAsync("Invalid pin parameters");
            return;
        }

        try
        {
            var pin = await _pinService.CreatePinAsync(sessionGuid, userId, slideNumber, x, y);
            await _pinService.UpdateSessionActivityAsync(sessionGuid);

            await Clients.Caller.SendAsync("PinCreated", new
            {
                id = pin.Id,
                slideNumber = pin.SlideNumber,
                x = pin.X,
                y = pin.Y,
                tags = new List<object>(),
                createdAt = pin.CreatedAt
            });

            await BroadcastInterestHeatmapAsync(sessionId, sessionGuid, slideNumber);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create pin");
            await SendErrorAsync($"Failed to create pin: {ex.Message}");
        }
    }

    public async Task DeletePin(string sessionId, string pinId)
    {
        if (!TryParseGuid(pinId, out var pinGuid, "pin ID")) return;
        if (!TryParseGuid(sessionId, out var sessionGuid, "session ID")) return;

        var userId = GetUserId();

        try
        {
            var pin = await _pinService.GetPinAsync(pinGuid);
            var slideNumber = pin?.SlideNumber ?? 1;

            var deleted = await _pinService.DeletePinAsync(pinGuid, userId);
            if (deleted)
            {
                await Clients.Caller.SendAsync("PinDeleted", new { pinId });
                _logger.LogInformation("Pin {PinId} deleted by user {UserId}", pinId, userId);

                await BroadcastInterestHeatmapAsync(sessionId, sessionGuid, slideNumber);
            }
            else
            {
                await SendErrorAsync("ピンを削除できませんでした");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete pin {PinId}", pinId);
            await SendErrorAsync($"ピンの削除に失敗しました: {ex.Message}");
        }
    }

    // ──────────────────────────────────────────────
    // Tag assignment & matching
    // ──────────────────────────────────────────────

    public async Task AssignTag(string pinId, int tagId)
    {
        if (!TryParseGuid(pinId, out var pinGuid, "pin ID")) return;

        var userId = GetUserId();

        try
        {
            await _pinService.AssignTagAsync(pinGuid, tagId);
            await Clients.Caller.SendAsync("TagAssigned", new { pinId, tagId });

            var pin = await _pinService.GetPinAsync(pinGuid);
            if (pin == null) return;

            // 類似ピン検出 (SimilarPinsFound 通知)
            var similarResult = await _pinService.FindSimilarPinsAsync(pinGuid, tagId, userId);
            if (similarResult.HasSimilarPins)
            {
                await Clients.Caller.SendAsync("SimilarPinsFound", new
                {
                    pinId = pin.Id,
                    slideNumber = pin.SlideNumber,
                    tagId,
                    tagName = similarResult.TagName,
                    similarCount = similarResult.UniqueUserCount,
                    x = pin.X,
                    y = pin.Y,
                    message = $"同じ場所で「{similarResult.TagName}」に興味を持っている人が{similarResult.UniqueUserCount}人います"
                });
            }

            // クラスタマッチング (MatchFound 通知)
            var cluster = await _pinService.CheckForMatchAsync(pinGuid);
            if (cluster != null)
            {
                await NotifyMatchedUsersAsync(cluster.Id);
            }

            await _pinService.UpdateSessionActivityAsync(pin.SessionId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to assign tag {TagId} to pin {PinId}", tagId, pinId);
            await SendErrorAsync($"Failed to assign tag: {ex.Message}");
        }
    }

    // ──────────────────────────────────────────────
    // Attention marks
    // ──────────────────────────────────────────────

    public async Task CreateAttentionMark(string sessionId, int slideNumber, float x, float y)
    {
        var userId = GetUserId();
        if (!TryParseGuid(sessionId, out var sessionGuid, "session ID")) return;
        if (!await EnsureSessionActiveAsync(sessionGuid)) return;

        try
        {
            var pin = await _pinService.CreateAttentionMarkAsync(sessionGuid, userId, slideNumber, x, y);
            await _pinService.UpdateSessionActivityAsync(sessionGuid);

            await Clients.Caller.SendAsync("AttentionMarkCreated", new
            {
                id = pin.Id,
                slideNumber = pin.SlideNumber,
                x = pin.X,
                y = pin.Y,
                type = "attention",
                createdAt = pin.CreatedAt
            });

            await BroadcastAttentionHeatmapAsync(sessionId, sessionGuid, slideNumber);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create attention mark");
            await SendErrorAsync($"Failed to create attention mark: {ex.Message}");
        }
    }

    public async Task ConvertAttentionToQuestion(string pinId)
    {
        if (!TryParseGuid(pinId, out var pinGuid, "pin ID")) return;

        try
        {
            var pin = await _pinService.ConvertAttentionToQuestionAsync(pinGuid);

            await Clients.Caller.SendAsync("AttentionConverted", new
            {
                id = pin.Id,
                slideNumber = pin.SlideNumber,
                x = pin.X,
                y = pin.Y
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to convert attention mark");
            await SendErrorAsync($"変換に失敗しました: {ex.Message}");
        }
    }

    // ──────────────────────────────────────────────
    // Question creation (all via QuestionService)
    // ──────────────────────────────────────────────

    public async Task CreateCustomQuestion(string sessionId, int slideNumber, float x, float y, string content)
    {
        var userId = GetUserId();
        if (!TryParseGuid(sessionId, out var sessionGuid, "session ID")) return;
        if (!await EnsureSessionActiveAsync(sessionGuid)) return;

        if (string.IsNullOrWhiteSpace(content))
        {
            await SendErrorAsync("質問内容を入力してください");
            return;
        }

        try
        {
            var (pin, question) = await _questionService.CreateCustomQuestionAsync(
                sessionGuid, userId, slideNumber, x, y, content);
            await _pinService.UpdateSessionActivityAsync(sessionGuid);

            await Clients.Caller.SendAsync("PinCreated", new
            {
                id = pin.Id,
                slideNumber,
                x,
                y,
                type = "custom",
                tags = new List<object>(),
                createdAt = pin.CreatedAt
            });

            await BroadcastQuestionPostedAsync(sessionId, question, "個人の質問", x, y);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create custom question");
            await SendErrorAsync($"質問の投稿に失敗しました: {ex.Message}");
        }
    }

    public async Task PostQuestionDirect(string sessionId, int slideNumber, float x, float y, int tagId, string content)
    {
        var userId = GetUserId();
        if (!TryParseGuid(sessionId, out var sessionGuid, "session ID")) return;
        if (!await EnsureSessionActiveAsync(sessionGuid)) return;

        if (string.IsNullOrWhiteSpace(content))
        {
            await SendErrorAsync("質問内容を入力してください");
            return;
        }

        try
        {
            var tagName = await _pinService.GetTagNameAsync(tagId);

            // 既存の乗っかりユーザー数を考慮して質問を作成
            var existingPinUserCount = await _pinService.CountNearbyPinUsersAsync(
                sessionGuid, slideNumber, x, y, tagId);

            var pin = await _pinService.CreatePinAsync(sessionGuid, userId, slideNumber, x, y);
            await _pinService.AssignTagAsync(pin.Id, tagId);
            await _pinService.UpdateSessionActivityAsync(sessionGuid);

            var contributorCount = Math.Max(1, existingPinUserCount + 1);
            var question = await _questionService.CreateDirectQuestionAsync(
                sessionGuid, slideNumber, x, y, content, contributorCount);

            await Clients.Caller.SendAsync("PinCreated", new
            {
                id = pin.Id,
                slideNumber,
                x,
                y,
                type = "question",
                tags = new[] { new { id = tagId, nameJa = tagName } },
                createdAt = pin.CreatedAt
            });

            await BroadcastQuestionPostedAsync(sessionId, question, $"{tagName}の質問", x, y);
            await BroadcastInterestHeatmapAsync(sessionId, sessionGuid, slideNumber);

            // 乗っかっていた人たちにピンが質問になったことを通知
            var riderUserIds = await _pinService.FindRiderUserIdsAsync(
                sessionGuid, slideNumber, x, y, tagId, userId);
            if (riderUserIds.Any())
            {
                await Clients.Group(sessionId).SendAsync("PinBecameQuestion", new
                {
                    questionId = question.Id,
                    content = question.Content,
                    tagName,
                    slideNumber,
                    x,
                    y,
                    targetUserIds = riderUserIds.Select(id => id.ToString()).ToList(),
                    contributorCount = question.ContributorCount
                });
            }

            _logger.LogInformation("Question posted directly by user {UserId} on slide {SlideNumber}",
                userId, slideNumber);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to post question directly");
            await SendErrorAsync($"質問の投稿に失敗しました: {ex.Message}");
        }
    }

    // ──────────────────────────────────────────────
    // Question interaction (join / ride-on)
    // ──────────────────────────────────────────────

    public async Task GetNearbyItems(string sessionId, int slideNumber, float x, float y)
    {
        if (!TryParseGuid(sessionId, out var sessionGuid, "session ID")) return;

        try
        {
            var result = await _pinService.GetNearbyItemsAsync(sessionGuid, slideNumber, x, y);
            await Clients.Caller.SendAsync("NearbyItemsResult", new
            {
                pins = result.Pins.Select(p => new { p.Id, p.TagId, p.TagName, p.ContributorCount, p.X, p.Y }),
                questions = result.Questions.Select(q => new { q.Id, q.Content, q.ContributorCount, q.X, q.Y })
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get nearby items");
            await SendErrorAsync($"Failed to get nearby items: {ex.Message}");
        }
    }

    public async Task JoinQuestion(string sessionId, string questionId)
    {
        if (!TryParseGuid(questionId, out var questionGuid, "question ID")) return;
        if (!TryParseGuid(sessionId, out var sessionGuid, "session ID")) return;
        if (!await EnsureSessionActiveAsync(sessionGuid)) return;

        try
        {
            var success = await _questionService.JoinQuestionAsync(questionGuid);
            if (success)
            {
                var question = await _questionService.GetQuestionAsync(questionGuid);
                if (question != null)
                {
                    await Clients.Group(sessionId).SendAsync("QuestionUpdated", new
                    {
                        id = question.Id,
                        contributorCount = question.ContributorCount
                    });

                    await Clients.Caller.SendAsync("JoinedQuestion", new
                    {
                        questionId = question.Id,
                        contributorCount = question.ContributorCount
                    });
                }
            }
            else
            {
                await SendErrorAsync("質問が見つかりません");
            }

            await _pinService.UpdateSessionActivityAsync(sessionGuid);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to join question");
            await SendErrorAsync($"乗っかりに失敗しました: {ex.Message}");
        }
    }

    public async Task JoinPin(string sessionId, int slideNumber, float x, float y, int tagId)
    {
        var userId = GetUserId();
        if (!TryParseGuid(sessionId, out var sessionGuid, "session ID")) return;
        if (!await EnsureSessionActiveAsync(sessionGuid)) return;

        try
        {
            var tagName = await _pinService.GetTagNameAsync(tagId);

            // 軽量な乗っかり: ピンを作成してタグを付与するだけ（質問は作成しない）
            var pin = await _pinService.CreatePinAsync(sessionGuid, userId, slideNumber, x, y);
            await _pinService.AssignTagAsync(pin.Id, tagId);
            await _pinService.UpdateSessionActivityAsync(sessionGuid);

            await Clients.Caller.SendAsync("PinCreated", new
            {
                id = pin.Id,
                slideNumber,
                x,
                y,
                type = "question",
                tags = new[] { new { id = tagId, nameJa = tagName } },
                createdAt = pin.CreatedAt
            });

            // 最初にピンを立てたユーザーに通知
            var originalCreatorId = await _pinService.FindOriginalPinCreatorAsync(
                sessionGuid, slideNumber, x, y, tagId);

            if (originalCreatorId.HasValue && originalCreatorId.Value != userId)
            {
                var riderCount = await _pinService.CountNearbyPinUsersAsync(
                    sessionGuid, slideNumber, x, y, tagId);

                await Clients.Group(sessionId).SendAsync("PinRiddenOn", new
                {
                    tagName,
                    slideNumber,
                    x,
                    y,
                    targetUserId = originalCreatorId.Value,
                    riderCount
                });
            }

            // クラスターマッチングをトリガー
            var cluster = await _pinService.CheckForMatchAsync(pin.Id);
            if (cluster != null)
            {
                await NotifyMatchedUsersAsync(cluster.Id);
            }

            await BroadcastInterestHeatmapAsync(sessionId, sessionGuid, slideNumber);

            _logger.LogInformation("User {UserId} rode on pin at ({X},{Y}) tag {TagId} on slide {SlideNumber}",
                userId, x, y, tagId, slideNumber);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to join pin");
            await SendErrorAsync($"乗っかりに失敗しました: {ex.Message}");
        }
    }

    public async Task JoinPinAndPost(string sessionId, int slideNumber, float x, float y, int tagId, string content)
    {
        var userId = GetUserId();
        if (!TryParseGuid(sessionId, out var sessionGuid, "session ID")) return;
        if (!await EnsureSessionActiveAsync(sessionGuid)) return;

        try
        {
            var tagName = await _pinService.GetTagNameAsync(tagId);

            var existingPinUserCount = await _pinService.CountNearbyPinUsersAsync(
                sessionGuid, slideNumber, x, y, tagId);

            var pin = await _pinService.CreatePinAsync(sessionGuid, userId, slideNumber, x, y);
            await _pinService.AssignTagAsync(pin.Id, tagId);
            await _pinService.UpdateSessionActivityAsync(sessionGuid);

            var question = await _questionService.CreateDirectQuestionAsync(
                sessionGuid, slideNumber, x, y, content, existingPinUserCount + 1);

            await Clients.Caller.SendAsync("PinCreated", new
            {
                id = pin.Id,
                slideNumber,
                x,
                y,
                type = "question",
                tags = new[] { new { id = tagId, nameJa = tagName } },
                createdAt = pin.CreatedAt
            });

            await BroadcastQuestionPostedAsync(sessionId, question,
                $"{tagName}の質問（{question.ContributorCount}人）", x, y);
            await BroadcastInterestHeatmapAsync(sessionId, sessionGuid, slideNumber);

            // 乗っかっていた人たちにピンが質問になったことを通知
            var riderUserIds = await _pinService.FindRiderUserIdsAsync(
                sessionGuid, slideNumber, x, y, tagId, userId);
            if (riderUserIds.Any())
            {
                await Clients.Group(sessionId).SendAsync("PinBecameQuestion", new
                {
                    questionId = question.Id,
                    content = question.Content,
                    tagName,
                    slideNumber,
                    x,
                    y,
                    targetUserIds = riderUserIds.Select(id => id.ToString()).ToList(),
                    contributorCount = question.ContributorCount
                });
            }

            _logger.LogInformation("User {UserId} joined pin and posted question on slide {SlideNumber}",
                userId, slideNumber);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to join pin and post");
            await SendErrorAsync($"乗っかりに失敗しました: {ex.Message}");
        }
    }

    // ──────────────────────────────────────────────
    // High Five
    // ──────────────────────────────────────────────

    public async Task RequestHighFive(string clusterId)
    {
        var userId = GetUserId();
        if (!TryParseGuid(clusterId, out var clusterGuid, "cluster ID")) return;

        try
        {
            // セッションIDを取得するためにクラスタ情報を取得
            var matchData = await _highFiveService.GetMatchNotificationDataAsync(clusterGuid);
            if (matchData == null)
            {
                await SendErrorAsync("クラスタが見つかりません");
                return;
            }

            var result = await _highFiveService.RequestHighFiveAsync(clusterGuid, userId, matchData.SessionId);

            if (result.IsPaired)
            {
                if (result.IsGroupJoin)
                {
                    // グループ参加 → 参加者本人にのみ祝福
                    await Clients.Caller.SendAsync("HighFiveCompleted", new
                    {
                        clusterId = result.ClusterId,
                        pairedUserIds = result.PairedUserIds,
                        slideNumber = result.SlideNumber,
                        tagName = result.TagName,
                        centerX = result.CenterX,
                        centerY = result.CenterY,
                        isGroupJoin = true,
                        groupCount = result.GroupCount,
                    });

                    // 既存メンバーにカウンター更新のみ（ポップアップなし）
                    await Clients.Group(matchData.SessionId.ToString()).SendAsync("HighFiveGroupUpdated", new
                    {
                        clusterId = result.ClusterId,
                        groupCount = result.GroupCount,
                    });
                }
                else
                {
                    // 1対1ペア成立 → 両者にハイタッチ完了を通知
                    await Clients.Group(matchData.SessionId.ToString()).SendAsync("HighFiveCompleted", new
                    {
                        clusterId = result.ClusterId,
                        pairedUserIds = result.PairedUserIds,
                        slideNumber = result.SlideNumber,
                        tagName = result.TagName,
                        centerX = result.CenterX,
                        centerY = result.CenterY,
                        isGroupJoin = false,
                        groupCount = 2,
                    });
                }
            }
            else
            {
                // 待機中 → Callerに待機状態を通知
                await Clients.Caller.SendAsync("HighFiveRequested", new
                {
                    requestId = result.RequestId,
                    clusterId = result.ClusterId,
                    expiresAt = result.ExpiresAt,
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to request high five for cluster {ClusterId}", clusterId);
            await SendErrorAsync($"ハイタッチのリクエストに失敗しました: {ex.Message}");
        }
    }

    // ──────────────────────────────────────────────
    // Question candidates (LLM)
    // ──────────────────────────────────────────────

    public async Task GenerateQuestionCandidates(string sessionId, int slideNumber, int tagId, string? regionName = null)
    {
        if (!TryParseGuid(sessionId, out var sessionGuid, "session ID")) return;

        try
        {
            var tagName = await _pinService.GetTagNameAsync(tagId);
            var context = await _speakerNoteService.GetSlideContextAsync(sessionGuid, slideNumber, regionName);
            var tags = new List<string> { tagName };

            var candidates = await _llmProvider.GenerateQuestionCandidates(
                context.SlideDescription, tags, context.SectionContent);

            await Clients.Caller.SendAsync("QuestionCandidatesGenerated", new
            {
                candidates = candidates.Select(c => new { question = c.Question, intent = c.Intent }),
                slideNumber,
                tagId,
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate question candidates");
            await SendErrorAsync($"質問候補の生成に失敗しました: {ex.Message}");
        }
    }

    public async Task CreateQuestionFromPin(string sessionId, int slideNumber, float x, float y, string content, int tagId)
    {
        var userId = GetUserId();
        if (!TryParseGuid(sessionId, out var sessionGuid, "session ID")) return;
        if (!await EnsureSessionActiveAsync(sessionGuid)) return;

        if (string.IsNullOrWhiteSpace(content))
        {
            await SendErrorAsync("質問内容を入力してください");
            return;
        }

        try
        {
            var tagName = await _pinService.GetTagNameAsync(tagId);
            await _pinService.UpdateSessionActivityAsync(sessionGuid);

            // 既存の乗っかりユーザー数を考慮
            var riderCount = await _pinService.CountNearbyPinUsersAsync(
                sessionGuid, slideNumber, x, y, tagId);
            var contributorCount = Math.Max(1, riderCount);

            var question = await _questionService.CreateDirectQuestionAsync(
                sessionGuid, slideNumber, x, y, content, contributorCount);

            await BroadcastQuestionPostedAsync(sessionId, question, $"{tagName}の質問", x, y);

            // 乗っかっていた人たちにピンが質問になったことを通知
            var riderUserIds = await _pinService.FindRiderUserIdsAsync(
                sessionGuid, slideNumber, x, y, tagId, userId);
            if (riderUserIds.Any())
            {
                await Clients.Group(sessionId).SendAsync("PinBecameQuestion", new
                {
                    questionId = question.Id,
                    content = question.Content,
                    tagName,
                    slideNumber,
                    x,
                    y,
                    targetUserIds = riderUserIds.Select(id => id.ToString()).ToList(),
                    contributorCount = question.ContributorCount
                });
            }

            _logger.LogInformation("Question created from pin by user {UserId} on slide {SlideNumber}",
                userId, slideNumber);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create question from pin");
            await SendErrorAsync($"質問の投稿に失敗しました: {ex.Message}");
        }
    }

    // ──────────────────────────────────────────────
    // Private helpers: broadcasting
    // ──────────────────────────────────────────────

    private async Task NotifyMatchedUsersAsync(Guid clusterId)
    {
        var data = await _highFiveService.GetMatchNotificationDataAsync(clusterId);
        if (data == null) return;

        await Clients.Group(data.SessionId.ToString()).SendAsync("MatchFound", new
        {
            clusterId = data.ClusterId,
            slideNumber = data.SlideNumber,
            tagName = data.TagName,
            participantCount = data.ParticipantCount,
            participantUserIds = data.ParticipantUserIds,
            message = $"同じ箇所で同じ疑問を持った人が{data.ParticipantCount - 1}人います。ハイタッチして質問にしませんか？"
        });
    }

    private async Task BroadcastInterestHeatmapAsync(string sessionId, Guid sessionGuid, int slideNumber)
    {
        var interestHeatmap = await _pinService.GetInterestHeatmapAsync(sessionGuid, slideNumber);
        await Clients.Group(sessionId).SendAsync("InterestHeatmapUpdated", new
        {
            slideNumber,
            points = interestHeatmap.Select(p => new { p.X, p.Y, p.Count, p.Intensity })
        });
    }

    private async Task BroadcastAttentionHeatmapAsync(string sessionId, Guid sessionGuid, int slideNumber)
    {
        var heatmap = await _pinService.GetAttentionHeatmapAsync(sessionGuid, slideNumber);
        await Clients.Group(sessionId).SendAsync("HeatmapUpdated", new
        {
            slideNumber,
            points = heatmap.Select(p => new { p.X, p.Y, p.Count, p.Intensity })
        });
    }

    private async Task BroadcastQuestionPostedAsync(string sessionId, Question question, string displayName, float x, float y)
    {
        await Clients.Group(sessionId).SendAsync("QuestionPosted", new
        {
            id = question.Id,
            slideNumber = question.SlideNumber,
            content = question.Content,
            contributorCount = question.ContributorCount,
            displayName,
            createdAt = question.CreatedAt,
            x,
            y
        });
    }

    // ──────────────────────────────────────────────
    // Private helpers: validation & utilities
    // ──────────────────────────────────────────────

    private bool TryParseGuid(string input, out Guid result, string fieldName)
    {
        if (!string.IsNullOrEmpty(input) && Guid.TryParse(input, out result))
            return true;

        _logger.LogWarning("Invalid or empty {FieldName}: {Input}", fieldName, input);
        Clients.Caller.SendAsync("Error", $"Invalid {fieldName}");
        result = Guid.Empty;
        return false;
    }

    private async Task<bool> EnsureSessionActiveAsync(Guid sessionGuid)
    {
        if (await _pinService.IsSessionActiveAsync(sessionGuid))
            return true;

        await SendErrorAsync("このセッションは終了しています");
        return false;
    }

    private async Task SendErrorAsync(string message)
    {
        await Clients.Caller.SendAsync("Error", message);
    }

    private Guid GetUserId()
    {
        var httpContext = Context.GetHttpContext();
        var userIdParam = httpContext?.Request.Query["userId"].ToString();

        if (!string.IsNullOrEmpty(userIdParam) && Guid.TryParse(userIdParam, out var userId))
            return userId;

        _logger.LogWarning("No valid userId provided in connection. Generating new GUID.");
        return Guid.NewGuid();
    }
}
