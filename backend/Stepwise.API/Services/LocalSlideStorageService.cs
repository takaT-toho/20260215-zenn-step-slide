namespace Stepwise.API.Services;

public class LocalSlideStorageService : ISlideStorageService
{
    private readonly string _basePath;
    private readonly ILogger<LocalSlideStorageService> _logger;

    public LocalSlideStorageService(IConfiguration configuration, ILogger<LocalSlideStorageService> logger)
    {
        _basePath = configuration["Storage:LocalBasePath"] ?? "/app/slides";
        _logger = logger;
    }

    public string GetStorageKey(Guid entityId) => Path.Combine(_basePath, entityId.ToString());

    public async Task UploadSlideAsync(string storageKey, int slideNumber, Stream data)
    {
        Directory.CreateDirectory(storageKey);
        var filePath = Path.Combine(storageKey, $"slide_{slideNumber:D3}.png");
        await using var fs = File.Create(filePath);
        await data.CopyToAsync(fs);
        _logger.LogInformation("Saved slide {Number} to {Path}", slideNumber, filePath);
    }

    public async Task<byte[]?> GetSlideAsync(string storageKey, int slideNumber)
    {
        var filePath = Path.Combine(storageKey, $"slide_{slideNumber:D3}.png");
        if (!File.Exists(filePath)) return null;
        return await File.ReadAllBytesAsync(filePath);
    }

    public Task DeleteSlidesAsync(string storageKey)
    {
        if (Directory.Exists(storageKey))
        {
            Directory.Delete(storageKey, recursive: true);
            _logger.LogInformation("Deleted slides directory: {Path}", storageKey);
        }
        return Task.CompletedTask;
    }
}
