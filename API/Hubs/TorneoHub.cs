using Application.Interfaces.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace API.Hubs;

/// <summary>
/// Hub público de SignalR agrupado por categoría de etapa para actualizaciones deportivas en tiempo real.
/// </summary>
[AllowAnonymous]
public sealed class TorneoHub(IPublicRepository publicRepo) : Hub
{
    public static string GrupoCategoria(Guid etapaCategoriaId) => $"categoria:{etapaCategoriaId:N}";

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
    }

    public async Task DesuscribirCategoria(Guid etapaCategoriaId)
    {
        if (etapaCategoriaId == Guid.Empty)
        {
            return;
        }

        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GrupoCategoria(etapaCategoriaId));
    }
}
