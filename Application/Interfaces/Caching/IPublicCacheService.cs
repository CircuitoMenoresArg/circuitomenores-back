namespace Application.Interfaces.Caching;

/// <summary>
/// Caché en memoria para consultas públicas con invalidación explícita por etapa y categoría.
/// </summary>
public interface IPublicCacheService
{
    Task<T> GetOrCreateEtapasPublicadasAsync<T>(Func<Task<T>> factory, CancellationToken ct = default);
    Task<T?> GetOrCreatePorEtapaAsync<T>(Guid etapaId, string cacheKey, Func<Task<T?>> factory, CancellationToken ct = default);
    Task<T?> GetOrCreatePorCategoriaAsync<T>(Guid etapaId, Guid etapaCategoriaId, string cacheKey, Func<Task<T?>> factory, CancellationToken ct = default);
    void InvalidarEtapasPublicadas();
    void InvalidarEtapa(Guid etapaId);
    void InvalidarCategoria(Guid etapaId, Guid etapaCategoriaId);
}
