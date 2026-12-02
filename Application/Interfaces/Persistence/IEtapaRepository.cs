using Domain.Entities;

namespace Application.Interfaces.Persistence;

public interface IEtapaRepository
{
    Task<IReadOnlyList<Etapa>> GetAllAsync(CancellationToken ct = default);
    Task<Etapa?> GetByIdDetalleAsync(Guid id, CancellationToken ct = default);
    Task<Etapa?> GetTrackedByIdAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExistsByAnioYNumeroAsync(int anio, int numeroEtapa, CancellationToken ct = default);
    Task AddConCategoriasAsync(Etapa etapa, IReadOnlyList<EtapaCategoria> categorias, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
