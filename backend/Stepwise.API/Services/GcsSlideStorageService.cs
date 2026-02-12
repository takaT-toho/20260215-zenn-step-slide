using Google.Cloud.Storage.V1;

namespace Stepwise.API.Services;

public class GcsSlideStorageService : ISlideStorageService
{
    private readonly StorageClient _storageClient;
    private readonly string _bucketName;
    private readonly ILogger<GcsSlideStorageService> _logger;

    public GcsSlideStorageService(IConfiguration configuration, ILogger<GcsSlideStorageService> logger)
    {
        _storageClient = StorageClient.Create();
        _bucketName = configuration["Storage:GcsBucket"]
            ?? throw new InvalidOperationException("Storage:GcsBucket configuration is required for GCS storage provider");
        _logger = logger;
    }

    public string GetStorageKey(Guid entityId) => entityId.ToString();

    public async Task UploadSlideAsync(string storageKey, int slideNumber, Stream data)
    {
        var objectName = $"{storageKey}/slide_{slideNumber:D3}.png";
        await _storageClient.UploadObjectAsync(_bucketName, objectName, "image/png", data);
        _logger.LogInformation("Uploaded slide {Number} to gs://{Bucket}/{Object}", slideNumber, _bucketName, objectName);
    }

    public async Task<byte[]?> GetSlideAsync(string storageKey, int slideNumber)
    {
        var objectName = $"{storageKey}/slide_{slideNumber:D3}.png";
        try
        {
            using var ms = new MemoryStream();
            await _storageClient.DownloadObjectAsync(_bucketName, objectName, ms);
            return ms.ToArray();
        }
        catch (Google.GoogleApiException ex) when (ex.HttpStatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task DeleteSlidesAsync(string storageKey)
    {
        var prefix = $"{storageKey}/";
        var objects = _storageClient.ListObjectsAsync(_bucketName, prefix);
        await foreach (var obj in objects)
        {
            await _storageClient.DeleteObjectAsync(_bucketName, obj.Name);
        }
        _logger.LogInformation("Deleted all slides with prefix gs://{Bucket}/{Prefix}", _bucketName, prefix);
    }
}
