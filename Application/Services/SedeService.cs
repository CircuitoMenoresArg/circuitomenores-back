using Application.DTOs.Sedes;
using Application.Exceptions;
using Application.Interfaces.Caching;
using Application.Interfaces.Persistence;
using Application.Interfaces.Security;
using Domain.Entities;

namespace Application.Services;

/// <summary>
/// Administración de sedes, jornadas horarias y PIN de planillero por etapa.
/// </summary>
public sealed class SedeService(
    ISedeRepository sedeRepo,
    IEtapaRepository etapaRepo,
    IPinGeneratorService pinGenerator,
    IPasswordHasherService passwordHasher,
    IPublicCacheService publicCache)
{
    public async Task<IReadOnlyList<SedeDto>> ListarPorEtapaAsync(Guid etapaId, CancellationToken ct = default)
    {
        _ = await etapaRepo.GetByIdDetalleAsync(etapaId, ct)
            ?? throw new NotFoundException($"No se encontró la etapa '{etapaId}'.");

        var sedes = await sedeRepo.GetByEtapaAsync(etapaId, ct);
        return sedes
            .OrderBy(s => s.NombreComplejo, StringComparer.OrdinalIgnoreCase)
            .Select(MapearSede)
            .ToList();
    }

    public async Task<SedeConPinDto> CrearAsync(Guid etapaId, CrearSedeDto dto, CancellationToken ct = default)
    {
        _ = await etapaRepo.GetTrackedByIdAsync(etapaId, ct)
            ?? throw new NotFoundException($"No se encontró la etapa '{etapaId}'.");

        var pin = pinGenerator.GenerarPinNumerico();
        var pinHash = passwordHasher.Hash(pin);

        var sede = new EtapaSede(Guid.NewGuid(), etapaId, dto.NombreComplejo, dto.Direccion, pinHash);
        await sedeRepo.AddSedeAsync(sede, ct);
        publicCache.InvalidarEtapa(etapaId);

        return new SedeConPinDto(MapearSede(sede), pin);
    }

    public async Task<SedeDto> ActualizarAsync(
        Guid etapaId,
        Guid sedeId,
        ActualizarSedeDto dto,
        CancellationToken ct = default)
    {
        var sede = await sedeRepo.GetTrackedByIdAsync(etapaId, sedeId, ct)
            ?? throw new NotFoundException($"No se encontró la sede '{sedeId}' en la etapa '{etapaId}'.");

        sede.Actualizar(dto.NombreComplejo, dto.Direccion);
        await sedeRepo.SaveChangesAsync(ct);
        publicCache.InvalidarEtapa(etapaId);

        return MapearSede(sede);
    }

    public async Task<PinRotadoDto> RotarPinAsync(Guid etapaId, Guid sedeId, CancellationToken ct = default)
    {
        var sede = await sedeRepo.GetTrackedByIdAsync(etapaId, sedeId, ct)
            ?? throw new NotFoundException($"No se encontró la sede '{sedeId}' en la etapa '{etapaId}'.");

        var nuevoPin = pinGenerator.GenerarPinNumerico();
        sede.ActualizarPinHash(passwordHasher.Hash(nuevoPin));
        await sedeRepo.SaveChangesAsync(ct);

        return new PinRotadoDto(sede.Id, nuevoPin);
    }

    public async Task<JornadaDto> CrearJornadaAsync(
        Guid etapaId,
        Guid sedeId,
        GuardarJornadaDto dto,
        CancellationToken ct = default)
    {
        _ = await sedeRepo.GetTrackedByIdAsync(etapaId, sedeId, ct)
            ?? throw new NotFoundException($"No se encontró la sede '{sedeId}' en la etapa '{etapaId}'.");

        var jornada = new EtapaSedeJornada(
            Guid.NewGuid(),
            sedeId,
            dto.Fecha,
            dto.TipoJornada,
            dto.CantidadCanchas,
            dto.HoraInicio,
            dto.HoraInicioBreak,
            dto.HoraFinBreak,
            dto.DuracionTurnoMinutos);

        await sedeRepo.AddJornadaAsync(jornada, ct);
        publicCache.InvalidarEtapa(etapaId);
        return MapearJornada(jornada);
    }

    public async Task<JornadaDto> ActualizarJornadaAsync(
        Guid etapaId,
        Guid sedeId,
        Guid jornadaId,
        GuardarJornadaDto dto,
        CancellationToken ct = default)
    {
        var jornada = await sedeRepo.GetTrackedJornadaByIdAsync(etapaId, sedeId, jornadaId, ct)
            ?? throw new NotFoundException($"No se encontró la jornada '{jornadaId}'.");

        if (jornada.Cerrada)
        {
            throw new ConflictException("No se puede modificar una jornada que ya fue cerrada.");
        }

        jornada.Actualizar(
            dto.Fecha,
            dto.TipoJornada,
            dto.CantidadCanchas,
            dto.HoraInicio,
            dto.HoraInicioBreak,
            dto.HoraFinBreak,
            dto.DuracionTurnoMinutos);

        await sedeRepo.SaveChangesAsync(ct);
        publicCache.InvalidarEtapa(etapaId);
        return MapearJornada(jornada);
    }

    public async Task<JornadaDto> CerrarJornadaAsync(
        Guid etapaId,
        Guid sedeId,
        Guid jornadaId,
        CancellationToken ct = default)
    {
        var jornada = await sedeRepo.GetTrackedJornadaByIdAsync(etapaId, sedeId, jornadaId, ct)
            ?? throw new NotFoundException($"No se encontró la jornada '{jornadaId}'.");

        if (jornada.Cerrada)
        {
            throw new ConflictException("La jornada ya se encuentra cerrada.");
        }

        jornada.Cerrar();
        await sedeRepo.SaveChangesAsync(ct);
        publicCache.InvalidarEtapa(etapaId);
        return MapearJornada(jornada);
    }

    public async Task<JornadaDto> ReabrirJornadaAsync(
        Guid etapaId,
        Guid sedeId,
        Guid jornadaId,
        CancellationToken ct = default)
    {
        var jornada = await sedeRepo.GetTrackedJornadaByIdAsync(etapaId, sedeId, jornadaId, ct)
            ?? throw new NotFoundException($"No se encontró la jornada '{jornadaId}'.");

        if (!jornada.Cerrada)
        {
            throw new ConflictException("La jornada ya se encuentra abierta.");
        }

        jornada.Reabrir();
        await sedeRepo.SaveChangesAsync(ct);
        publicCache.InvalidarEtapa(etapaId);
        return MapearJornada(jornada);
    }

    private static SedeDto MapearSede(EtapaSede s) => new(
        s.Id,
        s.EtapaId,
        s.NombreComplejo,
        s.Direccion,
        s.Jornadas
            .OrderBy(j => j.Fecha)
            .ThenBy(j => j.HoraInicio)
            .Select(MapearJornada)
            .ToList());

    private static JornadaDto MapearJornada(EtapaSedeJornada j) => new(
        j.Id,
        j.Fecha,
        j.TipoJornada.ToString(),
        j.CantidadCanchas,
        j.HoraInicio,
        j.HoraInicioBreak,
        j.HoraFinBreak,
        j.DuracionTurnoMinutos,
        j.Cerrada);
}
