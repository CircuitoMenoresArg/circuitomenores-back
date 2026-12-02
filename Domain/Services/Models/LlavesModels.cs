using Domain.Enums;

namespace Domain.Services.Models;

/// <summary>
/// Clasificación actual de una zona para armar o resolver llaves.
/// </summary>
public sealed record ZonaClasificados(
    string NombreZona,
    IReadOnlyList<FilaTablaZona> Filas,
    bool ZonaCompleta);

/// <summary>
/// Opciones de armado de cuadro de llaves según formato de categoría.
/// </summary>
public sealed record OpcionesLlave(
    TipoFormatoCategoria Formato,
    int? CuposPorZona = null,
    bool SubirSiguiente = true);

/// <summary>
/// Partido/nodo dentro de un cuadro de llaves eliminatorias.
/// </summary>
public sealed record NodoLlave(
    Guid NodoId,
    InstanciaLlave Instancia,
    int Orden,
    string? Etiqueta1,
    string? Etiqueta2,
    Guid? PartidoSiguienteId,
    int? SlotSiguiente,
    Guid? Pareja1Id,
    Guid? Pareja2Id,
    EstadoPartido Estado = EstadoPartido.Programado,
    Guid? GanadorId = null);

/// <summary>
/// Cuadro completo de llaves generado o resuelto.
/// </summary>
public sealed record LlaveResult(
    int TamanoCuadro,
    int CantidadByes,
    IReadOnlyList<NodoLlave> Nodos);

/// <summary>
/// Resultado de propagar o corregir un ganador dentro de una llave.
/// </summary>
public sealed record CorreccionResult(
    IReadOnlyList<NodoLlave> Nodos,
    IReadOnlyList<Guid> NodosAfectados,
    IReadOnlyList<Guid> NodosReseteados);

/// <summary>
/// Resultado combinado de promover una pareja de categoría entre el sábado y el domingo.
/// </summary>
public sealed record PromocionResult(
    LlaveResult LlaveOrigen,
    LlaveResult LlaveDestino);
