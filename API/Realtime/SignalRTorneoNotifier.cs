using API.Hubs;
using Application.Interfaces.Realtime;
using Microsoft.AspNetCore.SignalR;

namespace API.Realtime;

/// <summary>
/// Emite eventos livianos hacia los clientes públicos suscriptos a una categoría en TorneoHub.
/// </summary>
public sealed class SignalRTorneoNotifier(IHubContext<TorneoHub> hubContext) : ITorneoNotifier
{
    public Task NotificarActualizacionCategoriaAsync(
        Guid etapaId,
        Guid etapaCategoriaId,
        string tipoEvento,
        CancellationToken ct = default)
    {
        return hubContext.Clients
            .Group(TorneoHub.GrupoCategoria(etapaCategoriaId))
            .SendAsync(
                "ActualizacionCategoria",
                new
                {
                    etapaId,
                    etapaCategoriaId,
                    tipoEvento,
                    timestampUtc = DateTimeOffset.UtcNow
                },
                ct);
    }
}
