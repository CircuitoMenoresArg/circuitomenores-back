using Domain.Entities;
using Domain.Enums;

namespace Application.Interfaces.Persistence;

public interface IPublicRepository
{
    Task<IReadOnlyList<Etapa>> GetEtapasPublicadasAsync(CancellationToken ct = default);

    Task<Etapa?> GetEtapaPublicadaDetalleAsync(Guid etapaId, CancellationToken ct = default);

    Task<bool> EsCategoriaDeEtapaPublicadaAsync(Guid etapaCategoriaId, CancellationToken ct = default);

    Task<EtapaCategoria?> GetCategoriaPublicadaConZonasAsync(
        Guid etapaId,
        Guid etapaCategoriaId,
        CancellationToken ct = default);

    Task<EtapaCategoria?> GetCategoriaPublicadaConLlavesAsync(
        Guid etapaId,
        Guid etapaCategoriaId,
        CancellationToken ct = default);

    Task<IReadOnlyList<Partido>> GetPartidosPublicosEtapaAsync(
        Guid etapaId,
        Guid? sedeId = null,
        Guid? jornadaId = null,
        Guid? etapaCategoriaId = null,
        TipoJornada? tipoJornada = null,
        CancellationToken ct = default);

    Task<IReadOnlyList<Pareja>> GetParejasPublicasEtapaAsync(Guid etapaId, CancellationToken ct = default);
}
