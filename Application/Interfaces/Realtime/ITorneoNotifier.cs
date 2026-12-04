namespace Application.Interfaces.Realtime;

/// <summary>
/// Emisor de notificaciones en tiempo real agrupadas por categoría de etapa.
/// </summary>
public interface ITorneoNotifier
{
    Task NotificarActualizacionCategoriaAsync(
        Guid etapaId,
        Guid etapaCategoriaId,
        string tipoEvento,
        CancellationToken ct = default);
}
