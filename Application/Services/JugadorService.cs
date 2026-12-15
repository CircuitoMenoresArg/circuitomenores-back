using Application.DTOs.Jugadores;
using Application.Exceptions;
using Application.Interfaces.Persistence;
using Domain.Entities;
using Domain.Exceptions;

namespace Application.Services;

/// <summary>
/// Padrón de jugadores con enmascaramiento de datos sensibles de menores de otras escuelitas.
/// </summary>
public sealed class JugadorService(
    IJugadorRepository jugadorRepo,
    IEscuelitaRepository escuelitaRepo,
    ICategoriaRepository categoriaRepo)
{
    public async Task<IReadOnlyList<JugadorDto>> ListarAsync(
        Guid userId,
        bool esSuperAdmin,
        Guid? escuelitaId = null,
        string? buscar = null,
        Guid? categoriaId = null,
        CancellationToken ct = default)
    {
        var jugadores = await jugadorRepo.GetAllAsync(escuelitaId, buscar, categoriaId, ct);
        return jugadores
            .OrderBy(j => j.Apellido, StringComparer.OrdinalIgnoreCase)
            .ThenBy(j => j.Nombre, StringComparer.OrdinalIgnoreCase)
            .Select(j => MapearDto(j, esSuperAdmin || j.Escuelita.ProfesorId == userId))
            .ToList();
    }

    public async Task<JugadorDto> CrearAsync(
        Guid userId,
        bool esSuperAdmin,
        GuardarJugadorDto dto,
        CancellationToken ct = default)
    {
        var escuelita = await escuelitaRepo.GetByIdAsync(dto.EscuelitaId, ct)
            ?? throw new NotFoundException($"No se encontró la escuelita '{dto.EscuelitaId}'.");

        if (!esSuperAdmin && escuelita.ProfesorId != userId)
        {
            throw new ForbiddenException("No podés registrar alumnos en una escuelita que no te pertenece.");
        }

        var dniNormalizado = Jugador.NormalizarDni(dto.Dni);
        if (dniNormalizado is not null && await jugadorRepo.ExistsByDniAsync(dniNormalizado, null, ct))
        {
            throw new ConflictException($"Ya existe un jugador registrado con el DNI '{dniNormalizado}'.");
        }

        await ValidarCategoriaHabitualAsync(dto.CategoriaHabitualId, ct);

        var jugador = new Jugador(
            Guid.NewGuid(),
            dto.Nombre,
            dto.Apellido,
            dto.EscuelitaId,
            dniNormalizado,
            dto.FechaNacimiento,
            dto.CategoriaHabitualId);

        await jugadorRepo.AddAsync(jugador, ct);

        var creado = await jugadorRepo.GetByIdAsync(jugador.Id, ct)!;
        return MapearDto(creado!, puedeVerPrivados: true);
    }

    public async Task<JugadorDto> ActualizarAsync(
        Guid jugadorId,
        Guid userId,
        bool esSuperAdmin,
        GuardarJugadorDto dto,
        CancellationToken ct = default)
    {
        var jugador = await jugadorRepo.GetTrackedByIdAsync(jugadorId, ct)
            ?? throw new NotFoundException($"No se encontró el jugador '{jugadorId}'.");

        var escuelitaActual = await escuelitaRepo.GetByIdAsync(jugador.EscuelitaId, ct)
            ?? throw new NotFoundException($"No se encontró la escuelita '{jugador.EscuelitaId}'.");

        if (!esSuperAdmin && escuelitaActual.ProfesorId != userId)
        {
            throw new ForbiddenException("No tenés permiso para editar alumnos de otra escuelita.");
        }

        var escuelitaDestino = await escuelitaRepo.GetByIdAsync(dto.EscuelitaId, ct)
            ?? throw new NotFoundException($"No se encontró la escuelita '{dto.EscuelitaId}'.");

        if (!esSuperAdmin && escuelitaDestino.ProfesorId != userId)
        {
            throw new ForbiddenException("No podés transferir alumnos a la escuelita de otro profesor.");
        }

        var dniNormalizado = Jugador.NormalizarDni(dto.Dni);
        if (dniNormalizado is not null && await jugadorRepo.ExistsByDniAsync(dniNormalizado, jugadorId, ct))
        {
            throw new ConflictException($"Ya existe otro jugador registrado con el DNI '{dniNormalizado}'.");
        }

        await ValidarCategoriaHabitualAsync(dto.CategoriaHabitualId, ct);

        jugador.Actualizar(
            dto.Nombre,
            dto.Apellido,
            dniNormalizado,
            dto.FechaNacimiento,
            dto.EscuelitaId,
            dto.CategoriaHabitualId);
        await jugadorRepo.SaveChangesAsync(ct);

        var actualizado = await jugadorRepo.GetByIdAsync(jugadorId, ct)!;
        return MapearDto(actualizado!, puedeVerPrivados: true);
    }

    private async Task ValidarCategoriaHabitualAsync(Guid? categoriaHabitualId, CancellationToken ct)
    {
        if (!categoriaHabitualId.HasValue)
        {
            return;
        }

        if (categoriaHabitualId.Value == Guid.Empty)
        {
            throw new DomainException("La categoría habitual indicada no es válida.");
        }

        if (!await categoriaRepo.ExistsAsync(categoriaHabitualId.Value, ct))
        {
            throw new NotFoundException($"No se encontró la categoría '{categoriaHabitualId.Value}'.");
        }
    }

    private static JugadorDto MapearDto(Jugador j, bool puedeVerPrivados) => new(
        j.Id,
        j.Nombre,
        j.Apellido,
        puedeVerPrivados ? j.Dni : null,
        puedeVerPrivados ? j.FechaNacimiento : null,
        j.EscuelitaId,
        j.Escuelita?.Nombre ?? string.Empty,
        j.CategoriaHabitualId,
        j.CategoriaHabitual?.Nombre);
}
