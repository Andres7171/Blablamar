using ApiBlablamar.Data;
using ApiBlablamar.DTOs;
using ApiBlablamar.Models;
using Microsoft.EntityFrameworkCore;

namespace ApiBlablamar.Repositories
{
    public class RepositoryNotificaciones
    {
        private BlaBlaMarContext context;

        public RepositoryNotificaciones(BlaBlaMarContext context)
        {
            this.context = context;
        }

        // Mis notificaciones (las 50 más recientes), con el mensaje ya redactado
        public async Task<List<NotificacionDto>> GetNotificacionesAsync(int idAlumno, bool soloNoLeidas)
        {
            var consulta = this.context.Notificaciones
                .Where(n => n.IdDestinatario == idAlumno);

            if (soloNoLeidas)
            {
                consulta = consulta.Where(n => !n.Leida);
            }

            List<NotificacionDto> notificaciones = await consulta
                .OrderByDescending(n => n.Fecha)
                .ThenByDescending(n => n.IdNotificacion)
                .Take(50)
                .Select(n => new NotificacionDto
                {
                    IdNotificacion = n.IdNotificacion,
                    Tipo = n.Tipo,
                    Leida = n.Leida,
                    Fecha = n.Fecha,
                    IdEvento = n.IdEvento,
                    IdViaje = n.IdViaje,
                    IdSolicitud = n.IdSolicitud,
                    // subconsultas: EF las traduce a SQL (pueden dar null)
                    NombreEvento = this.context.Eventos
                        .Where(e => e.IdEvento == n.IdEvento)
                        .Select(e => e.Nombre)
                        .FirstOrDefault(),
                    NombrePasajero = (from s in this.context.Solicitudes
                                      join cu in this.context.CursosUsuarios on s.IdPasajero equals cu.IdCursoUsuario
                                      join u in this.context.Usuarios on cu.IdUsuario equals (int?)u.IdUsuario
                                      where s.IdSolicitud == n.IdSolicitud
                                      select u.Nombre + " " + u.Apellidos).FirstOrDefault()
                })
                .ToListAsync();

            // El texto se compone en C# (en memoria), según el tipo
            foreach (NotificacionDto n in notificaciones)
            {
                n.Mensaje = this.CrearMensaje(n);
            }
            return notificaciones;
        }

        // Nº de notificaciones no leídas (para la campanita)
        public async Task<int> CountNoLeidasAsync(int idAlumno)
        {
            return await this.context.Notificaciones
                .CountAsync(n => n.IdDestinatario == idAlumno && !n.Leida);
        }

        // La entidad tal cual está en la tabla. null si no existe
        public async Task<Notificacion?> GetNotificacionEntidadAsync(int idNotificacion)
        {
            return await this.context.Notificaciones.FindAsync(idNotificacion);
        }

        // Marca una como leída (si ya lo estaba, no hace nada)
        public async Task MarcarLeidaAsync(Notificacion notificacion)
        {
            if (notificacion.Leida) return;
            notificacion.Leida = true;
            await this.context.SaveChangesAsync();
        }

        // Marca todas las del alumno como leídas con un único UPDATE en SQL
        // (sin cargarlas en memoria). Devuelve cuántas ha cambiado.
        public async Task<int> MarcarTodasLeidasAsync(int idAlumno)
        {
            return await this.context.Notificaciones
                .Where(n => n.IdDestinatario == idAlumno && !n.Leida)
                .ExecuteUpdateAsync(s => s.SetProperty(n => n.Leida, true));
        }

        private string CrearMensaje(NotificacionDto n)
        {
            string evento = n.NombreEvento ?? "un evento";
            string pasajero = n.NombrePasajero ?? "Un pasajero";

            return n.Tipo switch
            {
                "SOLICITUD_NUEVA"     => $"{pasajero} ha pedido plaza en tu viaje a {evento}",
                "SOLICITUD_CANCELADA" => $"{pasajero} ha cancelado su solicitud en tu viaje a {evento}",
                "SOLICITUD_ACEPTADA"  => $"Tu solicitud para el viaje a {evento} ha sido aceptada",
                "SOLICITUD_RECHAZADA" => $"Tu solicitud para el viaje a {evento} ha sido rechazada",
                "VIAJE_CANCELADO"     => $"Se ha cancelado un viaje del evento {evento}",
                "EVENTO_CANCELADO"    => $"Se ha cancelado el evento {evento}",
                _                     => "Tienes una notificación nueva"
            };
        }
    }
}
