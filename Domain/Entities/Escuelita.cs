using Domain.Common;

namespace Domain.Entities;

/// <summary>
/// Escuelita o academia participante del circuito a cargo de un profesor.
/// </summary>
public class Escuelita : BaseEntity
{
    private readonly List<Jugador> _jugadores = [];
    private readonly List<PagoEscuelita> _pagos = [];

    private Escuelita()
    {
    }

    public Escuelita(Guid id, string nombre, string localidad, Guid profesorId)
    {
        Id = DomainGuard.NotEmpty(id, "El identificador de la escuelita no puede ser vacío.");
        Nombre = DomainGuard.RequiredText(nombre, 120, "nombre de la escuelita");
        Localidad = DomainGuard.RequiredText(localidad, 100, "localidad");
        ProfesorId = DomainGuard.NotEmpty(profesorId, "El profesor responsable es obligatorio.");
    }

    public string Nombre { get; private set; } = string.Empty;
    public string Localidad { get; private set; } = string.Empty;
    public Guid ProfesorId { get; private set; }

    public Usuario Profesor { get; private set; } = null!;
    public IReadOnlyCollection<Jugador> Jugadores => _jugadores;
    public IReadOnlyCollection<PagoEscuelita> Pagos => _pagos;

    public void Actualizar(string nombre, string localidad, Guid profesorId)
    {
        Nombre = DomainGuard.RequiredText(nombre, 120, "nombre de la escuelita");
        Localidad = DomainGuard.RequiredText(localidad, 100, "localidad");
        ProfesorId = DomainGuard.NotEmpty(profesorId, "El profesor responsable es obligatorio.");
    }
}
