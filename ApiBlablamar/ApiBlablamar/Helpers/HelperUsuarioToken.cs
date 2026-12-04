using ApiBlablamar.DTOs;
using ApiBlablamar.Services;

namespace ApiBlablamar.Helpers;

public class HelperUsuarioToken
{
    private readonly IHttpContextAccessor _accessor;
    private readonly ServiceTajamar _service;

    public HelperUsuarioToken(IHttpContextAccessor accessor, ServiceTajamar service)
    {
        _accessor = accessor;
        _service = service;
    }

    // Devuelve null si no hay token, es inválido o la API del profe no responde
    public async Task<UsuarioActualDto?> GetUsuarioActualAsync()
    {
        string? authorization = _accessor.HttpContext?.Request.Headers.Authorization.ToString();
        if (string.IsNullOrEmpty(authorization)) return null;

        PerfilTajamarDto? perfil = await _service.GetPerfilAsync(authorization);
        UsuarioTajamarDto? u = perfil?.Usuario;
        if (u == null || u.IdCursoUsuario == 0) return null;

        return new UsuarioActualDto
        {
            IdCursosUsuarios = u.IdCursoUsuario,
            IdUsuario = u.IdUsuario,
            Nombre = u.Nombre,
            Apellidos = u.Apellidos,
            Email = u.Email,
            Imagen = u.Imagen
        };
    }
}