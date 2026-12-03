using Application.DTOs.Auth;
using Application.Exceptions;
using Application.Interfaces.Persistence;
using Application.Interfaces.Security;
using Domain.Enums;

namespace Application.UseCases.Auth;

/// <summary>
/// Autenticación y consulta de sede para acceso de planilleros por QR/PIN numérico.
/// </summary>
public sealed class PlanilleroLoginUseCase(
    ISedeRepository sedeRepository,
    IPasswordHasherService passwordHasher,
    IJwtTokenService jwtTokenService)
{
    public async Task<PlanilleroSedeInfoDto> ObtenerInfoSedeAsync(
        Guid etapaSedeId,
        CancellationToken ct = default)
    {
        if (etapaSedeId == Guid.Empty)
        {
            throw new NotFoundException($"No se encontró la sede '{etapaSedeId}'.");
        }

        var sede = await sedeRepository.GetByIdConEtapaAsync(etapaSedeId, ct);
        if (sede is null || sede.Etapa.Estado == EstadoEtapa.Borrador)
        {
            throw new NotFoundException($"No se encontró la sede '{etapaSedeId}'.");
        }

        var habilitado = EstaHabilitadoParaPlanillero(sede.Etapa.Estado);
        return new PlanilleroSedeInfoDto(
            sede.Id,
            sede.EtapaId,
            sede.Etapa.Nombre,
            sede.NombreComplejo,
            sede.Etapa.Estado.ToString(),
            habilitado);
    }

    public async Task<PlanilleroLoginResponseDto> ExecuteAsync(
        PlanilleroLoginRequestDto request,
        CancellationToken ct = default)
    {
        if (request.EtapaSedeId == Guid.Empty || string.IsNullOrWhiteSpace(request.Pin))
        {
            throw new UnauthorizedException("Sede o PIN inválido.");
        }

        var sede = await sedeRepository.GetByIdConEtapaAsync(request.EtapaSedeId, ct);
        if (sede is null || !passwordHasher.Verify(sede.PinPlanilleroHash, request.Pin.Trim()))
        {
            throw new UnauthorizedException("Sede o PIN inválido.");
        }

        if (!EstaHabilitadoParaPlanillero(sede.Etapa.Estado))
        {
            throw new ForbiddenException(
                "El acceso de planillero solo está habilitado con inscripción cerrada o etapa en curso.");
        }

        var token = jwtTokenService.GeneratePlanilleroToken(sede);
        return new PlanilleroLoginResponseDto(
            token.AccessToken,
            token.ExpiresAtUtc,
            sede.EtapaId,
            sede.Id,
            sede.Etapa.Nombre,
            sede.NombreComplejo);
    }

    private static bool EstaHabilitadoParaPlanillero(EstadoEtapa estado) =>
        estado is EstadoEtapa.InscripcionCerrada or EstadoEtapa.EnCurso;
}
