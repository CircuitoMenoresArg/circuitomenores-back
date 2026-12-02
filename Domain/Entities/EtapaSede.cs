using Domain.Common;

namespace Domain.Entities;

/// <summary>
/// Complejo o sede asignada a una etapa con su PIN hasheado de planillero.
/// </summary>
public class EtapaSede : BaseEntity
{
    private readonly List<EtapaSedeJornada> _jornadas = [];

    private EtapaSede()
    {
    }

    public EtapaSede(Guid id, Guid etapaId, string nombreComplejo, string direccion, string pinPlanilleroHash)
    {
        Id = DomainGuard.NotEmpty(id, "El identificador de la sede no puede ser vacío.");
        EtapaId = DomainGuard.NotEmpty(etapaId, "La etapa es obligatoria.");
        NombreComplejo = DomainGuard.RequiredText(nombreComplejo, 120, "nombre del complejo");
        Direccion = DomainGuard.RequiredText(direccion, 200, "dirección");
        PinPlanilleroHash = DomainGuard.RequiredText(pinPlanilleroHash, 512, "hash de PIN del planillero");
    }

    public Guid EtapaId { get; private set; }
    public string NombreComplejo { get; private set; } = string.Empty;
    public string Direccion { get; private set; } = string.Empty;
    public string PinPlanilleroHash { get; private set; } = string.Empty;

    public Etapa Etapa { get; private set; } = null!;
    public IReadOnlyCollection<EtapaSedeJornada> Jornadas => _jornadas;

    public void Actualizar(string nombreComplejo, string direccion)
    {
        NombreComplejo = DomainGuard.RequiredText(nombreComplejo, 120, "nombre del complejo");
        Direccion = DomainGuard.RequiredText(direccion, 200, "dirección");
    }

    public void ActualizarPinHash(string nuevoPinHash)
    {
        PinPlanilleroHash = DomainGuard.RequiredText(nuevoPinHash, 512, "hash de PIN del planillero");
    }
}
