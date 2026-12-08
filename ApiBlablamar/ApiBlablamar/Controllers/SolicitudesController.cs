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
    public class SolicitudesController : ControllerBase
    {
        private RepositorySolicitudes repo;
        private RepositoryViajes repoViajes;        // reutilizado: el viaje
        private RepositoryEventos repoEventos;      // reutilizado: la asistencia al evento
        private HelperUsuarioToken helper;

        public SolicitudesController(RepositorySolicitudes repo, RepositoryViajes repoViajes,
                                     RepositoryEventos repoEventos, HelperUsuarioToken helper)
        {
            this.repo = repo;
            this.repoViajes = repoViajes;
            this.repoEventos = repoEventos;
            this.helper = helper;
        }

        // GET /api/viajes/5/solicitudes
        // Solo el conductor: aceptadas + pendientes (lista de espera), con ubicación y mensaje
        [HttpGet("/api/viajes/{idViaje:int}/solicitudes")]
        public async Task<ActionResult<SolicitudesViajeDto>> GetSolicitudesViaje(int idViaje)
        {
            UsuarioActualDto? usuario = await this.helper.GetUsuarioActualAsync();
            if (usuario == null) return Unauthorized();                                    // 401

            Viaje? viaje = await this.repoViajes.GetViajeEntidadAsync(idViaje);
            if (viaje == null) return NotFound();                                          // 404

            if (viaje.IdConductor != usuario.IdCursosUsuarios)
            {
                return StatusCode(403, "Solo el conductor puede ver las solicitudes");     // 403
            }

            return await this.repo.GetSolicitudesViajeAsync(idViaje);                     // 200
        }

        // POST /api/viajes/5/solicitudes
        // Si el coche está lleno también se acepta: queda PENDIENTE (lista de espera)
        [HttpPost("/api/viajes/{idViaje:int}/solicitudes")]
        public async Task<ActionResult<SolicitudDto>> PedirPlaza(int idViaje, SolicitudCreateDto dto)
        {
            UsuarioActualDto? usuario = await this.helper.GetUsuarioActualAsync();
            if (usuario == null) return Unauthorized();                                    // 401

            Viaje? viaje = await this.repoViajes.GetViajeEntidadAsync(idViaje);
            if (viaje == null) return NotFound();                                          // 404

            if (viaje.Estado == "CANCELADO")
            {
                return BadRequest("El viaje está cancelado");                             // 400
            }
            if (viaje.FechaHoraSalida < DateTime.UtcNow)
            {
                return BadRequest("El viaje ya ha salido");                               // 400
            }
            if (viaje.IdConductor == usuario.IdCursosUsuarios)
            {
                return BadRequest("No puedes pedir plaza en tu propio viaje");            // 400
            }
            if (!await this.repoEventos.EstaApuntadoAsync(viaje.IdEvento, usuario.IdCursosUsuarios))
            {
                return BadRequest("Apúntate al evento antes de pedir plaza");             // 400
            }
            if (await this.repo.TieneSolicitudActivaAsync(idViaje, usuario.IdCursosUsuarios))
            {
                return Conflict("Ya tienes una solicitud activa en este viaje");          // 409
            }

            int idSolicitud;
            try
            {
                idSolicitud = await this.repo.InsertSolicitudAsync(viaje, usuario.IdCursosUsuarios, dto);
            }
            catch (DbUpdateException)
            {
                // Dos peticiones a la vez: el índice UX_SOLICITUD_ACTIVA frena la segunda
                return Conflict("Ya tienes una solicitud activa en este viaje");          // 409
            }

            SolicitudDto? creada = await this.repo.FindSolicitudAsync(idSolicitud);
            return StatusCode(201, creada);                                                // 201
        }

        // PUT /api/solicitudes/5/aceptar
        // Solo el conductor; la lista de espera es manual (él decide a quién acepta)
        [HttpPut("{id:int}/aceptar")]
        public async Task<ActionResult<SolicitudDto>> Aceptar(int id)
        {
            UsuarioActualDto? usuario = await this.helper.GetUsuarioActualAsync();
            if (usuario == null) return Unauthorized();                                    // 401

            Solicitud? solicitud = await this.repo.GetSolicitudEntidadAsync(id);
            if (solicitud == null) return NotFound();                                      // 404

            Viaje? viaje = await this.repoViajes.GetViajeEntidadAsync(solicitud.IdViaje);
            if (viaje == null) return NotFound();                                          // 404

            if (viaje.IdConductor != usuario.IdCursosUsuarios)
            {
                return StatusCode(403, "Solo el conductor puede aceptar solicitudes");     // 403
            }
            if (viaje.Estado == "CANCELADO")
            {
                return BadRequest("El viaje está cancelado");                             // 400
            }
            if (viaje.FechaHoraSalida < DateTime.UtcNow)
            {
                return BadRequest("El viaje ya ha salido");                               // 400
            }
            if (solicitud.Estado != "PENDIENTE")
            {
                return BadRequest("Solo se pueden aceptar solicitudes pendientes");       // 400
            }

            bool aceptada = await this.repo.AceptarSolicitudAsync(solicitud, viaje);
            if (!aceptada)
            {
                return Conflict("No quedan plazas libres");                               // 409
            }

            SolicitudDto? resultado = await this.repo.FindSolicitudAsync(id);
            if (resultado == null) return NotFound();
            return resultado;                                                              // 200
        }

        // PUT /api/solicitudes/5/rechazar
        // Solo el conductor y solo solicitudes PENDIENTE
        // (rechazar a un pasajero ya ACEPTADO queda pendiente de decidir)
        [HttpPut("{id:int}/rechazar")]
        public async Task<ActionResult<SolicitudDto>> Rechazar(int id)
        {
            UsuarioActualDto? usuario = await this.helper.GetUsuarioActualAsync();
            if (usuario == null) return Unauthorized();                                    // 401

            Solicitud? solicitud = await this.repo.GetSolicitudEntidadAsync(id);
            if (solicitud == null) return NotFound();                                      // 404

            Viaje? viaje = await this.repoViajes.GetViajeEntidadAsync(solicitud.IdViaje);
            if (viaje == null) return NotFound();                                          // 404

            if (viaje.IdConductor != usuario.IdCursosUsuarios)
            {
                return StatusCode(403, "Solo el conductor puede rechazar solicitudes");    // 403
            }
            if (viaje.Estado == "CANCELADO")
            {
                return BadRequest("El viaje está cancelado");                             // 400
            }
            if (viaje.FechaHoraSalida < DateTime.UtcNow)
            {
                return BadRequest("El viaje ya ha salido");                               // 400
            }
            if (solicitud.Estado != "PENDIENTE")
            {
                return BadRequest("Solo se pueden rechazar solicitudes pendientes");      // 400
            }

            await this.repo.RechazarSolicitudAsync(solicitud, viaje);

            SolicitudDto? resultado = await this.repo.FindSolicitudAsync(id);
            if (resultado == null) return NotFound();
            return resultado;                                                              // 200
        }

        // PUT /api/solicitudes/5/cancelar
        // Solo el pasajero: sale de la lista de espera o deja su plaza
        [HttpPut("{id:int}/cancelar")]
        public async Task<ActionResult<SolicitudDto>> Cancelar(int id)
        {
            UsuarioActualDto? usuario = await this.helper.GetUsuarioActualAsync();
            if (usuario == null) return Unauthorized();                                    // 401

            Solicitud? solicitud = await this.repo.GetSolicitudEntidadAsync(id);
            if (solicitud == null) return NotFound();                                      // 404

            // Aquí el permiso es del PASAJERO de la solicitud (no del conductor)
            if (solicitud.IdPasajero != usuario.IdCursosUsuarios)
            {
                return StatusCode(403, "Solo el pasajero puede cancelar su solicitud");    // 403
            }
            if (solicitud.Estado != "PENDIENTE" && solicitud.Estado != "ACEPTADA")
            {
                return BadRequest("Solo se pueden cancelar solicitudes pendientes o aceptadas");  // 400
            }

            Viaje? viaje = await this.repoViajes.GetViajeEntidadAsync(solicitud.IdViaje);
            if (viaje == null) return NotFound();                                          // 404

            if (viaje.Estado == "CANCELADO")
            {
                return BadRequest("El viaje ya está cancelado");                          // 400
            }
            if (viaje.FechaHoraSalida < DateTime.UtcNow)
            {
                return BadRequest("El viaje ya ha salido");                               // 400
            }

            await this.repo.CancelarSolicitudAsync(solicitud, viaje);

            SolicitudDto? resultado = await this.repo.FindSolicitudAsync(id);
            if (resultado == null) return NotFound();
            return resultado;                                                              // 200
        }
    }
}
