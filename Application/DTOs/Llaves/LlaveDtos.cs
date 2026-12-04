using System.ComponentModel.DataAnnotations;
using Application.DTOs.Zonas;

namespace Application.DTOs.Llaves;

public sealed record GenerarLlaveDto(
    [Range(1, 16)] int? CuposPorZona = null,
    bool SubirSiguiente = true,
    bool RegenerarSiExisten = false);

public sealed record AsignacionEtiquetaLlaveDto(
    [Required] Guid PartidoId,
    [MaxLength(60)] string? EtiquetaOrigen1,
    [MaxLength(60)] string? EtiquetaOrigen2);

public sealed record EditarEtiquetasLlaveDto(
    [Required] IReadOnlyList<AsignacionEtiquetaLlaveDto> Partidos);

public sealed record PromoverParejaDto(
    [Required] Guid ParejaId,
    [Required] Guid EtapaCategoriaDestinoId,
    [Range(1, 16)] int? CuposPorZonaOrigen = null,
    [Range(1, 16)] int? CuposPorZonaDestino = null,
    bool SubirSiguiente = true);

public sealed record PartidoLlaveDto(
    Guid Id,
    Guid EtapaCategoriaId,
    string InstanciaLlave,
    int OrdenEnLlave,
    string? EtiquetaOrigen1,
    string? EtiquetaOrigen2,
    bool EsBye,
    Guid? PartidoSiguienteId,
    int? SlotSiguiente,
    Guid? Pareja1Id,
    string? Pareja1Nombre,
    string? Escuelita1Nombre,
    Guid? Pareja2Id,
    string? Pareja2Nombre,
    string? Escuelita2Nombre,
    Guid? EtapaSedeJornadaId,
    string? SedeNombre,
    int? NumeroCancha,
    DateTimeOffset? FechaHoraProgramada,
    string Estado,
    Guid? ParejaGanadoraId,
    string? Observacion,
    Guid ConcurrencyToken,
    IReadOnlyList<SetPartidoDto> Sets);

public sealed record LlaveDetalleDto(
    Guid EtapaCategoriaId,
    string CategoriaNombre,
    string TipoFormato,
    string EstadoCategoria,
    int TamanoCuadro,
    int CantidadByes,
    IReadOnlyList<PartidoLlaveDto> Partidos);

public sealed record PromocionResultadoDto(
    Guid ParejaId,
    Guid EtapaCategoriaOrigenId,
    Guid EtapaCategoriaDestinoId,
    LlaveDetalleDto LlaveOrigen,
    LlaveDetalleDto LlaveDestino);
