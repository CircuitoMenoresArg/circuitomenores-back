using Domain.Entities;
using Domain.Enums;

namespace Application.Interfaces.Persistence;

public interface IPartidoRepository
{
    Task<IReadOnlyList<Partido>> GetPartidosEtapaParaHorariosAsync(
        Guid etapaId,
        Guid? sedeId = null,
        Guid? jornadaId = null,
        Guid? etapaCategoriaId = null,
        CancellationToken ct = default);

    Task<IReadOnlyList<EtapaSedeJornada>> GetJornadasByIdsAsync(
        Guid etapaId,
        IReadOnlyList<Guid> jornadaIds,
        CancellationToken ct = default);

    Task<IReadOnlyList<Partido>> GetTrackedPartidosParaGrilladoAsync(
        Guid etapaId,
        TipoJornada tipoJornada,
        IReadOnlyList<Guid>? etapaCategoriaIds,
        IReadOnlyList<Guid> jornadaIds,
        CancellationToken ct = default);

    Task<Partido?> GetTrackedByIdEnEtapaAsync(
        Guid etapaId,
        Guid partidoId,
        CancellationToken ct = default);

    Task<Partido?> GetTrackedByIdParaPlanilleroAsync(
        Guid partidoId,
        CancellationToken ct = default);

    Task<IReadOnlyList<Partido>> GetPartidosPorSedeAsync(
        Guid etapaId,
        Guid etapaSedeId,
        Guid? jornadaId = null,
        int? numeroCancha = null,
        EstadoPartido? estado = null,
        CancellationToken ct = default);

    Task<IReadOnlyList<Partido>> GetPartidosEnJornadaAsync(
        Guid etapaId,
        Guid jornadaId,
        Guid excluirPartidoId,
        CancellationToken ct = default);

    Task<IReadOnlyList<Partido>> GetPartidosDeParejasEnEtapaAsync(
        Guid etapaId,
        Guid? pareja1Id,
        Guid? pareja2Id,
        Guid excluirPartidoId,
        CancellationToken ct = default);

    Task EjecutarEnTransaccionAsync(
        Func<CancellationToken, Task> accion,
        CancellationToken ct = default);

    Task ReemplazarSetsAsync(
        Partido partido,
        IReadOnlyList<SetPartido> nuevosSets,
        CancellationToken ct = default);

    Task SaveChangesConConcurrenciaAsync(CancellationToken ct = default);
}
