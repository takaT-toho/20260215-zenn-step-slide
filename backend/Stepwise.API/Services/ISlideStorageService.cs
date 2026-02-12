namespace Stepwise.API.Services;

public interface ISlideStorageService
{
    /// <summary>
    /// Uploads a slide image to storage.
    /// </summary>
    Task UploadSlideAsync(string storageKey, int slideNumber, Stream data);

    /// <summary>
    /// Gets a slide image as a byte array.
    /// </summary>
    Task<byte[]?> GetSlideAsync(string storageKey, int slideNumber);

    /// <summary>
    /// Deletes all slides for a given storage key.
    /// </summary>
    Task DeleteSlidesAsync(string storageKey);

    /// <summary>
    /// Gets the storage key prefix for a given entity ID.
    /// The returned value is stored in the database as SlidesPath.
    /// </summary>
    string GetStorageKey(Guid entityId);
}
