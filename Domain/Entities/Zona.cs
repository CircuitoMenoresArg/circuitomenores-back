using Domain.Common;
using Domain.Exceptions;

namespace Domain.Entities;

/// <summary>
/// Zona clasificatoria del sábado dentro de una categoría de etapa.
/// </summary>
public class Zona : BaseEntity
{
    private readonly List<Pareja> _parejas = [];
    private readonly List<Partido> _partidos = [];

    private Zona()
    {
    }

    public Zona(Guid id, Guid etapaCategoriaId, string nombre)
    {
        Id = DomainGuard.NotEmpty(id, "El identificador de la zona no puede ser vacío.");
        EtapaCategoriaId = DomainGuard.NotEmpty(etapaCategoriaId, "La categoría de etapa es obligatoria.");
        Nombre = DomainGuard.RequiredText(nombre, 40, "nombre de la zona");
        Cerrada = false;
        DesempateManualAplicado = false;
        ConcurrencyToken = Guid.NewGuid();
    }

    public Guid EtapaCategoriaId { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public bool Cerrada { get; private set; }
    public bool DesempateManualAplicado { get; private set; }
    public string? MotivoDesempateManual { get; private set; }
    public Guid ConcurrencyToken { get; private set; }

    public EtapaCategoria EtapaCategoria { get; private set; } = null!;
    public IReadOnlyCollection<Pareja> Parejas => _parejas;
    public IReadOnlyCollection<Partido> Partidos => _partidos;

    public void Cerrar()
    {
        Cerrada = true;
        TouchConcurrencyToken();
    }

    public void Reabrir()
    {
        Cerrada = false;
        TouchConcurrencyToken();
    }

    public void AplicarDesempateManual(string motivo)
    {
        MotivoDesempateManual = DomainGuard.RequiredText(motivo, 300, "motivo de desempate manual");
        DesempateManualAplicado = true;
        TouchConcurrencyToken();
    }

    public void LimpiarDesempateManual()
    {
        DesempateManualAplicado = false;
        MotivoDesempateManual = null;
        TouchConcurrencyToken();
    }

    public void TouchConcurrencyToken() => ConcurrencyToken = Guid.NewGuid();
}
