using Application.Exceptions;
using Application.Interfaces.Persistence;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class EtapaRepository(AppDbContext dbContext) : IEtapaRepository
{
    public async Task<IReadOnlyList<Etapa>> GetAllAsync(CancellationToken ct = default)
    {
        return await dbContext.Etapas
            .AsNoTracking()
            .Include(e => e.Organizador)
            .ToListAsync(ct);
    }

    public async Task<Etapa?> GetByIdDetalleAsync(Guid id, CancellationToken ct = default)
    {
        return await dbContext.Etapas
            .AsNoTracking()
            .Include(e => e.Organizador)
            .Include(e => e.EtapaCategorias)
                .ThenInclude(ec => ec.Categoria)
            .FirstOrDefaultAsync(e => e.Id == id, ct);
    }

    public async Task<Etapa?> GetTrackedByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await dbContext.Etapas
            .FirstOrDefaultAsync(e => e.Id == id, ct);
    }

    public async Task<bool> ExistsByAnioYNumeroAsync(int anio, int numeroEtapa, CancellationToken ct = default)
    {
        return await dbContext.Etapas
            .AsNoTracking()
            .AnyAsync(e => e.Anio == anio && e.NumeroEtapa == numeroEtapa, ct);
    }

    public async Task AddConCategoriasAsync(
        Etapa etapa,
        IReadOnlyList<EtapaCategoria> categorias,
        CancellationToken ct = default)
    {
        await using var tx = await dbContext.Database.BeginTransactionAsync(ct);
        try
        {
            await dbContext.Etapas.AddAsync(etapa, ct);
            await dbContext.EtapaCategorias.AddRangeAsync(categorias, ct);
            await dbContext.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync(ct);
            throw new ConflictException($"Ya existe la etapa N° {etapa.NumeroEtapa} para el año {etapa.Anio}.");
        }
    }

    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        await dbContext.SaveChangesAsync(ct);
    }
}
