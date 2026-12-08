using ApiBlablamar.Data;
using ApiBlablamar.DTOs;
using Microsoft.EntityFrameworkCore;
using ApiBlablamar.Models;
using System.Data;

namespace ApiBlablamar.Repositories
{
    public class RepositoryEventos
    {
        private BlaBlaMarContext context;

        public RepositoryEventos(BlaBlaMarContext context)
        {
            this.context = context;
        }

        // Consulta base: eventos + datos del creador + nº de asistentes
        private IQueryable<EventoDto> GetConsultaEventos()
        {
            DateTime ahora = DateTime.UtcNow;

            return from e in this.context.Eventos
                   join cu in this.context.CursosUsuarios on e.IdCreador equals cu.IdCursoUsuario
                   join u in this.context.Usuarios on cu.IdUsuario equals (int?)u.IdUsuario
                   select new EventoDto
                   {
                       IdEvento = e.IdEvento,
                       IdCreador = e.IdCreador,
                       Nombre = e.Nombre,
                       Descripcion = e.Descripcion,
                       FechaHora = e.FechaHora,
                       Lugar = e.Lugar,
                       Direccion = e.Direccion,
                       Imagen = e.Imagen,
                       Aforo = e.Aforo,
                       Estado = e.Estado,
                       // EF lo traduce a un CASE WHEN en SQL (igual que ESTADOREAL en VW_VIAJES)
                       EstadoReal = e.Estado == "CANCELADO" ? "CANCELADO"
                                  : e.FechaHora < ahora ? "FINALIZADO"
                                  : "PUBLICADO",
                       NombreCreador = u.Nombre + " " + u.Apellidos,
                       ImagenCreador = u.Imagen,
                       NumAsistentes = this.context.Asistencias.Count(a => a.IdEvento == e.IdEvento)
                   };
        }

        // Eventos publicados que aún no han pasado, ordenados por fecha
        public async Task<List<EventoDto>> GetEventosAsync()
        {
            DateTime ahora = DateTime.UtcNow;
            return await this.GetConsultaEventos()
                .Where(e => e.Estado == "PUBLICADO" && e.FechaHora >= ahora)
                .OrderBy(e => e.FechaHora)
                .ToListAsync();
        }

        // Un evento por su id (publicado o cancelado). Si no existe devuelve null
        public async Task<EventoDto?> FindEventoAsync(int idEvento)
        {
            return await this.GetConsultaEventos()
                .FirstOrDefaultAsync(e => e.IdEvento == idEvento);
        }

        // Eventos creados por el alumno (todos los estados), más recientes primero
        public async Task<List<EventoDto>> GetEventosCreadosAsync(int idAlumno)
        {
            return await this.GetConsultaEventos()
                .Where(e => e.IdCreador == idAlumno)
                .OrderByDescending(e => e.FechaHora)
                .ToListAsync();
        }

        // Eventos a los que el alumno está apuntado (todos los estados), más recientes primero
        // El Any() dentro del Where se traduce a un WHERE EXISTS en SQL
        public async Task<List<EventoDto>> GetEventosAsistoAsync(int idAlumno)
        {
            return await this.GetConsultaEventos()
                .Where(e => this.context.Asistencias
                    .Any(a => a.IdEvento == e.IdEvento && a.IdCursoUsuario == idAlumno))
                .OrderByDescending(e => e.FechaHora)
                .ToListAsync();
        }

        // Inserta un evento y devuelve su id (el que genera la BBDD)
        public async Task<int> InsertEventoAsync(int idCreador, EventoCreateDto dto, DateTime fechaUtc)
        {
            Evento evento = new Evento
            {
                IdCreador = idCreador,
                Nombre = dto.Nombre,
                Descripcion = dto.Descripcion,
                FechaHora = fechaUtc,
                Lugar = dto.Lugar,
                Direccion = dto.Direccion,
                Imagen = dto.Imagen,
                Aforo = dto.Aforo
            };

            this.context.Eventos.Add(evento);
            await this.context.SaveChangesAsync();
            return evento.IdEvento;    
        }

        public async Task<Evento?> GetEventoEntidadAsync(int idEvento)
        {
            return await this.context.Eventos.FindAsync(idEvento);
        }

        public async Task<int> CountAsistentesAsync(int idEvento)
        {
            return await this.context.Asistencias.CountAsync(a => a.IdEvento == idEvento);
        }

        public async Task UpdateEventoAsync(Evento evento, EventoCreateDto dto, DateTime fechaUtc)
        {
            evento.Nombre = dto.Nombre;
            evento.Descripcion = dto.Descripcion;
            evento.FechaHora = fechaUtc;
            evento.Lugar = dto.Lugar;
            evento.Direccion = dto.Direccion;
            evento.Imagen = dto.Imagen;
            evento.Aforo = dto.Aforo;

            await this.context.SaveChangesAsync();
        }

