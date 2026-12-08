using ApiBlablamar.Data;
using ApiBlablamar.DTOs;
using ApiBlablamar.Models;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace ApiBlablamar.Repositories
{
    public class RepositorySolicitudes
    {
        private BlaBlaMarContext context;

        public RepositorySolicitudes(BlaBlaMarContext context)
        {
            this.context = context;
        }

        // Consulta base: solicitud + datos del pasajero
        private IQueryable<SolicitudDto> GetConsultaSolicitudes()
        {
            return from s in this.context.Solicitudes
                   join cu in this.context.CursosUsuarios on s.IdPasajero equals cu.IdCursoUsuario
                   join u in this.context.Usuarios on cu.IdUsuario equals (int?)u.IdUsuario
                   select new SolicitudDto
                   {
                       IdSolicitud = s.IdSolicitud,
                       IdViaje = s.IdViaje,
                       IdPasajero = s.IdPasajero,
                       NombrePasajero = u.Nombre + " " + u.Apellidos,
                       ImagenPasajero = u.Imagen,
                       Ubicacion = s.Ubicacion,
                       Mensaje = s.Mensaje,
                       Estado = s.Estado,
                       FechaSolicitud = s.FechaSolicitud,
                       FechaRespuesta = s.FechaRespuesta
                   };
        }

        // Una solicitud con los datos del pasajero. null si no existe
        public async Task<SolicitudDto?> FindSolicitudAsync(int idSolicitud)
        {
            return await this.GetConsultaSolicitudes()
                .FirstOrDefaultAsync(s => s.IdSolicitud == idSolicitud);
        }

        // Solicitudes activas de un viaje, separadas en aceptadas y pendientes (lista de espera)
        public async Task<SolicitudesViajeDto> GetSolicitudesViajeAsync(int idViaje)
        {
            int plazasDisponibles = await this.context.VistaViajes
                .Where(v => v.IdViaje == idViaje)
                .Select(v => v.PlazasDisponibles)
                .FirstOrDefaultAsync();

            // Una sola consulta; se separan en memoria (son pocas por viaje)
            List<SolicitudDto> activas = await this.GetConsultaSolicitudes()
                .Where(s => s.IdViaje == idViaje
                         && (s.Estado == "ACEPTADA" || s.Estado == "PENDIENTE"))
                .ToListAsync();

            return new SolicitudesViajeDto
            {
                PlazasDisponibles = plazasDisponibles,
                Aceptadas = activas
                    .Where(s => s.Estado == "ACEPTADA")
                    .OrderBy(s => s.FechaRespuesta)
                    .ToList(),
                Pendientes = activas
                    .Where(s => s.Estado == "PENDIENTE")
                    .OrderBy(s => s.FechaSolicitud)
                    .ToList()
            };
        }

        // La entidad tal cual está en la tabla (para modificarla). null si no existe
        public async Task<Solicitud?> GetSolicitudEntidadAsync(int idSolicitud)
        {
            return await this.context.Solicitudes.FindAsync(idSolicitud);
        }

        // Acepta la solicitud si quedan plazas y avisa al pasajero. Devuelve false si el coche está lleno.
        // Serializable: contar aceptadas + aceptar es atómico frente a otras peticiones.
        public async Task<bool> AceptarSolicitudAsync(Solicitud solicitud, Viaje viaje)
        {
            using var transaccion = await this.context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            int aceptadas = await this.context.Solicitudes
                .CountAsync(s => s.IdViaje == viaje.IdViaje && s.Estado == "ACEPTADA");
            if (aceptadas >= viaje.PlazasTotales)
            {
                return false;       // sin Commit: la transacción se deshace sola
            }

            solicitud.Estado = "ACEPTADA";
            solicitud.FechaRespuesta = DateTime.UtcNow;

            this.context.Notificaciones.Add(new Notificacion
            {
                IdDestinatario = solicitud.IdPasajero,
                Tipo = "SOLICITUD_ACEPTADA",
                IdEvento = viaje.IdEvento,
                IdViaje = viaje.IdViaje,
                IdSolicitud = solicitud.IdSolicitud
            });

            await this.context.SaveChangesAsync();      // un único SaveChanges: solicitud + notificación
            await transaccion.CommitAsync();
            return true;
        }

        // Rechaza la solicitud y avisa al pasajero. Un único SaveChanges (no hay plazas que contar).
        public async Task RechazarSolicitudAsync(Solicitud solicitud, Viaje viaje)
        {
            solicitud.Estado = "RECHAZADA";
            solicitud.FechaRespuesta = DateTime.UtcNow;

            this.context.Notificaciones.Add(new Notificacion
            {
                IdDestinatario = solicitud.IdPasajero,
                Tipo = "SOLICITUD_RECHAZADA",
                IdEvento = viaje.IdEvento,
                IdViaje = viaje.IdViaje,
                IdSolicitud = solicitud.IdSolicitud
            });

            await this.context.SaveChangesAsync();
        }

        // El pasajero cancela su solicitud (pendiente o aceptada) y se avisa al conductor.
        // Si estaba ACEPTADA, la plaza se libera sola en VW_VIAJES (no se acepta a nadie
        // automáticamente: el conductor decide). FechaRespuesta no se toca. Un único SaveChanges.
        public async Task CancelarSolicitudAsync(Solicitud solicitud, Viaje viaje)
        {
            solicitud.Estado = "CANCELADA";

            this.context.Notificaciones.Add(new Notificacion
            {
                IdDestinatario = viaje.IdConductor,
                Tipo = "SOLICITUD_CANCELADA",
                IdEvento = viaje.IdEvento,
                IdViaje = viaje.IdViaje,
                IdSolicitud = solicitud.IdSolicitud
            });

            await this.context.SaveChangesAsync();
        }

        // ¿Tiene ya una solicitud PENDIENTE o ACEPTADA en este viaje?
        public async Task<bool> TieneSolicitudActivaAsync(int idViaje, int idPasajero)
        {
            return await this.context.Solicitudes
                .AnyAsync(s => s.IdViaje == idViaje && s.IdPasajero == idPasajero
                            && (s.Estado == "PENDIENTE" || s.Estado == "ACEPTADA"));
        }

        // Crea la solicitud y avisa al conductor. Devuelve el id de la solicitud.
        // La notificación necesita el IdSolicitud -> dos SaveChanges -> transacción.
        public async Task<int> InsertSolicitudAsync(Viaje viaje, int idPasajero, SolicitudCreateDto dto)
        {
            using var transaccion = await this.context.Database.BeginTransactionAsync();

            Solicitud solicitud = new Solicitud
            {
                IdViaje = viaje.IdViaje,
                IdPasajero = idPasajero,
                Ubicacion = dto.Ubicacion,
                Mensaje = dto.Mensaje
                // Estado (PENDIENTE) y FechaSolicitud ya tienen valor por defecto en el modelo
            };
            this.context.Solicitudes.Add(solicitud);
            await this.context.SaveChangesAsync();          // 1º: ahora solicitud.IdSolicitud tiene valor

            this.context.Notificaciones.Add(new Notificacion
            {
                IdDestinatario = viaje.IdConductor,
                Tipo = "SOLICITUD_NUEVA",
                IdEvento = viaje.IdEvento,
                IdViaje = viaje.IdViaje,
                IdSolicitud = solicitud.IdSolicitud
            });
            await this.context.SaveChangesAsync();          // 2º: la notificación

            await transaccion.CommitAsync();
            return solicitud.IdSolicitud;
        }
    }
}
