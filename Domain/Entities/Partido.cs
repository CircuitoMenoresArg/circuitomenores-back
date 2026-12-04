using Domain.Common;
using Domain.Enums;
using Domain.Exceptions;

namespace Domain.Entities;

/// <summary>
/// Partido de zona o llave eliminatoria dentro de una categoría de etapa.
/// </summary>
public class Partido : BaseEntity
{
    private readonly List<SetPartido> _sets = [];

    private Partido()
    {
    }

    public Partido(
        Guid id,
        Guid etapaCategoriaId,
        Guid? zonaId = null,
        InstanciaLlave? instanciaLlave = null,
        int? ordenEnLlave = null,
        string? etiquetaOrigen1 = null,
        string? etiquetaOrigen2 = null,
        Guid? partidoSiguienteId = null,
        int? slotSiguiente = null,
        Guid? pareja1Id = null,
        Guid? pareja2Id = null)
    {
        Id = DomainGuard.NotEmpty(id, "El identificador del partido no puede ser vacío.");
        EtapaCategoriaId = DomainGuard.NotEmpty(etapaCategoriaId, "La categoría de etapa es obligatoria.");

        if (zonaId == Guid.Empty)
        {
            throw new DomainException("El identificador de zona no puede ser vacío.");
        }

        if (instanciaLlave.HasValue && !Enum.IsDefined(instanciaLlave.Value))
        {
            throw new DomainException("La instancia de llave no es válida.");
        }

        if (ordenEnLlave.HasValue && ordenEnLlave.Value <= 0)
        {
            throw new DomainException("El orden en llave debe ser mayor a cero.");
        }

        if (partidoSiguienteId == Guid.Empty || partidoSiguienteId == id)
        {
            throw new DomainException("El partido siguiente no es válido.");
        }

        if (slotSiguiente.HasValue && slotSiguiente.Value is not (1 or 2))
        {
            throw new DomainException("El slot siguiente debe ser 1 o 2.");
        }

        if (pareja1Id == Guid.Empty || pareja2Id == Guid.Empty)
        {
            throw new DomainException("Los identificadores de pareja no pueden ser vacíos.");
        }

        if (pareja1Id.HasValue && pareja2Id.HasValue && pareja1Id.Value == pareja2Id.Value)
        {
            throw new DomainException("Una pareja no puede jugar contra sí misma.");
        }

        ZonaId = zonaId;
        InstanciaLlave = instanciaLlave;
        OrdenEnLlave = ordenEnLlave;
        EtiquetaOrigen1 = DomainGuard.OptionalText(etiquetaOrigen1, 60, "etiqueta origen 1");
        EtiquetaOrigen2 = DomainGuard.OptionalText(etiquetaOrigen2, 60, "etiqueta origen 2");
        PartidoSiguienteId = partidoSiguienteId;
        SlotSiguiente = slotSiguiente;
        Pareja1Id = pareja1Id;
        Pareja2Id = pareja2Id;
        Estado = EstadoPartido.Programado;
        ConcurrencyToken = Guid.NewGuid();
    }

    public Guid EtapaCategoriaId { get; private set; }
    public Guid? ZonaId { get; private set; }
    public InstanciaLlave? InstanciaLlave { get; private set; }
    public int? OrdenEnLlave { get; private set; }
    public string? EtiquetaOrigen1 { get; private set; }
    public string? EtiquetaOrigen2 { get; private set; }
    public Guid? PartidoSiguienteId { get; private set; }
    public int? SlotSiguiente { get; private set; }
    public Guid? Pareja1Id { get; private set; }
    public Guid? Pareja2Id { get; private set; }
    public Guid? EtapaSedeJornadaId { get; private set; }
    public int? NumeroCancha { get; private set; }
    public DateTimeOffset? FechaHoraProgramada { get; private set; }
    public EstadoPartido Estado { get; private set; }
    public Guid? ParejaGanadoraId { get; private set; }
    public string? Observacion { get; private set; }
    public Guid ConcurrencyToken { get; private set; }

    public EtapaCategoria EtapaCategoria { get; private set; } = null!;
    public Zona? Zona { get; private set; }
    public Partido? PartidoSiguiente { get; private set; }
    public Pareja? Pareja1 { get; private set; }
    public Pareja? Pareja2 { get; private set; }
    public Pareja? ParejaGanadora { get; private set; }
    public EtapaSedeJornada? EtapaSedeJornada { get; private set; }
    public IReadOnlyCollection<SetPartido> Sets => _sets;

    public void AsignarHorario(Guid jornadaId, int numeroCancha, DateTimeOffset fechaHoraProgramada)
    {
        EtapaSedeJornadaId = DomainGuard.NotEmpty(jornadaId, "La jornada es obligatoria.");
        NumeroCancha = DomainGuard.Positive(numeroCancha, "número de cancha");
        FechaHoraProgramada = fechaHoraProgramada.ToUniversalTime();
        TouchConcurrencyToken();
    }

    public void LimpiarHorario()
    {
        EtapaSedeJornadaId = null;
        NumeroCancha = null;
        FechaHoraProgramada = null;
        TouchConcurrencyToken();
    }

    public void AsignarParejas(Guid? pareja1Id, Guid? pareja2Id)
    {
        if (pareja1Id == Guid.Empty || pareja2Id == Guid.Empty)
        {
            throw new DomainException("Los identificadores de pareja no pueden ser vacíos.");
        }

        if (pareja1Id.HasValue && pareja2Id.HasValue && pareja1Id.Value == pareja2Id.Value)
        {
            throw new DomainException("Una pareja no puede jugar contra sí misma.");
        }

        Pareja1Id = pareja1Id;
        Pareja2Id = pareja2Id;
        TouchConcurrencyToken();
    }

    public void ActualizarEtiquetasOrigen(string? etiquetaOrigen1, string? etiquetaOrigen2)
    {
        EtiquetaOrigen1 = DomainGuard.OptionalText(etiquetaOrigen1, 60, "etiqueta origen 1");
        EtiquetaOrigen2 = DomainGuard.OptionalText(etiquetaOrigen2, 60, "etiqueta origen 2");
        TouchConcurrencyToken();
    }

    public void DesvincularSiguiente()
    {
        PartidoSiguienteId = null;
        SlotSiguiente = null;
        TouchConcurrencyToken();
    }

    public void RegistrarEstadoResultado(EstadoPartido estado, Guid? parejaGanadoraId, string? observacion = null)
    {
        if (!Enum.IsDefined(estado))
        {
            throw new DomainException("El estado del partido no es válido.");
        }

        if (estado != EstadoPartido.Programado && (!parejaGanadoraId.HasValue || parejaGanadoraId == Guid.Empty))
        {
            throw new DomainException("Un partido finalizado, con walkover o retiro debe indicar pareja ganadora.");
        }

        if (parejaGanadoraId.HasValue && parejaGanadoraId != Pareja1Id && parejaGanadoraId != Pareja2Id)
        {
            throw new DomainException("La pareja ganadora debe ser una de las parejas participantes.");
        }

        Estado = estado;
        ParejaGanadoraId = parejaGanadoraId;
        Observacion = DomainGuard.OptionalText(observacion, 500, "observación");
        TouchConcurrencyToken();
    }

    public void TouchConcurrencyToken() => ConcurrencyToken = Guid.NewGuid();
}
