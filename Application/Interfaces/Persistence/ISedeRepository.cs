using Domain.Entities;

namespace Application.Interfaces.Persistence;

public interface ISedeRepository
{
    Task<IReadOnlyList<EtapaSede>> GetByEtapaAsync(Guid etapaId, CancellationToken ct = default);
    Task<EtapaSede?> GetTrackedByIdAsync(Guid etapaId, Guid sedeId, CancellationToken ct = default);
    Task<EtapaSede?> GetByIdConEtapaAsync(Guid etapaSedeId, CancellationToken ct = default);
    Task<EtapaSedeJornada?> GetTrackedJornadaByIdAsync(Guid etapaId, Guid sedeId, Guid jornadaId, CancellationToken ct = default);
    Task AddSedeAsync(EtapaSede sede, CancellationToken ct = default);
    Task AddJornadaAsync(EtapaSedeJornada jornada, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
