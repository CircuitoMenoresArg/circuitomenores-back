using System.ComponentModel.DataAnnotations;
using Domain.Enums;

namespace Application.DTOs.Finanzas;

public sealed record PagoDto(
    Guid Id,
    Guid EtapaId,
    Guid EscuelitaId,
    string EscuelitaNombre,
    decimal Monto,
    string MetodoPago,
    DateTimeOffset FechaPago,
    string? Observacion,
    Guid RegistradoPorId,
    DateTimeOffset CreatedAtUtc);

public sealed record RegistrarPagoDto(
    [Required] Guid EscuelitaId,
    [Range(0.01, 100000000)] decimal Monto,
    MetodoPago MetodoPago,
    DateTimeOffset? FechaPago = null,
    [MaxLength(500)] string? Observacion = null);

public sealed record ResumenEscuelitaDto(
    Guid EscuelitaId,
    string EscuelitaNombre,
    int CantidadAlumnos,
    decimal TotalACobrar,
    decimal PagadoEfectivo,
    decimal PagadoTransferencia,
    decimal TotalPagado,
    decimal SaldoPendiente);

public sealed record ResumenFinanzasEtapaDto(
    Guid EtapaId,
    decimal TotalACobrar,
    decimal PagadoEfectivo,
    decimal PagadoTransferencia,
    decimal TotalPagado,
    decimal SaldoPendiente,
    IReadOnlyList<ResumenEscuelitaDto> Escuelitas);

public sealed record AlumnoInscriptoDto(
    Guid JugadorId,
    string JugadorNombre,
    string CategoriaNombre,
    decimal Arancel);

public sealed record EstadoCuentaEscuelitaDto(
    Guid EtapaId,
    Guid EscuelitaId,
    string EscuelitaNombre,
    int CantidadAlumnos,
    decimal TotalACobrar,
    decimal TotalPagado,
    decimal SaldoPendiente,
    IReadOnlyList<AlumnoInscriptoDto> Alumnos,
    IReadOnlyList<PagoDto> Pagos);
