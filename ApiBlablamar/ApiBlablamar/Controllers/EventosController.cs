using ApiBlablamar.DTOs;
using ApiBlablamar.Helpers;
using ApiBlablamar.Models;
using ApiBlablamar.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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

        // GET /api/eventos/mios
        // (la ruta fija "mios" tiene prioridad sobre "{id}")
        [HttpGet("mios")]
        public async Task<ActionResult<MisEventosDto>> GetMisEventos()
        {
            UsuarioActualDto? usuario = await this.helper.GetUsuarioActualAsync();
            if (usuario == null) return Unauthorized();                       // 401

            return new MisEventosDto
            {
                Creados = await this.repo.GetEventosCreadosAsync(usuario.IdCursosUsuarios),
                Asisto = await this.repo.GetEventosAsistoAsync(usuario.IdCursosUsuarios)
            };                                                                // 200
        }

        // GET /api/eventos/5
        [HttpGet("{id:int}")]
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

        // PUT /api/eventos/5
        [HttpPut("{id}")]
        public async Task<ActionResult<EventoDto>> EditarEvento(int id, EventoCreateDto dto)
        {
            // 1. ¿Quién es?
            UsuarioActualDto? usuario = await this.helper.GetUsuarioActualAsync();
            if (usuario == null) return Unauthorized();                                   // 401

            // 2. ¿Existe?
            Evento? evento = await this.repo.GetEventoEntidadAsync(id);
            if (evento == null) return NotFound();                                        // 404

            // 3. ¿Es suyo?
            if (evento.IdCreador != usuario.IdCursosUsuarios)
            {
                return StatusCode(403, "Solo el creador puede editar el evento");         // 403
            }

            // 4. ¿Se puede editar todavía?
            if (evento.Estado == "CANCELADO")
            {
                return BadRequest("No se puede editar un evento cancelado");             // 400
            }
            if (evento.FechaHora < DateTime.UtcNow)
            {
                return BadRequest("No se puede editar un evento que ya ha pasado");      // 400
            }

            // 5. Validar los datos nuevos
            DateTime fechaUtc = dto.FechaHora.ToUniversalTime();
            if (fechaUtc <= DateTime.UtcNow)
            {
                return BadRequest("La fecha del evento debe ser futura");                // 400
            }
            if (dto.Aforo != null)
            {
                int apuntados = await this.repo.CountAsistentesAsync(id);
                if (dto.Aforo < apuntados)
                {
                    return BadRequest($"El aforo no puede ser menor que los {apuntados} apuntados");  // 400
                }
            }

            // 6. Guardar y devolver el evento actualizado
            await this.repo.UpdateEventoAsync(evento, dto, fechaUtc);
            EventoDto? actualizado = await this.repo.FindEventoAsync(id);
            if (actualizado == null) return NotFound();
            return actualizado;                                 // 200
        }

        // PUT /api/eventos/5/cancelar
        [HttpPut("{id}/cancelar")]
        public async Task<ActionResult<EventoDto>> CancelarEvento(int id)
        {
            UsuarioActualDto? usuario = await this.helper.GetUsuarioActualAsync();
            if (usuario == null) return Unauthorized();                                   // 401

            Evento? evento = await this.repo.GetEventoEntidadAsync(id);
            if (evento == null) return NotFound();                                        // 404

            if (evento.IdCreador != usuario.IdCursosUsuarios)
            {
                return StatusCode(403, "Solo el creador puede cancelar el evento");       // 403
            }
            if (evento.Estado == "CANCELADO")
            {
                return BadRequest("El evento ya está cancelado");                        // 400
            }
            if (evento.FechaHora < DateTime.UtcNow)
            {
                return BadRequest("No se puede cancelar un evento que ya ha pasado");    // 400
            }

            await this.repo.CancelarEventoAsync(evento);

            EventoDto? cancelado = await this.repo.FindEventoAsync(id);
            if (cancelado == null) return NotFound();
            return cancelado;                                                             // 200
        }

        // POST /api/eventos/5/asistir
        [HttpPost("{id}/asistir")]
        public async Task<ActionResult<EventoDto>> Asistir(int id)
        {
            UsuarioActualDto? usuario = await this.helper.GetUsuarioActualAsync();
            if (usuario == null) return Unauthorized();                                    // 401

            Evento? evento = await this.repo.GetEventoEntidadAsync(id);
            if (evento == null) return NotFound();                                         // 404

            if (evento.Estado == "CANCELADO")
            {
                return BadRequest("No puedes apuntarte a un evento cancelado");           // 400
            }
            if (evento.FechaHora < DateTime.UtcNow)
            {
                return BadRequest("No puedes apuntarte a un evento que ya ha pasado");    // 400
            }
            if (await this.repo.EstaApuntadoAsync(id, usuario.IdCursosUsuarios))
            {
                return Conflict("Ya estás apuntado a este evento");                       // 409
            }

            try
            {
                bool apuntado = await this.repo.ApuntarseAsync(id, usuario.IdCursosUsuarios, evento.Aforo);
                if (!apuntado)
                {
                    return Conflict("El evento ha completado su aforo");                  // 409
                }
            }
            catch (DbUpdateException)
            {
                // Dos peticiones simultáneas del mismo alumno: el UNIQUE de la BBDD frena la segunda
                return Conflict("Ya estás apuntado a este evento");                       // 409
            }

            EventoDto? actualizado = await this.repo.FindEventoAsync(id);
            if (actualizado == null) return NotFound();
            return actualizado;                                                            // 200
        }

        // DELETE /api/eventos/5/asistir
        [HttpDelete("{id}/asistir")]
        public async Task<ActionResult<EventoDto>> Desapuntarse(int id)
        {
            UsuarioActualDto? usuario = await this.helper.GetUsuarioActualAsync();
            if (usuario == null) return Unauthorized();                                    // 401

            Evento? evento = await this.repo.GetEventoEntidadAsync(id);
            if (evento == null) return NotFound();                                         // 404

            if (evento.Estado == "CANCELADO")
            {
                return BadRequest("El evento está cancelado");                            // 400
            }
            if (evento.FechaHora < DateTime.UtcNow)
            {
                return BadRequest("No puedes desapuntarte de un evento que ya ha pasado"); // 400
            }

            // Si ofrece un viaje activo en el evento, debe cancelarlo antes (controla el aforo)
            if (await this.repo.TieneViajeActivoAsync(id, usuario.IdCursosUsuarios))
            {
                return BadRequest("Cancela antes tu viaje para poder desapuntarte del evento");   // 400
            }

            // Si tiene plaza pedida o confirmada en un viaje del evento, debe cancelarla antes
            if (await this.repo.TieneSolicitudActivaAsync(id, usuario.IdCursosUsuarios))
            {
                return BadRequest("Cancela antes tu solicitud de viaje para poder desapuntarte del evento");   // 400
            }

            bool borrado = await this.repo.DesapuntarseAsync(id, usuario.IdCursosUsuarios);
            if (!borrado)
            {
                return NotFound("No estás apuntado a este evento");                       // 404
            }

            EventoDto? actualizado = await this.repo.FindEventoAsync(id);
            if (actualizado == null) return NotFound();
            return actualizado;                                                            // 200
        }
    }
}