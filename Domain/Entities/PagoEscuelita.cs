using Domain.Common;
using Domain.Enums;
using Domain.Exceptions;

namespace Domain.Entities;

/// <summary>
/// Pago registrado por un organizador para liquidar total o parcialmente la deuda de una escuelita en una etapa.
/// </summary>
public class PagoEscuelita : BaseEntity
{
    private PagoEscuelita()
    {
    }

    public PagoEscuelita(
        Guid id,
        Guid etapaId,
        Guid escuelitaId,
        decimal monto,
        MetodoPago metodoPago,
        DateTimeOffset fechaPago,
        Guid registradoPorUsuarioId,
        string? observacion = null,
        DateTimeOffset? createdAtUtc = null)
    {
        Id = DomainGuard.NotEmpty(id, "El identificador del pago no puede ser vacío.");
        EtapaId = DomainGuard.NotEmpty(etapaId, "La etapa es obligatoria.");
        EscuelitaId = DomainGuard.NotEmpty(escuelitaId, "La escuelita es obligatoria.");

        if (monto <= 0)
        {
            throw new DomainException("El monto del pago debe ser mayor a cero.");
        }

        if (!Enum.IsDefined(metodoPago))
        {
            throw new DomainException("El método de pago no es válido.");
        }

        Monto = monto;
        MetodoPago = metodoPago;
        FechaPago = fechaPago.ToUniversalTime();
        RegistradoPorUsuarioId = DomainGuard.NotEmpty(registradoPorUsuarioId, "El usuario que registra el pago es obligatorio.");
        Observacion = DomainGuard.OptionalText(observacion, 500, "observación");
        CreatedAtUtc = (createdAtUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
    }

    public Guid EtapaId { get; private set; }
    public Guid EscuelitaId { get; private set; }
    public decimal Monto { get; private set; }
    public MetodoPago MetodoPago { get; private set; }
    public DateTimeOffset FechaPago { get; private set; }
    public string? Observacion { get; private set; }
    public Guid RegistradoPorUsuarioId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public Etapa Etapa { get; private set; } = null!;
    public Escuelita Escuelita { get; private set; } = null!;
    public Usuario RegistradoPorUsuario { get; private set; } = null!;
}
