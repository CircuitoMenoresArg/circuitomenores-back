using Domain.Entities;

namespace Application.Interfaces.Persistence;

public interface IPagoRepository
{
    Task<IReadOnlyList<PagoEscuelita>> GetByEtapaAsync(Guid etapaId, Guid? escuelitaId = null, CancellationToken ct = default);
    Task<PagoEscuelita?> GetTrackedByIdAsync(Guid etapaId, Guid pagoId, CancellationToken ct = default);
    Task AddAsync(PagoEscuelita pago, CancellationToken ct = default);
    Task DeleteAsync(PagoEscuelita pago, CancellationToken ct = default);
}
