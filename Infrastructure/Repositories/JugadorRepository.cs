using System.Globalization;
using System.Text;
using Application.Interfaces.Persistence;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class JugadorRepository(AppDbContext dbContext) : IJugadorRepository
{
    public async Task<IReadOnlyList<Jugador>> GetAllAsync(
        Guid? escuelitaId = null,
        string? buscar = null,
        Guid? categoriaId = null,
        CancellationToken ct = default)
    {
        var query = dbContext.Jugadores
            .AsNoTracking()
            .Include(j => j.Escuelita)
            .Include(j => j.CategoriaHabitual)
            .AsQueryable();

        if (escuelitaId.HasValue)
        {
            query = query.Where(j => j.EscuelitaId == escuelitaId.Value);
        }

        if (categoriaId.HasValue)
        {
            query = query.Where(j => j.CategoriaHabitualId == categoriaId.Value);
        }

        var jugadores = await query.ToListAsync(ct);

        if (string.IsNullOrWhiteSpace(buscar))
        {
            return jugadores;
        }

        var tokens = NormalizarParaBusqueda(buscar)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (tokens.Length == 0)
        {
            return jugadores;
        }

        return jugadores
            .Where(j =>
            {
                var textoCompleto = NormalizarParaBusqueda($"{j.Nombre} {j.Apellido} {j.Escuelita.Nombre}");
                return tokens.All(t => textoCompleto.Contains(t, StringComparison.Ordinal));
            })
            .ToList();
    }

    private static string NormalizarParaBusqueda(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return string.Empty;
        }

        var decomposed = texto.Trim().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        var espacioPendiente = false;

        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsWhiteSpace(ch))
            {
                if (sb.Length > 0)
                {
                    espacioPendiente = true;
                }
                continue;
            }

            if (espacioPendiente)
            {
                sb.Append(' ');
                espacioPendiente = false;
            }

            sb.Append(char.ToLowerInvariant(ch));
        }

        return sb.ToString();
    }

    public async Task<Jugador?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await dbContext.Jugadores
            .AsNoTracking()
            .Include(j => j.Escuelita)
            .Include(j => j.CategoriaHabitual)
            .FirstOrDefaultAsync(j => j.Id == id, ct);
    }

    public async Task<Jugador?> GetTrackedByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await dbContext.Jugadores
            .FirstOrDefaultAsync(j => j.Id == id, ct);
    }

    public async Task<bool> ExistsByDniAsync(
        string dniNormalizado,
        Guid? excluirId = null,
        CancellationToken ct = default)
    {
        return await dbContext.Jugadores
            .AsNoTracking()
            .AnyAsync(j => j.Dni == dniNormalizado && (!excluirId.HasValue || j.Id != excluirId.Value), ct);
    }

    public async Task AddAsync(Jugador jugador, CancellationToken ct = default)
    {
        await dbContext.Jugadores.AddAsync(jugador, ct);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        await dbContext.SaveChangesAsync(ct);
    }
}
