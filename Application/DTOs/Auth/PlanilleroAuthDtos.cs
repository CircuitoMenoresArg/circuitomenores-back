using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Auth;

public sealed record PlanilleroLoginRequestDto(
    [Required] Guid EtapaSedeId,
    [Required] [MaxLength(20)] string Pin);

public sealed record PlanilleroLoginResponseDto(
    string AccessToken,
    DateTimeOffset ExpiresAtUtc,
    Guid EtapaId,
    Guid EtapaSedeId,
    string EtapaNombre,
    string NombreComplejo);

public sealed record PlanilleroSedeInfoDto(
    Guid EtapaSedeId,
    Guid EtapaId,
    string EtapaNombre,
    string NombreComplejo,
    string EstadoEtapa,
    bool Habilitado);
