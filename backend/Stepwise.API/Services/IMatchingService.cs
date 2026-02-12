using Stepwise.API.Entities;

namespace Stepwise.API.Services;

public interface IMatchingService
{
    Task<PinCluster> CreateOrUpdateClusterAsync(
        Guid sessionId, int slideNumber, int tagId,
        Pin newPin, IEnumerable<Pin> matchedPins);
    Task<PinCluster?> GetClusterAsync(Guid clusterId);
    Task<IEnumerable<PinCluster>> GetSessionClustersAsync(Guid sessionId);
}
