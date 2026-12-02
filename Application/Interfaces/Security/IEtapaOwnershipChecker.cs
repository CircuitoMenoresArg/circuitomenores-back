namespace Application.Interfaces.Security;

/// <summary>
/// Verifica en base de datos la existencia y ownership dinámico de una etapa.
/// </summary>
public interface IEtapaOwnershipChecker
{
    Task<bool> EsOrganizadorDeEtapaAsync(Guid etapaId, Guid usuarioId, CancellationToken ct = default);
    Task<bool> ExisteEtapaAsync(Guid etapaId, CancellationToken ct = default);
}
