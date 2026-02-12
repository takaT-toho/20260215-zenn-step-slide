using Microsoft.EntityFrameworkCore;
using Stepwise.API.Data;
using Stepwise.API.Entities;

namespace Stepwise.API.Services;

public class HighFiveService : IHighFiveService
{
    private readonly StepwiseDbContext _context;

    public HighFiveService(StepwiseDbContext context)
    {
        _context = context;
    }

    public async Task<HighFiveResult> RequestHighFiveAsync(Guid clusterId, Guid userId, Guid sessionId)
    {
        // 同一クラスタで既にPaired/GroupJoinedの自分のリクエストがあるか確認
        var existingCompleted = await _context.HighFiveRequests
            .FirstOrDefaultAsync(r => r.ClusterId == clusterId && r.UserId == userId
                && (r.Status == HighFiveRequestStatus.Paired || r.Status == HighFiveRequestStatus.GroupJoined));
        if (existingCompleted != null)
        {
            return new HighFiveResult
            {
                RequestId = existingCompleted.Id,
                ClusterId = clusterId,
                IsPaired = true,
                IsGroupJoin = existingCompleted.Status == HighFiveRequestStatus.GroupJoined,
                ExpiresAt = existingCompleted.ExpiresAt,
                PairedWithUserId = existingCompleted.PairedWithUserId,
                SessionId = sessionId,
            };
        }

        // 同一クラスタで既にPendingの自分のリクエストがあるか確認
        var existingPending = await _context.HighFiveRequests
            .FirstOrDefaultAsync(r => r.ClusterId == clusterId && r.UserId == userId && r.Status == HighFiveRequestStatus.Pending);
        if (existingPending != null)
        {
            return new HighFiveResult
            {
                RequestId = existingPending.Id,
                ClusterId = clusterId,
                IsPaired = false,
                ExpiresAt = existingPending.ExpiresAt,
                SessionId = sessionId,
            };
        }

        // 同一クラスタで他ユーザーのPendingリクエストを検索（FOR UPDATE SKIP LOCKED でレースコンディション対策）
        var pendingRequest = await _context.HighFiveRequests
            .FromSqlRaw(
                """
                SELECT * FROM "HighFiveRequests"
                WHERE "ClusterId" = {0} AND "UserId" != {1} AND "Status" = 0 AND "ExpiresAt" > NOW()
                ORDER BY "CreatedAt" ASC
                LIMIT 1
                FOR UPDATE SKIP LOCKED
                """, clusterId, userId)
            .FirstOrDefaultAsync();

        var now = DateTime.UtcNow;

        if (pendingRequest != null)
        {
            // ペア成立
            pendingRequest.Status = HighFiveRequestStatus.Paired;
            pendingRequest.PairedWithUserId = userId;
            pendingRequest.PairedAt = now;

            var myRequest = new HighFiveRequest
            {
                Id = Guid.NewGuid(),
                ClusterId = clusterId,
                UserId = userId,
                SessionId = sessionId,
                Status = HighFiveRequestStatus.Paired,
                CreatedAt = now,
                ExpiresAt = now.AddSeconds(StepwiseConstants.HighFiveTimeoutSeconds),
                PairedWithUserId = pendingRequest.UserId,
                PairedRequestId = pendingRequest.Id,
                PairedAt = now,
            };

            pendingRequest.PairedRequestId = myRequest.Id;

            _context.HighFiveRequests.Add(myRequest);
            await _context.SaveChangesAsync();

            // クラスタ情報を取得
            var cluster = await _context.PinClusters
                .Include(c => c.Tag)
                .FirstOrDefaultAsync(c => c.Id == clusterId);

            return new HighFiveResult
            {
                RequestId = myRequest.Id,
                ClusterId = clusterId,
                IsPaired = true,
                ExpiresAt = myRequest.ExpiresAt,
                PairedWithUserId = pendingRequest.UserId,
                SlideNumber = cluster?.SlideNumber ?? 0,
                TagName = cluster?.Tag?.NameJa ?? "",
                CenterX = cluster?.CenterX ?? 50f,
                CenterY = cluster?.CenterY ?? 50f,
                SessionId = sessionId,
                PairedUserIds = new List<string> { userId.ToString(), pendingRequest.UserId.ToString() },
            };
        }
        else
        {
            // 同一クラスタに既存ペアがあるかチェック（3人目以降の即時参加）
            var existingPairCount = await _context.HighFiveRequests
                .CountAsync(r => r.ClusterId == clusterId && r.Status == HighFiveRequestStatus.Paired);

            if (existingPairCount > 0)
            {
                // 3人目以降: 即座にグループ参加
                var groupRequest = new HighFiveRequest
                {
                    Id = Guid.NewGuid(),
                    ClusterId = clusterId,
                    UserId = userId,
                    SessionId = sessionId,
                    Status = HighFiveRequestStatus.GroupJoined,
                    CreatedAt = now,
                    ExpiresAt = now,
                };

                _context.HighFiveRequests.Add(groupRequest);
                await _context.SaveChangesAsync();

                var cluster = await _context.PinClusters
                    .Include(c => c.Tag)
                    .FirstOrDefaultAsync(c => c.Id == clusterId);

                var groupCount = await _context.HighFiveRequests
                    .Where(r => r.ClusterId == clusterId
                        && (r.Status == HighFiveRequestStatus.Paired || r.Status == HighFiveRequestStatus.GroupJoined))
                    .Select(r => r.UserId)
                    .Distinct()
                    .CountAsync();

                return new HighFiveResult
                {
                    RequestId = groupRequest.Id,
                    ClusterId = clusterId,
                    IsPaired = true,
                    IsGroupJoin = true,
                    GroupCount = groupCount,
                    ExpiresAt = groupRequest.ExpiresAt,
                    SlideNumber = cluster?.SlideNumber ?? 0,
                    TagName = cluster?.Tag?.NameJa ?? "",
                    CenterX = cluster?.CenterX ?? 50f,
                    CenterY = cluster?.CenterY ?? 50f,
                    SessionId = sessionId,
                    PairedUserIds = new List<string> { userId.ToString() },
                };
            }

            // クラスタ内で最初のハイタッチ者: 待機リクエスト作成
            var newRequest = new HighFiveRequest
            {
                Id = Guid.NewGuid(),
                ClusterId = clusterId,
                UserId = userId,
                SessionId = sessionId,
                Status = HighFiveRequestStatus.Pending,
                CreatedAt = now,
                ExpiresAt = now.AddSeconds(StepwiseConstants.HighFiveTimeoutSeconds),
            };

            _context.HighFiveRequests.Add(newRequest);
            await _context.SaveChangesAsync();

            return new HighFiveResult
            {
                RequestId = newRequest.Id,
                ClusterId = clusterId,
                IsPaired = false,
                ExpiresAt = newRequest.ExpiresAt,
                SessionId = sessionId,
            };
        }
    }

    public async Task<MatchNotificationData?> GetMatchNotificationDataAsync(Guid clusterId)
    {
        var members = await _context.PinClusterMembers
            .AsNoTracking()
            .Include(m => m.Pin)
            .Where(m => m.ClusterId == clusterId)
            .ToListAsync();

        var cluster = await _context.PinClusters.FindAsync(clusterId);
        if (cluster == null) return null;

        var tag = await _context.Tags.FindAsync(cluster.TagId);
        var userIds = members.Select(m => m.Pin.UserId).Distinct().ToList();

        return new MatchNotificationData
        {
            ClusterId = clusterId,
            SlideNumber = cluster.SlideNumber,
            TagName = tag?.NameJa ?? "",
            ParticipantCount = userIds.Count,
            ParticipantUserIds = userIds.Select(id => id.ToString()).ToList(),
            SessionId = cluster.SessionId,
        };
    }
}
