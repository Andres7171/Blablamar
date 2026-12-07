using ApiBlablamar.Data;
using ApiBlablamar.DTOs;
using Microsoft.EntityFrameworkCore;
using ApiBlablamar.Models;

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
    }
}