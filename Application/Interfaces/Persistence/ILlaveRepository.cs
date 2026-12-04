using Domain.Entities;

namespace Application.Interfaces.Persistence;

public interface ILlaveRepository
{
    Task<EtapaCategoria?> GetEtapaCategoriaParaLlaveAsync(
        Guid etapaId,
        Guid etapaCategoriaId,
        bool tracking = false,
        CancellationToken ct = default);

    Task<IReadOnlyList<Pareja>> GetParejasPromovidasHaciaCategoriaAsync(
        Guid etapaCategoriaDestinoId,
        bool tracking = false,
        CancellationToken ct = default);

    Task<Pareja?> GetTrackedParejaParaPromocionAsync(
        Guid etapaId,
        Guid parejaId,
        CancellationToken ct = default);

    Task<IReadOnlyList<Partido>> GetTrackedPartidosLlaveAsync(
        Guid etapaCategoriaId,
        CancellationToken ct = default);

    Task ReemplazarLlaveAsync(
        IReadOnlyList<Partido> partidosAnteriores,
        IReadOnlyList<Partido> partidosNuevos,
        CancellationToken ct = default);

    Task ReemplazarDosLlavesEnPromocionAsync(
        IReadOnlyList<Partido> anterioresOrigen,
        IReadOnlyList<Partido> nuevosOrigen,
        IReadOnlyList<Partido> anterioresDestino,
        IReadOnlyList<Partido> nuevosDestino,
        CancellationToken ct = default);

    Task SaveChangesConConcurrenciaAsync(CancellationToken ct = default);
}
