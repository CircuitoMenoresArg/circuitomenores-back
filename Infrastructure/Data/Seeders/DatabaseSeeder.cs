using Application.Interfaces.Security;
using Domain.Constants;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Security;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data.Seeders;

/// <summary>
/// Seed idempotente de datos iniciales para entornos o pruebas.
/// </summary>
public static class DatabaseSeeder
{
    public static async Task SeedAsync(
        AppDbContext dbContext,
        IPasswordHasherService? passwordHasher = null,
        SuperAdminSeedOptions? superAdminOptions = null,
        CancellationToken ct = default)
    {
        var existingIds = await dbContext.Categorias
            .Select(c => c.Id)
            .ToListAsync(ct);

        var missing = CategoriasIniciales.Todas
            .Where(c => !existingIds.Contains(c.Id))
            .ToList();

        if (missing.Count > 0)
        {
            await dbContext.Categorias.AddRangeAsync(missing, ct);
            await dbContext.SaveChangesAsync(ct);
        }

        if (passwordHasher is not null &&
            superAdminOptions is not null &&
            !string.IsNullOrWhiteSpace(superAdminOptions.Email) &&
            !string.IsNullOrWhiteSpace(superAdminOptions.Password))
        {
            var emailNormalizado = Usuario.NormalizarEmail(superAdminOptions.Email);
            var exists = await dbContext.Usuarios
                .AnyAsync(u => u.Email == emailNormalizado, ct);

            if (!exists)
            {
                var nombre = string.IsNullOrWhiteSpace(superAdminOptions.Nombre)
                    ? "SuperAdmin"
                    : superAdminOptions.Nombre;

                var superAdmin = new Usuario(
                    Guid.NewGuid(),
                    nombre,
                    emailNormalizado,
                    passwordHasher.Hash(superAdminOptions.Password),
                    RolUsuario.SuperAdmin,
                    activo: true);

                await dbContext.Usuarios.AddAsync(superAdmin, ct);
                await dbContext.SaveChangesAsync(ct);
            }
        }
    }
}
