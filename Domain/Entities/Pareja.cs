using Domain.Common;
using Domain.Exceptions;

namespace Domain.Entities;

/// <summary>
/// Pareja inscripta en una categoría de etapa, con snapshot histórico de escuelita y precio por jugador.
/// </summary>
public class Pareja : BaseEntity
{
    private Pareja()
    {
    }

    public Pareja(
        Guid id,
        Guid etapaCategoriaId,
        Guid jugador1Id,
        Guid jugador2Id,
        Guid escuelitaJugador1Id,
        Guid escuelitaJugador2Id,
        decimal precioJugador1,
        decimal precioJugador2,
        DateTimeOffset? createdAtUtc = null)
    {
        Id = DomainGuard.NotEmpty(id, "El identificador de la pareja no puede ser vacío.");
        EtapaCategoriaId = DomainGuard.NotEmpty(etapaCategoriaId, "La categoría de la etapa es obligatoria.");
        Jugador1Id = DomainGuard.NotEmpty(jugador1Id, "El jugador 1 es obligatorio.");
        Jugador2Id = DomainGuard.NotEmpty(jugador2Id, "El jugador 2 es obligatorio.");

        if (Jugador1Id == Jugador2Id)
        {
            throw new DomainException("Un jugador no puede formar pareja consigo mismo.");
        }

        EscuelitaJugador1Id = DomainGuard.NotEmpty(escuelitaJugador1Id, "La escuelita del jugador 1 es obligatoria.");
        EscuelitaJugador2Id = DomainGuard.NotEmpty(escuelitaJugador2Id, "La escuelita del jugador 2 es obligatoria.");
        PrecioJugador1 = DomainGuard.NonNegative(precioJugador1, "precio del jugador 1");
        PrecioJugador2 = DomainGuard.NonNegative(precioJugador2, "precio del jugador 2");
        CreatedAtUtc = createdAtUtc ?? DateTimeOffset.UtcNow;
        ConcurrencyToken = Guid.NewGuid();
    }

    public Guid EtapaCategoriaId { get; private set; }
    public Guid Jugador1Id { get; private set; }
    public Guid Jugador2Id { get; private set; }
    public Guid EscuelitaJugador1Id { get; private set; }
    public Guid EscuelitaJugador2Id { get; private set; }
    public decimal PrecioJugador1 { get; private set; }
    public decimal PrecioJugador2 { get; private set; }
    public Guid? ZonaId { get; private set; }
    public int? PosicionEnZona { get; private set; }
    public Guid? EtapaCategoriaLlaveId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public Guid ConcurrencyToken { get; private set; }

    public EtapaCategoria EtapaCategoria { get; private set; } = null!;
    public EtapaCategoria? EtapaCategoriaLlave { get; private set; }
    public Jugador Jugador1 { get; private set; } = null!;
    public Jugador Jugador2 { get; private set; } = null!;
    public Escuelita EscuelitaJugador1 { get; private set; } = null!;
    public Escuelita EscuelitaJugador2 { get; private set; } = null!;
    public Zona? Zona { get; private set; }

    public void AsignarZona(Guid? zonaId)
    {
        if (zonaId == Guid.Empty)
        {
            throw new DomainException("El identificador de la zona no puede ser vacío.");
        }

        ZonaId = zonaId;
        PosicionEnZona = null;
        TouchConcurrencyToken();
    }

    public void ActualizarPosicionEnZona(int? posicion)
    {
        if (posicion.HasValue && posicion.Value <= 0)
        {
            throw new DomainException("La posición en zona debe ser mayor a cero.");
        }

        PosicionEnZona = posicion;
        TouchConcurrencyToken();
    }

    public void PromoverALlave(Guid etapaCategoriaDestinoId)
    {
        EtapaCategoriaLlaveId = DomainGuard.NotEmpty(
            etapaCategoriaDestinoId,
            "La categoría destino para promoción debe ser válida.");
        TouchConcurrencyToken();
    }

    public void ReemplazarJugador(Guid jugadorSalienteId, Guid jugadorEntranteId, Guid escuelitaEntranteId)
    {
        DomainGuard.NotEmpty(jugadorSalienteId, "El jugador saliente es obligatorio.");
        DomainGuard.NotEmpty(jugadorEntranteId, "El jugador entrante es obligatorio.");
        DomainGuard.NotEmpty(escuelitaEntranteId, "La escuelita del jugador entrante es obligatoria.");

        if (jugadorSalienteId == Jugador1Id)
        {
            if (jugadorEntranteId == Jugador2Id)
            {
                throw new DomainException("Los jugadores de una pareja deben ser distintos.");
            }

            Jugador1Id = jugadorEntranteId;
            EscuelitaJugador1Id = escuelitaEntranteId;
        }
        else if (jugadorSalienteId == Jugador2Id)
        {
            if (jugadorEntranteId == Jugador1Id)
            {
                throw new DomainException("Los jugadores de una pareja deben ser distintos.");
            }

            Jugador2Id = jugadorEntranteId;
            EscuelitaJugador2Id = escuelitaEntranteId;
        }
        else
        {
            throw new DomainException("El jugador saliente no pertenece a esta pareja.");
        }

        TouchConcurrencyToken();
    }

    public void TouchConcurrencyToken() => ConcurrencyToken = Guid.NewGuid();
}
