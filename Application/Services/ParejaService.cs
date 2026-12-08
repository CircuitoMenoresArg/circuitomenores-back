using Application.DTOs.Parejas;
using Application.Exceptions;
using Application.Interfaces.Caching;
using Application.Interfaces.Persistence;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;

namespace Application.Services;

/// <summary>
/// Inscripción y consulta de parejas (propias y mixtas) garantizando unicidad por etapa y snapshot financiero.
/// </summary>
public sealed class ParejaService(
    IParejaRepository parejaRepo,
    IEtapaRepository etapaRepo,
    IJugadorRepository jugadorRepo,
    IPublicCacheService publicCache)
{
    public async Task<IReadOnlyList<ParejaDto>> ListarPorEtapaAsync(
        Guid etapaId,
        Guid userId,
        bool esSuperAdmin,
        Guid? etapaCategoriaId = null,
        Guid? escuelitaId = null,
        CancellationToken ct = default)
    {
        var etapa = await etapaRepo.GetByIdDetalleAsync(etapaId, ct)
            ?? throw new NotFoundException($"No se encontró la etapa '{etapaId}'.");

        var esGestor = esSuperAdmin || etapa.OrganizadorId == userId;
        var parejas = await parejaRepo.GetByEtapaAsync(etapaId, etapaCategoriaId, escuelitaId, ct);

        return parejas
            .Where(p => esGestor ||
                p.EscuelitaJugador1.ProfesorId == userId ||
                p.EscuelitaJugador2.ProfesorId == userId)
            .OrderBy(p => p.EtapaCategoria.Categoria.Orden)
            .ThenBy(p => p.CreatedAtUtc)
            .Select(MapearDto)
            .ToList();
    }

    public async Task<ParejaDto> InscribirAsync(
        Guid etapaId,
        Guid userId,
        bool esSuperAdmin,
        InscribirParejaDto dto,
        CancellationToken ct = default)
    {
        var etapa = await etapaRepo.GetByIdDetalleAsync(etapaId, ct)
            ?? throw new NotFoundException($"No se encontró la etapa '{etapaId}'.");

        var esGestor = esSuperAdmin || etapa.OrganizadorId == userId;
        if (!esGestor && etapa.Estado != EstadoEtapa.InscripcionAbierta)
        {
            throw new ConflictException("La etapa no tiene las inscripciones abiertas.");
        }

        if (esGestor && etapa.Estado is not (EstadoEtapa.InscripcionAbierta or EstadoEtapa.InscripcionCerrada))
        {
            throw new ConflictException("La etapa debe estar en inscripción abierta o cerrada para inscribir parejas.");
        }

        var etapaCategoria = await parejaRepo.GetEtapaCategoriaAsync(etapaId, dto.EtapaCategoriaId, ct)
            ?? throw new NotFoundException($"No se encontró la categoría '{dto.EtapaCategoriaId}' en la etapa.");

        if (etapaCategoria.Estado != EstadoEtapaCategoria.Abierta)
        {
            throw new ConflictException("La categoría ya cerró su etapa de inscripción.");
        }

        if (dto.Jugador1Id == dto.Jugador2Id)
        {
            throw new DomainException("Un jugador no puede formar pareja consigo mismo.");
        }

        var jugador1 = await jugadorRepo.GetByIdAsync(dto.Jugador1Id, ct)
            ?? throw new NotFoundException($"No se encontró el jugador '{dto.Jugador1Id}'.");

        var jugador2 = await jugadorRepo.GetByIdAsync(dto.Jugador2Id, ct)
            ?? throw new NotFoundException($"No se encontró el jugador '{dto.Jugador2Id}'.");

        if (!esGestor &&
            jugador1.Escuelita.ProfesorId != userId &&
            jugador2.Escuelita.ProfesorId != userId)
        {
            throw new ForbiddenException("Solo podés inscribir parejas donde participe al menos un alumno de tu escuelita.");
        }

        if (await parejaRepo.TieneJugadorInscriptoEnEtapaAsync(etapaId, jugador1.Id, ct))
        {
            throw new ConflictException($"El jugador '{jugador1.Nombre} {jugador1.Apellido}' ya está inscripto en esta etapa.");
        }

        if (await parejaRepo.TieneJugadorInscriptoEnEtapaAsync(etapaId, jugador2.Id, ct))
        {
            throw new ConflictException($"El jugador '{jugador2.Nombre} {jugador2.Apellido}' ya está inscripto en esta etapa.");
        }

        var arancel = etapaCategoria.Categoria.TipoFormato == TipoFormatoCategoria.Escuelita4Games
            ? etapa.PrecioEscuelita
            : etapa.PrecioCompetencia;

        var pareja = new Pareja(
            Guid.NewGuid(),
            etapaCategoria.Id,
            jugador1.Id,
            jugador2.Id,
            jugador1.EscuelitaId,
            jugador2.EscuelitaId,
            arancel,
            arancel);

        var insc1 = new InscripcionJugadorEtapa(Guid.NewGuid(), etapa.Id, jugador1.Id, pareja.Id);
        var insc2 = new InscripcionJugadorEtapa(Guid.NewGuid(), etapa.Id, jugador2.Id, pareja.Id);

        await parejaRepo.AddConInscripcionesAsync(pareja, insc1, insc2, ct);
        publicCache.InvalidarEtapa(etapaId);

        var creada = await parejaRepo.GetByIdConDetalleAsync(etapaId, pareja.Id, ct)
            ?? throw new NotFoundException("No se pudo recuperar la pareja recién inscripta.");

        return MapearDto(creada);
    }

    public async Task EliminarAsync(
        Guid etapaId,
        Guid parejaId,
        Guid userId,
        bool esSuperAdmin,
        CancellationToken ct = default)
    {
        var etapa = await etapaRepo.GetByIdDetalleAsync(etapaId, ct)
            ?? throw new NotFoundException($"No se encontró la etapa '{etapaId}'.");

        var pareja = await parejaRepo.GetTrackedByIdAsync(etapaId, parejaId, ct)
            ?? throw new NotFoundException($"No se encontró la pareja '{parejaId}' en la etapa.");

        if (pareja.ZonaId.HasValue || pareja.EtapaCategoria.Estado != EstadoEtapaCategoria.Abierta)
        {
            throw new ConflictException("No se puede eliminar una pareja cuando las zonas ya fueron generadas.");
        }

        var esGestor = esSuperAdmin || etapa.OrganizadorId == userId;
        if (!esGestor)
        {
            if (pareja.EscuelitaJugador1.ProfesorId != userId && pareja.EscuelitaJugador2.ProfesorId != userId)
            {
                throw new ForbiddenException("No tenés permiso para dar de baja una pareja ajena.");
            }

            if (etapa.Estado != EstadoEtapa.InscripcionAbierta)
            {
                throw new ConflictException("Las inscripciones de la etapa ya fueron cerradas.");
            }
        }

        await parejaRepo.DeleteAsync(pareja, ct);
        publicCache.InvalidarEtapa(etapaId);
    }

    public async Task<ParejaDto> ReemplazarJugadorAsync(
        Guid etapaId,
        Guid parejaId,
        ReemplazarJugadorParejaDto dto,
        CancellationToken ct = default)
    {
        var etapa = await etapaRepo.GetByIdDetalleAsync(etapaId, ct)
            ?? throw new NotFoundException($"No se encontró la etapa '{etapaId}'.");

        if (etapa.Estado == EstadoEtapa.Finalizada)
        {
            throw new ConflictException("No se puede modificar una pareja cuando la etapa está finalizada.");
        }

        var pareja = await parejaRepo.GetTrackedByIdAsync(etapaId, parejaId, ct)
            ?? throw new NotFoundException($"No se encontró la pareja '{parejaId}' en la etapa.");

        if (pareja.EtapaCategoria.Estado == EstadoEtapaCategoria.Finalizada)
        {
            throw new ConflictException("No se puede modificar una pareja cuando la categoría ya finalizó.");
        }

        if (dto.JugadorSalienteId != pareja.Jugador1Id && dto.JugadorSalienteId != pareja.Jugador2Id)
        {
            throw new DomainException("El jugador saliente no pertenece a la pareja indicada.");
        }

        if (dto.JugadorSalienteId == dto.JugadorEntranteId)
        {
            throw new DomainException("El jugador entrante debe ser distinto al jugador saliente.");
        }

        if (await parejaRepo.ParejaTienePartidosDisputadosAsync(pareja.Id, ct))
        {
            throw new ConflictException("No se puede reemplazar un jugador porque la pareja ya disputó al menos un partido.");
        }

        var jugadorEntrante = await jugadorRepo.GetByIdAsync(dto.JugadorEntranteId, ct)
            ?? throw new NotFoundException($"No se encontró el jugador '{dto.JugadorEntranteId}'.");

        if (await parejaRepo.TieneJugadorInscriptoEnEtapaAsync(etapaId, jugadorEntrante.Id, ct))
        {
            throw new ConflictException($"El jugador '{jugadorEntrante.Nombre} {jugadorEntrante.Apellido}' ya está inscripto en esta etapa.");
        }

        await parejaRepo.ReemplazarJugadorEnEtapaAsync(
            pareja,
            etapaId,
            dto.JugadorSalienteId,
            jugadorEntrante.Id,
            jugadorEntrante.EscuelitaId,
            ct);

        publicCache.InvalidarEtapa(etapaId);

        var actualizada = await parejaRepo.GetByIdConDetalleAsync(etapaId, pareja.Id, ct)
            ?? throw new NotFoundException("No se pudo recuperar la pareja actualizada.");

        return MapearDto(actualizada);
    }

    private static ParejaDto MapearDto(Pareja p) => new(
        p.Id,
        p.EtapaCategoriaId,
        p.EtapaCategoria.Categoria.Nombre,
        p.EtapaCategoria.Categoria.TipoFormato.ToString(),
        p.Jugador1Id,
        $"{p.Jugador1.Nombre} {p.Jugador1.Apellido}",
        p.EscuelitaJugador1Id,
        p.EscuelitaJugador1.Nombre,
        p.PrecioJugador1,
        p.Jugador2Id,
        $"{p.Jugador2.Nombre} {p.Jugador2.Apellido}",
        p.EscuelitaJugador2Id,
        p.EscuelitaJugador2.Nombre,
        p.PrecioJugador2,
        p.ZonaId,
        p.PosicionEnZona,
        p.CreatedAtUtc);
}
