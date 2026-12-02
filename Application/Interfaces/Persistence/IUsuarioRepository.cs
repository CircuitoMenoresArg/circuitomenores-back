using Domain.Entities;

namespace Application.Interfaces.Persistence;

public interface IUsuarioRepository
{
    Task<IReadOnlyList<Usuario>> GetAllAsync(CancellationToken ct = default);
    Task<Usuario?> GetByEmailAsync(string emailNormalizado, CancellationToken ct = default);
    Task<Usuario?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Usuario?> GetTrackedByIdAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExistsByEmailAsync(string emailNormalizado, CancellationToken ct = default);
    Task AddAsync(Usuario usuario, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
