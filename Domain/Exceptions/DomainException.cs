namespace Domain.Exceptions;

/// <summary>
/// Excepción base para violaciones de invariantes de negocio en el dominio.
/// </summary>
public class DomainException(string message) : Exception(message);
