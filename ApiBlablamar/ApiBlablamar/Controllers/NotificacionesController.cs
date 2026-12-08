using ApiBlablamar.DTOs;
using ApiBlablamar.Helpers;
using ApiBlablamar.Models;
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

        // GET /api/notificaciones/no-leidas  ->  { "noLeidas": 2 }
        [HttpGet("no-leidas")]
        public async Task<ActionResult> GetNoLeidas()
        {
            UsuarioActualDto? usuario = await this.helper.GetUsuarioActualAsync();
            if (usuario == null) return Unauthorized();                                    // 401

            int noLeidas = await this.repo.CountNoLeidasAsync(usuario.IdCursosUsuarios);
            return Ok(new { noLeidas });                                                   // 200
        }

        // PUT /api/notificaciones/5/leida
        // Idempotente: si ya estaba leída también devuelve 204
        [HttpPut("{id:int}/leida")]
        public async Task<ActionResult> MarcarLeida(int id)
        {
            UsuarioActualDto? usuario = await this.helper.GetUsuarioActualAsync();
            if (usuario == null) return Unauthorized();                                    // 401

            Notificacion? notificacion = await this.repo.GetNotificacionEntidadAsync(id);
            if (notificacion == null) return NotFound();                                   // 404

            if (notificacion.IdDestinatario != usuario.IdCursosUsuarios)
            {
                return StatusCode(403, "Esta notificación no es tuya");                    // 403
            }

            await this.repo.MarcarLeidaAsync(notificacion);
            return NoContent();                                                            // 204
        }

        // PUT /api/notificaciones/leidas  ->  { "marcadas": 3 }
        [HttpPut("leidas")]
        public async Task<ActionResult> MarcarTodasLeidas()
        {
            UsuarioActualDto? usuario = await this.helper.GetUsuarioActualAsync();
            if (usuario == null) return Unauthorized();                                    // 401

            int marcadas = await this.repo.MarcarTodasLeidasAsync(usuario.IdCursosUsuarios);
            return Ok(new { marcadas });                                                   // 200
        }
    }
}
