using Domain.Entities;

namespace Application.Interfaces.Persistence;

public interface IParejaRepository
{
    Task<IReadOnlyList<Pareja>> GetByEtapaAsync(
        Guid etapaId,
        Guid? etapaCategoriaId = null,
        Guid? escuelitaId = null,
        CancellationToken ct = default);
    Task<Pareja?> GetByIdConDetalleAsync(Guid etapaId, Guid parejaId, CancellationToken ct = default);
    Task<Pareja?> GetTrackedByIdAsync(Guid etapaId, Guid parejaId, CancellationToken ct = default);
    Task<EtapaCategoria?> GetEtapaCategoriaAsync(Guid etapaId, Guid etapaCategoriaId, CancellationToken ct = default);
    Task<bool> TieneJugadorInscriptoEnEtapaAsync(Guid etapaId, Guid jugadorId, CancellationToken ct = default);
    Task AddConInscripcionesAsync(
        Pareja pareja,
        InscripcionJugadorEtapa insc1,
        InscripcionJugadorEtapa insc2,
        CancellationToken ct = default);
    Task<bool> ParejaTienePartidosDisputadosAsync(Guid parejaId, CancellationToken ct = default);
    Task ReemplazarJugadorEnEtapaAsync(
        Pareja pareja,
        Guid etapaId,
        Guid jugadorSalienteId,
        Guid jugadorEntranteId,
        Guid escuelitaEntranteId,
        CancellationToken ct = default);
    Task DeleteAsync(Pareja pareja, CancellationToken ct = default);
}
