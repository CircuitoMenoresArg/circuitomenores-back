using Application.DTOs.Escuelitas;
using Application.Exceptions;
using Application.Interfaces.Persistence;
using Domain.Entities;
using Domain.Exceptions;

namespace Application.Services;

/// <summary>
/// Gestión del catálogo histórico de escuelitas del circuito.
/// </summary>
public sealed class EscuelitaService(
    IEscuelitaRepository escuelitaRepo,
    IUsuarioRepository usuarioRepo)
{
    public async Task<IReadOnlyList<EscuelitaDto>> ListarAsync(CancellationToken ct = default)
    {
        var escuelitas = await escuelitaRepo.GetAllAsync(ct);
        return escuelitas
            .OrderBy(e => e.Nombre, StringComparer.OrdinalIgnoreCase)
            .Select(MapearDto)
            .ToList();
    }

    public async Task<EscuelitaDto> CrearAsync(GuardarEscuelitaDto dto, CancellationToken ct = default)
    {
        var profesor = await usuarioRepo.GetByIdAsync(dto.ProfesorId, ct)
            ?? throw new NotFoundException($"No se encontró el profesor '{dto.ProfesorId}'.");

        if (!profesor.Activo)
        {
            throw new DomainException("El profesor responsable debe estar activo.");
        }

        var escuelita = new Escuelita(Guid.NewGuid(), dto.Nombre, dto.Localidad, dto.ProfesorId);
        await escuelitaRepo.AddAsync(escuelita, ct);

        var creada = await escuelitaRepo.GetByIdAsync(escuelita.Id, ct)!;
        return MapearDto(creada!);
    }

    public async Task<EscuelitaDto> ActualizarAsync(
        Guid escuelitaId,
        GuardarEscuelitaDto dto,
        CancellationToken ct = default)
    {
        var escuelita = await escuelitaRepo.GetTrackedByIdAsync(escuelitaId, ct)
            ?? throw new NotFoundException($"No se encontró la escuelita '{escuelitaId}'.");

        var profesor = await usuarioRepo.GetByIdAsync(dto.ProfesorId, ct)
            ?? throw new NotFoundException($"No se encontró el profesor '{dto.ProfesorId}'.");

        if (!profesor.Activo)
        {
            throw new DomainException("El profesor responsable debe estar activo.");
        }

        escuelita.Actualizar(dto.Nombre, dto.Localidad, dto.ProfesorId);
        await escuelitaRepo.SaveChangesAsync(ct);

        var actualizada = await escuelitaRepo.GetByIdAsync(escuelitaId, ct)!;
        return MapearDto(actualizada!);
    }

    private static EscuelitaDto MapearDto(Escuelita e) => new(
        e.Id,
        e.Nombre,
        e.Localidad,
        e.ProfesorId,
        e.Profesor?.Nombre ?? string.Empty);
}