        // Cancela el evento, sus viajes programados y genera las notificaciones.
        // Un único SaveChanges = una única transacción: o se guarda todo o nada.
        public async Task CancelarEventoAsync(Evento evento)
        {
            int idEvento = evento.IdEvento;
            int idCreador = evento.IdCreador;

            // 1. El evento
            evento.Estado = "CANCELADO";

            // 2. Avisar a los asistentes (menos al creador)
            List<int> asistentes = await this.context.Asistencias
                .Where(a => a.IdEvento == idEvento && a.IdCursoUsuario != idCreador)
                .Select(a => a.IdCursoUsuario)
                .ToListAsync();

            foreach (int idAlumno in asistentes)
            {
                this.context.Notificaciones.Add(new Notificacion
                {
                    IdDestinatario = idAlumno,
                    Tipo = "EVENTO_CANCELADO",
                    IdEvento = idEvento
                });
            }

            // 3. Cancelar sus viajes programados y avisar a conductor y pasajeros
            List<Viaje> viajes = await this.context.Viajes
                .Where(v => v.IdEvento == idEvento && v.Estado == "PROGRAMADO")
                .ToListAsync();

            foreach (Viaje viaje in viajes)
            {
                viaje.Estado = "CANCELADO";

                List<int> pasajeros = await this.context.Solicitudes
                    .Where(s => s.IdViaje == viaje.IdViaje
                             && (s.Estado == "ACEPTADA" || s.Estado == "PENDIENTE"))
                    .Select(s => s.IdPasajero)
                    .ToListAsync();

                // conductor + pasajeros, sin repetir y sin el creador del evento
                List<int> destinatarios = pasajeros
                    .Append(viaje.IdConductor)
                    .Distinct()
                    .Where(id => id != idCreador)
                    .ToList();

                foreach (int idAlumno in destinatarios)
                {
                    this.context.Notificaciones.Add(new Notificacion
                    {
                        IdDestinatario = idAlumno,
                        Tipo = "VIAJE_CANCELADO",
                        IdEvento = idEvento,
                        IdViaje = viaje.IdViaje
                    });
                }
            }

            // 4. Guardar TODO de una vez
            await this.context.SaveChangesAsync();
        }

        // ¿Este alumno ya está apuntado a este evento?
        public async Task<bool> EstaApuntadoAsync(int idEvento, int idAlumno)
        {
            return await this.context.Asistencias
                .AnyAsync(a => a.IdEvento == idEvento && a.IdCursoUsuario == idAlumno);
        }

        // Apunta al alumno si queda aforo. Devuelve false si está lleno.
        // Transacción Serializable: contar + insertar es atómico frente a otros usuarios.
        public async Task<bool> ApuntarseAsync(int idEvento, int idAlumno, int? aforo)
        {
            using var transaccion = await this.context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            if (aforo != null)
            {
                int apuntados = await this.context.Asistencias
                    .CountAsync(a => a.IdEvento == idEvento);
                if (apuntados >= aforo)
                {
                    return false;   // al salir sin Commit, la transacción se deshace sola
                }
            }

            this.context.Asistencias.Add(new Asistencia
            {
                IdEvento = idEvento,
                IdCursoUsuario = idAlumno
            });
            await this.context.SaveChangesAsync();

            await transaccion.CommitAsync();
            return true;
        }

        // ¿El alumno es conductor de algún viaje PROGRAMADO en este evento?
        public async Task<bool> TieneViajeActivoAsync(int idEvento, int idAlumno)
        {
            return await this.context.Viajes
                .AnyAsync(v => v.IdEvento == idEvento
                            && v.IdConductor == idAlumno
                            && v.Estado == "PROGRAMADO");
        }

        // ¿El alumno tiene una solicitud PENDIENTE o ACEPTADA en algún viaje PROGRAMADO de este evento?
        // (el Any interior se traduce a un EXISTS en SQL)
        public async Task<bool> TieneSolicitudActivaAsync(int idEvento, int idAlumno)
        {
            return await this.context.Solicitudes
                .AnyAsync(s => s.IdPasajero == idAlumno
                            && (s.Estado == "PENDIENTE" || s.Estado == "ACEPTADA")
                            && this.context.Viajes.Any(v => v.IdViaje == s.IdViaje
                                                         && v.IdEvento == idEvento
                                                         && v.Estado == "PROGRAMADO"));
        }

        // Borra la asistencia del alumno. Devuelve false si no estaba apuntado.
        public async Task<bool> DesapuntarseAsync(int idEvento, int idAlumno)
        {
            Asistencia? asistencia = await this.context.Asistencias
                .FirstOrDefaultAsync(a => a.IdEvento == idEvento && a.IdCursoUsuario == idAlumno);

            if (asistencia == null) return false;

            this.context.Asistencias.Remove(asistencia);
            await this.context.SaveChangesAsync();
            return true;
        }
    }
}