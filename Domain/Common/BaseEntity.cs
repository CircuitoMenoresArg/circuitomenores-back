namespace Domain.Common;

/// <summary>
/// Clase base común para entidades de dominio con identidad Guid.
/// </summary>
public abstract class BaseEntity
{
    public Guid Id { get; protected set; }
}
