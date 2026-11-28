using System.Text.Json;
using Core.Options;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Core.Caching;

// Cache-aside keyed by a version token. Writers bump the version after the DB commit, so entries
// filled from pre-commit reads land under an old version and are never served again.
// Any cache failure degrades to a direct database read.
public sealed class VersionedCache
{
    private const string VersionKey = "learnwebapi:tables:ver";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly IDistributedCache _cache;
    private readonly ILogger<VersionedCache> _logger;
    private readonly DistributedCacheEntryOptions _dataEntry;
    private readonly DistributedCacheEntryOptions _versionEntry;

    public VersionedCache(IDistributedCache cache, IOptions<CacheOptions> options, ILogger<VersionedCache> logger)
    {
        _cache = cache;
        _logger = logger;
        var ttl = TimeSpan.FromSeconds(options.Value.TtlSeconds);
        _dataEntry = new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ttl };
        _versionEntry = new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ttl + TimeSpan.FromHours(1) };
    }

    private static string DataKey(string version, string name) => $"learnwebapi:tables:{version}:{name}";

    public async Task<T?> GetOrCreate<T>(string name, Func<Task<T?>> factory, CancellationToken ct = default) where T : class
    {
        string? version = null;
        try
        {
            version = await _cache.GetStringAsync(VersionKey, ct);
            if (version is null)
            {
                version = Guid.NewGuid().ToString("N");
                await _cache.SetStringAsync(VersionKey, version, _versionEntry, ct);
            }

            var cached = await _cache.GetStringAsync(DataKey(version, name), ct);
            if (cached is not null)
                return JsonSerializer.Deserialize<T>(cached, Json);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Cache read failed for {Name}; using database", name);
            version = null;
        }

        var value = await factory();

        if (value is not null && version is not null)
        {
            try
            {
                await _cache.SetStringAsync(DataKey(version, name), JsonSerializer.Serialize(value, Json), _dataEntry, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Cache write failed for {Name}", name);
            }
        }

        return value;
    }

    public async Task Invalidate(CancellationToken ct = default)
    {
        try
        {
            await _cache.SetStringAsync(VersionKey, Guid.NewGuid().ToString("N"), _versionEntry, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Cache invalidation failed");
        }
    }
}
