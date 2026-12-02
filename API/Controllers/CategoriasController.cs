using Application.DTOs.Categorias;
using Application.UseCases.Categorias;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/categorias")]
public sealed class CategoriasController(GetCategoriasUseCase getCategoriasUseCase) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CategoriaDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CategoriaDto>>> GetAll(CancellationToken ct)
    {
        var categorias = await getCategoriasUseCase.ExecuteAsync(ct);
        return Ok(categorias);
    }
}
