using System.Collections.Concurrent;
using Application.Interfaces.Caching;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;

namespace Infrastructure.Caching;

/// <summary>
/// Implementación en memoria de IPublicCacheService usando tokens de cancelación por etapa y categoría.
/// </summary>
public sealed class MemoryPublicCacheService(IMemoryCache memoryCache) : IPublicCacheService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(2);

    private readonly object _etapasLock = new();
    private CancellationTokenSource _etapasTokenSource = new();
    private readonly ConcurrentDictionary<Guid, CancellationTokenSource> _etapaTokens = new();
    private readonly ConcurrentDictionary<(Guid EtapaId, Guid EtapaCategoriaId), CancellationTokenSource> _categoriaTokens = new();

    public async Task<T> GetOrCreateEtapasPublicadasAsync<T>(
        Func<Task<T>> factory,
        CancellationToken ct = default)
    {
        const string key = "public:etapas";
        if (memoryCache.TryGetValue(key, out T? cached) && cached is not null)
        {
            return cached;
        }

        CancellationToken token;
        lock (_etapasLock)
        {
            token = _etapasTokenSource.Token;
        }

        var value = await factory();
        var options = new MemoryCacheEntryOptions()
            .SetAbsoluteExpiration(CacheDuration)
            .AddExpirationToken(new CancellationChangeToken(token));

        memoryCache.Set(key, value, options);
        return value;
    }

    public async Task<T?> GetOrCreatePorEtapaAsync<T>(
        Guid etapaId,
        string cacheKey,
        Func<Task<T?>> factory,
        CancellationToken ct = default)
    {
        var fullKey = $"public:etapa:{etapaId:N}:{cacheKey}";
        if (memoryCache.TryGetValue(fullKey, out T? cached) && cached is not null)
        {
            return cached;
        }

        var etapaToken = ObtenerTokenEtapa(etapaId);
        var value = await factory();
        if (value is null)
        {
            return default;
        }

        var options = new MemoryCacheEntryOptions()
            .SetAbsoluteExpiration(CacheDuration)
            .AddExpirationToken(new CancellationChangeToken(etapaToken));

        memoryCache.Set(fullKey, value, options);
        return value;
    }

    public async Task<T?> GetOrCreatePorCategoriaAsync<T>(
        Guid etapaId,
        Guid etapaCategoriaId,
        string cacheKey,
        Func<Task<T?>> factory,
        CancellationToken ct = default)
    {
        var fullKey = $"public:etapa:{etapaId:N}:cat:{etapaCategoriaId:N}:{cacheKey}";
        if (memoryCache.TryGetValue(fullKey, out T? cached) && cached is not null)
        {
            return cached;
        }

        var etapaToken = ObtenerTokenEtapa(etapaId);
        var categoriaToken = ObtenerTokenCategoria(etapaId, etapaCategoriaId);

        var value = await factory();
        if (value is null)
        {
            return default;
        }

        var options = new MemoryCacheEntryOptions()
            .SetAbsoluteExpiration(CacheDuration)
            .AddExpirationToken(new CancellationChangeToken(etapaToken))
            .AddExpirationToken(new CancellationChangeToken(categoriaToken));

        memoryCache.Set(fullKey, value, options);
        return value;
    }

    public void InvalidarEtapasPublicadas()
    {
        CancellationTokenSource anterior;
        lock (_etapasLock)
        {
            anterior = _etapasTokenSource;
            _etapasTokenSource = new CancellationTokenSource();
        }

        anterior.Cancel();
    }

    public void InvalidarEtapa(Guid etapaId)
    {
        if (_etapaTokens.TryRemove(etapaId, out var anterior))
        {
            anterior.Cancel();
        }

        foreach (var clave in _categoriaTokens.Keys.Where(k => k.EtapaId == etapaId).ToList())
        {
            if (_categoriaTokens.TryRemove(clave, out var catToken))
            {
                catToken.Cancel();
            }
        }
    }

    public void InvalidarCategoria(Guid etapaId, Guid etapaCategoriaId)
    {
        if (_categoriaTokens.TryRemove((etapaId, etapaCategoriaId), out var catAnterior))
        {
            catAnterior.Cancel();
        }

        // También invalida consultas transversales de la etapa (horarios y buscador).
        if (_etapaTokens.TryRemove(etapaId, out var etapaAnterior))
        {
            etapaAnterior.Cancel();
        }
    }

    private CancellationToken ObtenerTokenEtapa(Guid etapaId)
    {
        var cts = _etapaTokens.GetOrAdd(etapaId, _ => new CancellationTokenSource());
        return cts.Token;
    }

    private CancellationToken ObtenerTokenCategoria(Guid etapaId, Guid etapaCategoriaId)
    {
        var cts = _categoriaTokens.GetOrAdd((etapaId, etapaCategoriaId), _ => new CancellationTokenSource());
        return cts.Token;
    }
}
