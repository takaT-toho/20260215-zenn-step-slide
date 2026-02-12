using Microsoft.EntityFrameworkCore;
using Stepwise.API.Data;
using Stepwise.API.Entities;

namespace Stepwise.API.Services;

public class MatchingService : IMatchingService
{
    private readonly StepwiseDbContext _context;

    public MatchingService(StepwiseDbContext context)
    {
        _context = context;
    }

    public async Task<PinCluster> CreateOrUpdateClusterAsync(
        Guid sessionId, int slideNumber, int tagId,
        Pin newPin, IEnumerable<Pin> matchedPins)
    {
        // Search existing cluster
        var existingCluster = await _context.PinClusters
            .Include(c => c.Members)
            .FirstOrDefaultAsync(c =>
                c.SessionId == sessionId &&
                c.SlideNumber == slideNumber &&
                c.TagId == tagId &&
                c.Members.Any(m => matchedPins.Select(p => p.Id).Contains(m.PinId)));

        if (existingCluster != null)
        {
            // Add to existing cluster
            if (!existingCluster.Members.Any(m => m.PinId == newPin.Id))
            {
                existingCluster.Members.Add(new PinClusterMember
                {
                    ClusterId = existingCluster.Id,
                    PinId = newPin.Id,
                    JoinedAt = DateTime.UtcNow
                });
                existingCluster.PinCount++;
                existingCluster.UpdatedAt = DateTime.UtcNow;

                RecalculateCenter(existingCluster);
            }

            await _context.SaveChangesAsync();
            return existingCluster;
        }

        // Create new cluster
        // Include newPin in the initial calculation
        var allPins = matchedPins.Append(newPin).ToList();
        var cluster = new PinCluster
        {
            Id = Guid.NewGuid(),
            SessionId = sessionId,
            SlideNumber = slideNumber,
            TagId = tagId,
            CenterX = allPins.Average(p => p.X),
            CenterY = allPins.Average(p => p.Y),
            PinCount = allPins.Count,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        foreach (var pin in allPins)
        {
            cluster.Members.Add(new PinClusterMember
            {
                ClusterId = cluster.Id,
                PinId = pin.Id,
                JoinedAt = DateTime.UtcNow
            });
        }

        _context.PinClusters.Add(cluster);
        await _context.SaveChangesAsync();

        return cluster;
    }

    public async Task<PinCluster?> GetClusterAsync(Guid clusterId)
    {
        return await _context.PinClusters
            .Include(c => c.Members)
            .ThenInclude(m => m.Pin)
            .Include(c => c.Tag)
            .FirstOrDefaultAsync(c => c.Id == clusterId);
    }

    public async Task<IEnumerable<PinCluster>> GetSessionClustersAsync(Guid sessionId)
    {
        return await _context.PinClusters
            .Include(c => c.Tag)
            .Where(c => c.SessionId == sessionId)
            .ToListAsync();
    }

    private void RecalculateCenter(PinCluster cluster)
    {
        if (cluster.Members == null || !cluster.Members.Any())
        {
            return;
        }

        // Members.Pin が読み込まれている場合のみ再計算
        var pinsWithData = cluster.Members
            .Where(m => m.Pin != null)
            .Select(m => m.Pin)
            .ToList();

        if (pinsWithData.Any())
        {
            cluster.CenterX = pinsWithData.Average(p => p.X);
            cluster.CenterY = pinsWithData.Average(p => p.Y);
        }
    }
}
