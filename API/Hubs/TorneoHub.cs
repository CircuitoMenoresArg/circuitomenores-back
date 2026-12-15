using Application.Interfaces.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace API.Hubs;

/// <summary>
/// Hub público de SignalR agrupado por categoría de etapa para actualizaciones deportivas en tiempo real.
/// </summary>
[AllowAnonymous]
public sealed class TorneoHub(
    IPublicRepository publicRepo,
    ILogger<TorneoHub>? logger = null) : Hub
{
    public static string GrupoCategoria(Guid etapaCategoriaId) => $"categoria:{etapaCategoriaId:N}";

    public override Task OnConnectedAsync()
    {
        logger?.LogInformation("Conexión SignalR iniciada {ConnectionId}", Context.ConnectionId);
        return base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        if (exception is not null)
        {
            logger?.LogWarning(exception, "Conexión SignalR cerrada con error {ConnectionId}", Context.ConnectionId);
        }
        else
        {
            logger?.LogInformation("Conexión SignalR finalizada {ConnectionId}", Context.ConnectionId);
        }

        return base.OnDisconnectedAsync(exception);
    }

    public async Task SuscribirCategoria(Guid etapaCategoriaId)
    {
        if (etapaCategoriaId == Guid.Empty)
        {
            throw new HubException("Categoría inválida.");
        }

        var publicada = await publicRepo.EsCategoriaDeEtapaPublicadaAsync(etapaCategoriaId);
        if (!publicada)
        {
            throw new HubException("La categoría solicitada no está disponible públicamente.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, GrupoCategoria(etapaCategoriaId));
        logger?.LogInformation(
            "Conexión SignalR {ConnectionId} suscripta a categoría {EtapaCategoriaId}",
            Context.ConnectionId,
            etapaCategoriaId);
    }

    public async Task DesuscribirCategoria(Guid etapaCategoriaId)
    {
        if (etapaCategoriaId == Guid.Empty)
        {
            return;
        }

        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GrupoCategoria(etapaCategoriaId));
        logger?.LogInformation(
            "Conexión SignalR {ConnectionId} desuscripta de categoría {EtapaCategoriaId}",
            Context.ConnectionId,
            etapaCategoriaId);
    }
}
