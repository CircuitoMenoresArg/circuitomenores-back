using Application.Interfaces.Persistence;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class UsuarioRepository(AppDbContext dbContext) : IUsuarioRepository
{
    public async Task<IReadOnlyList<Usuario>> GetAllAsync(CancellationToken ct = default)
    {
        return await dbContext.Usuarios
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<Usuario?> GetByEmailAsync(string emailNormalizado, CancellationToken ct = default)
    {
        return await dbContext.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == emailNormalizado, ct);
    }

    public async Task<Usuario?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await dbContext.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id, ct);
    }

    public async Task<Usuario?> GetTrackedByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await dbContext.Usuarios
            .FirstOrDefaultAsync(u => u.Id == id, ct);
    }

    public async Task<bool> ExistsByEmailAsync(string emailNormalizado, CancellationToken ct = default)
    {
        return await dbContext.Usuarios
            .AsNoTracking()
            .AnyAsync(u => u.Email == emailNormalizado, ct);
    }

    public async Task AddAsync(Usuario usuario, CancellationToken ct = default)
    {
        await dbContext.Usuarios.AddAsync(usuario, ct);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        await dbContext.SaveChangesAsync(ct);
    }
}
