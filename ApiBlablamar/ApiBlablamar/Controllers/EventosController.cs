using ApiBlablamar.DTOs;
using ApiBlablamar.Helpers;
using ApiBlablamar.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace ApiBlablamar.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EventosController : ControllerBase
    {
        private RepositoryEventos repo;
        private HelperUsuarioToken helper;

        public EventosController(RepositoryEventos repo, HelperUsuarioToken helper)
        {
            this.repo = repo;
            this.helper = helper;
        }

        // GET /api/eventos
        [HttpGet]
        public async Task<ActionResult<List<EventoDto>>> GetEventos()
        {
            return await this.repo.GetEventosAsync();
        }

        // GET /api/eventos/5
        [HttpGet("{id}")]
        public async Task<ActionResult<EventoDto>> FindEvento(int id)
        {
            EventoDto? evento = await this.repo.FindEventoAsync(id);
            if (evento == null)
            {
                return NotFound();      // 404: no existe ese evento
            }
            return evento;              // 200 con el evento en JSON
        }

        // POST /api/eventos
        [HttpPost]
        public async Task<ActionResult<EventoDto>> CrearEvento(EventoCreateDto dto)
        {
            UsuarioActualDto? usuario = await this.helper.GetUsuarioActualAsync();
            if (usuario == null) return Unauthorized();                 // 401

            DateTime fechaUtc = dto.FechaHora.ToUniversalTime();
            if (fechaUtc <= DateTime.UtcNow)
            {
                return BadRequest("La fecha del evento debe ser futura"); // 400
            }

            int idEvento = await this.repo.InsertEventoAsync(usuario.IdCursosUsuarios, dto, fechaUtc);
            EventoDto? creado = await this.repo.FindEventoAsync(idEvento);

            return CreatedAtAction(nameof(FindEvento), new { id = idEvento }, creado);
        }
    }
}