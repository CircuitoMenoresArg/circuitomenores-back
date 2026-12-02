using Domain.Entities;

namespace Application.Interfaces.Persistence;

public interface IUsuarioRepository
{
    Task<Usuario?> GetByEmailAsync(string emailNormalizado, CancellationToken ct = default);
    Task<Usuario?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(Usuario usuario, CancellationToken ct = default);
}
