using ApiBlablamar.DTOs;
using ApiBlablamar.Helpers;
using Microsoft.AspNetCore.Mvc;

namespace ApiBlablamar.Controllers;

[Route("api/[controller]")]
[ApiController]
public class PerfilController : ControllerBase
{
    private readonly HelperUsuarioToken _helper;

    public PerfilController(HelperUsuarioToken helper)
    {
        _helper = helper;
    }

    [HttpGet("yo")]
    public async Task<ActionResult<UsuarioActualDto>> Yo()
    {
        UsuarioActualDto? usuario = await _helper.GetUsuarioActualAsync();
        if (usuario == null) return Unauthorized();
        return usuario;
    }
}