using Domain.Common;
using Domain.Enums;
using Domain.Exceptions;

namespace Domain.Entities;

/// <summary>
/// Configuración operativa de una jornada (Sábado/Domingo) dentro de una sede.
/// </summary>
public class EtapaSedeJornada : BaseEntity
{
    private readonly List<Partido> _partidos = [];

    private EtapaSedeJornada()
    {
    }

    public EtapaSedeJornada(
        Guid id,
        Guid etapaSedeId,
        DateOnly fecha,
        TipoJornada tipoJornada,
        int cantidadCanchas,
        TimeOnly horaInicio,
        TimeOnly? horaInicioBreak = null,
        TimeOnly? horaFinBreak = null,
        int duracionTurnoMinutos = 40)
    {
        Id = DomainGuard.NotEmpty(id, "El identificador de la jornada no puede ser vacío.");
        EtapaSedeId = DomainGuard.NotEmpty(etapaSedeId, "La sede de etapa es obligatoria.");

        if (!Enum.IsDefined(tipoJornada))
        {
            throw new DomainException("El tipo de jornada no es válido.");
        }

        ValidarBreak(horaInicio, horaInicioBreak, horaFinBreak);

        Fecha = fecha;
        TipoJornada = tipoJornada;
        CantidadCanchas = DomainGuard.Positive(cantidadCanchas, "cantidad de canchas");
        HoraInicio = horaInicio;
        HoraInicioBreak = horaInicioBreak;
        HoraFinBreak = horaFinBreak;
        DuracionTurnoMinutos = DomainGuard.Positive(duracionTurnoMinutos, "duración del turno");
        Cerrada = false;
    }

    public Guid EtapaSedeId { get; private set; }
    public DateOnly Fecha { get; private set; }
    public TipoJornada TipoJornada { get; private set; }
    public int CantidadCanchas { get; private set; }
    public TimeOnly HoraInicio { get; private set; }
    public TimeOnly? HoraInicioBreak { get; private set; }
    public TimeOnly? HoraFinBreak { get; private set; }
    public int DuracionTurnoMinutos { get; private set; }
    public bool Cerrada { get; private set; }

    public EtapaSede EtapaSede { get; private set; } = null!;
    public IReadOnlyCollection<Partido> Partidos => _partidos;

    public void Actualizar(
        DateOnly fecha,
        TipoJornada tipoJornada,
        int cantidadCanchas,
        TimeOnly horaInicio,
        TimeOnly? horaInicioBreak = null,
        TimeOnly? horaFinBreak = null,
        int duracionTurnoMinutos = 40)
    {
        if (!Enum.IsDefined(tipoJornada))
        {
            throw new DomainException("El tipo de jornada no es válido.");
        }

        ValidarBreak(horaInicio, horaInicioBreak, horaFinBreak);

        Fecha = fecha;
        TipoJornada = tipoJornada;
        CantidadCanchas = DomainGuard.Positive(cantidadCanchas, "cantidad de canchas");
        HoraInicio = horaInicio;
        HoraInicioBreak = horaInicioBreak;
        HoraFinBreak = horaFinBreak;
        DuracionTurnoMinutos = DomainGuard.Positive(duracionTurnoMinutos, "duración del turno");
    }

    public void Cerrar() => Cerrada = true;

    public void Reabrir() => Cerrada = false;

    private static void ValidarBreak(TimeOnly horaInicio, TimeOnly? inicioBreak, TimeOnly? finBreak)
    {
        if (inicioBreak.HasValue != finBreak.HasValue)
        {
            throw new DomainException("El break debe indicar tanto hora de inicio como hora de fin.");
        }

        if (inicioBreak.HasValue && finBreak.HasValue)
        {
            if (finBreak.Value <= inicioBreak.Value)
            {
                throw new DomainException("La hora de fin del break debe ser posterior a la hora de inicio.");
            }

            if (inicioBreak.Value < horaInicio)
            {
                throw new DomainException("El break no puede comenzar antes del horario de inicio de la jornada.");
            }
        }
    }
}
