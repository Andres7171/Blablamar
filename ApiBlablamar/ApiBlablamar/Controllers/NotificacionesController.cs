using ApiBlablamar.DTOs;
using ApiBlablamar.Helpers;
using ApiBlablamar.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace ApiBlablamar.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class NotificacionesController : ControllerBase
    {
        private RepositoryNotificaciones repo;
        private HelperUsuarioToken helper;

        public NotificacionesController(RepositoryNotificaciones repo, HelperUsuarioToken helper)
        {
            this.repo = repo;
            this.helper = helper;
        }

        // GET /api/notificaciones
        // GET /api/notificaciones?soloNoLeidas=true
        [HttpGet]
        public async Task<ActionResult<List<NotificacionDto>>> GetNotificaciones(
            [FromQuery] bool soloNoLeidas = false)
        {
            UsuarioActualDto? usuario = await this.helper.GetUsuarioActualAsync();
            if (usuario == null) return Unauthorized();                       // 401

            return await this.repo.GetNotificacionesAsync(usuario.IdCursosUsuarios, soloNoLeidas);   // 200
        }
    }
}
