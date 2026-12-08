using ApiBlablamar.Data;
using ApiBlablamar.DTOs;
using ApiBlablamar.Models;
using Microsoft.EntityFrameworkCore;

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
