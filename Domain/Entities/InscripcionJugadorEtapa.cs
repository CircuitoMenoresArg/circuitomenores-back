using Domain.Common;

namespace Domain.Entities;

/// <summary>
/// Registro técnico que garantiza en base de datos la unicidad de un jugador por etapa,
/// independientemente de si participa como Jugador 1 o Jugador 2.
/// </summary>
public class InscripcionJugadorEtapa : BaseEntity
{
    private InscripcionJugadorEtapa()
    {
    }

    public InscripcionJugadorEtapa(Guid id, Guid etapaId, Guid jugadorId, Guid parejaId)
    {
        Id = DomainGuard.NotEmpty(id, "El identificador de la inscripción no puede ser vacío.");
        EtapaId = DomainGuard.NotEmpty(etapaId, "La etapa es obligatoria.");
        JugadorId = DomainGuard.NotEmpty(jugadorId, "El jugador es obligatorio.");
        ParejaId = DomainGuard.NotEmpty(parejaId, "La pareja es obligatoria.");
    }

    public Guid EtapaId { get; private set; }
    public Guid JugadorId { get; private set; }
    public Guid ParejaId { get; private set; }

    public Etapa Etapa { get; private set; } = null!;
    public Jugador Jugador { get; private set; } = null!;
    public Pareja Pareja { get; private set; } = null!;
}
