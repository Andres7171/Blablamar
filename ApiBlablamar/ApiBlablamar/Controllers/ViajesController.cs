using ApiBlablamar.DTOs;
using ApiBlablamar.Helpers;
using ApiBlablamar.Models;
using ApiBlablamar.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace ApiBlablamar.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ViajesController : ControllerBase
    {
        private RepositoryViajes repo;
        private RepositoryEventos repoEventos;      // reutilizado: evento y asistencia
        private HelperUsuarioToken helper;

        public ViajesController(RepositoryViajes repo, RepositoryEventos repoEventos, HelperUsuarioToken helper)
        {
            this.repo = repo;
            this.repoEventos = repoEventos;
            this.helper = helper;
        }

        // GET /api/eventos/5/viajes
        // GET /api/eventos/5/viajes?caracteristicas=1&caracteristicas=3
        // La "/" inicial hace que la ruta NO lleve delante "api/viajes"
        [HttpGet("/api/eventos/{idEvento:int}/viajes")]
        public async Task<ActionResult<List<ViajeDto>>> GetViajesEvento(
            int idEvento, [FromQuery] List<int> caracteristicas)
        {
            if (!await this.repo.ExisteEventoAsync(idEvento))
            {
                return NotFound();                                                    // 404
            }
            return await this.repo.GetViajesEventoAsync(idEvento, caracteristicas);   // 200
        }

        // GET /api/viajes/mios
        [HttpGet("mios")]
        public async Task<ActionResult<MisViajesDto>> GetMisViajes()
        {
            UsuarioActualDto? usuario = await this.helper.GetUsuarioActualAsync();
            if (usuario == null) return Unauthorized();                       // 401

            return new MisViajesDto
            {
                ComoConductor = await this.repo.GetViajesConductorAsync(usuario.IdCursosUsuarios),
                ComoPasajero = await this.repo.GetViajesPasajeroAsync(usuario.IdCursosUsuarios)
            };                                                                // 200
        }

        // GET /api/viajes/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<ViajeDetalleDto>> FindViaje(int id)
        {
            ViajeDetalleDto? detalle = await this.repo.FindViajeAsync(id);
            if (detalle == null) return NotFound();             // 404
            return detalle;                                     // 200
        }

        // POST /api/eventos/5/viajes
        [HttpPost("/api/eventos/{idEvento:int}/viajes")]
        public async Task<ActionResult<ViajeDetalleDto>> CrearViaje(int idEvento, ViajeCreateDto dto)
        {
            // 1. ¿Quién es?
            UsuarioActualDto? usuario = await this.helper.GetUsuarioActualAsync();
            if (usuario == null) return Unauthorized();                                         // 401

            // 2. El evento
            Evento? evento = await this.repoEventos.GetEventoEntidadAsync(idEvento);
            if (evento == null) return NotFound();                                              // 404
            if (evento.Estado == "CANCELADO")
            {
                return BadRequest("No se pueden ofrecer viajes en un evento cancelado");       // 400
            }
            if (evento.FechaHora < DateTime.UtcNow)
            {
                return BadRequest("No se pueden ofrecer viajes en un evento que ya ha pasado");// 400
            }

            // 3. El conductor debe estar apuntado (controla el aforo)
            if (!await this.repoEventos.EstaApuntadoAsync(idEvento, usuario.IdCursosUsuarios))
            {
                return BadRequest("Apúntate al evento antes de ofrecer un viaje");             // 400
            }

            // 4. Fechas en UTC y coherentes
            DateTime salidaUtc = dto.FechaHoraSalida.ToUniversalTime();
            DateTime? llegadaUtc = dto.FechaHoraLlegadaEstimada?.ToUniversalTime();
            if (salidaUtc <= DateTime.UtcNow)
            {
                return BadRequest("La salida debe ser futura");                                // 400
            }
            if (llegadaUtc != null && llegadaUtc <= salidaUtc)
            {
                return BadRequest("La llegada estimada debe ser posterior a la salida");       // 400
            }

            // 5. Características: sin repetir y todas existentes
            List<int> caracteristicas = dto.Caracteristicas.Distinct().ToList();
            if (!await this.repo.ExistenCaracteristicasAsync(caracteristicas))
            {
                return BadRequest("Alguna característica no existe");                         // 400
            }

            // 6. Crear y devolver el detalle
            int idViaje = await this.repo.InsertViajeAsync(idEvento, usuario.IdCursosUsuarios, dto,
                                                           salidaUtc, llegadaUtc, caracteristicas);
            ViajeDetalleDto? creado = await this.repo.FindViajeAsync(idViaje);
            return CreatedAtAction(nameof(FindViaje), new { id = idViaje }, creado);           // 201
        }

        // PUT /api/viajes/5
        // Solo descripción, características y plazas (al alza). Sin notificar.
        [HttpPut("{id:int}")]
        public async Task<ActionResult<ViajeDetalleDto>> EditarViaje(int id, ViajeUpdateDto dto)
        {
            UsuarioActualDto? usuario = await this.helper.GetUsuarioActualAsync();
            if (usuario == null) return Unauthorized();                                    // 401

            Viaje? viaje = await this.repo.GetViajeEntidadAsync(id);
            if (viaje == null) return NotFound();                                          // 404

            if (viaje.IdConductor != usuario.IdCursosUsuarios)
            {
                return StatusCode(403, "Solo el conductor puede editar el viaje");         // 403
            }
            if (viaje.Estado == "CANCELADO")
            {
                return BadRequest("No se puede editar un viaje cancelado");               // 400
            }
            if (viaje.FechaHoraSalida < DateTime.UtcNow)
            {
                return BadRequest("No se puede editar un viaje que ya ha salido");        // 400
            }
            if (dto.PlazasTotales < viaje.PlazasTotales)
            {
                return BadRequest($"Las plazas solo se pueden aumentar (actualmente {viaje.PlazasTotales})");  // 400
            }

            List<int> caracteristicas = dto.Caracteristicas.Distinct().ToList();
            if (!await this.repo.ExistenCaracteristicasAsync(caracteristicas))
            {
                return BadRequest("Alguna característica no existe");                     // 400
            }

            await this.repo.UpdateViajeAsync(viaje, dto, caracteristicas);

            ViajeDetalleDto? actualizado = await this.repo.FindViajeAsync(id);
            if (actualizado == null) return NotFound();
            return actualizado;                                                            // 200
        }

        // PUT /api/viajes/5/cancelar
        [HttpPut("{id:int}/cancelar")]
        public async Task<ActionResult<ViajeDetalleDto>> CancelarViaje(int id)
        {
            UsuarioActualDto? usuario = await this.helper.GetUsuarioActualAsync();
            if (usuario == null) return Unauthorized();                                    // 401

            Viaje? viaje = await this.repo.GetViajeEntidadAsync(id);
            if (viaje == null) return NotFound();                                          // 404

            if (viaje.IdConductor != usuario.IdCursosUsuarios)
            {
                return StatusCode(403, "Solo el conductor puede cancelar el viaje");       // 403
            }
            if (viaje.Estado == "CANCELADO")
            {
                return BadRequest("El viaje ya está cancelado");                          // 400
            }
            if (viaje.FechaHoraSalida < DateTime.UtcNow)
            {
                return BadRequest("No se puede cancelar un viaje que ya ha salido");      // 400
            }

            await this.repo.CancelarViajeAsync(viaje);

            ViajeDetalleDto? cancelado = await this.repo.FindViajeAsync(id);
            if (cancelado == null) return NotFound();
            return cancelado;                                                              // 200
        }
    }
}
