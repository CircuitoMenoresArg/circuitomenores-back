using Domain.Entities;

namespace Application.Interfaces.Persistence;

public interface IZonaRepository
{
    Task<EtapaCategoria?> GetEtapaCategoriaConZonasAsync(
        Guid etapaId,
        Guid etapaCategoriaId,
        bool tracking = false,
        CancellationToken ct = default);

    Task<Zona?> GetTrackedZonaDetalleAsync(
        Guid etapaId,
        Guid zonaId,
        CancellationToken ct = default);

    Task ReemplazarZonasAsync(
        EtapaCategoria etapaCategoria,
        IReadOnlyList<Zona> zonasAnteriores,
        IReadOnlyList<Partido> partidosAnteriores,
        IReadOnlyList<Zona> zonasNuevas,
        IReadOnlyList<Partido> partidosNuevos,
        IReadOnlyDictionary<Pareja, Guid> asignacionesParejas,
        CancellationToken ct = default);

    Task ReubicarParejasYRegenerarPartidosAsync(
        IReadOnlyList<Partido> partidosAnteriores,
        IReadOnlyList<Partido> partidosNuevos,
        CancellationToken ct = default);

    Task SaveChangesConConcurrenciaAsync(CancellationToken ct = default);
}
