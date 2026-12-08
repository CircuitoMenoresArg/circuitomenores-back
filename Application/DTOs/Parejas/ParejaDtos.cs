using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Parejas;

public sealed record ParejaDto(
    Guid Id,
    Guid EtapaCategoriaId,
    string CategoriaNombre,
    string TipoFormato,
    Guid Jugador1Id,
    string Jugador1Nombre,
    Guid Escuelita1Id,
    string Escuelita1Nombre,
    decimal PrecioJugador1,
    Guid Jugador2Id,
    string Jugador2Nombre,
    Guid Escuelita2Id,
    string Escuelita2Nombre,
    decimal PrecioJugador2,
    Guid? ZonaId,
    int? PosicionEnZona,
    DateTimeOffset CreatedAtUtc);

public sealed record InscribirParejaDto(
    [Required] Guid EtapaCategoriaId,
    [Required] Guid Jugador1Id,
    [Required] Guid Jugador2Id);

public sealed record ReemplazarJugadorParejaDto(
    [Required] Guid JugadorSalienteId,
    [Required] Guid JugadorEntranteId);
