using ApiBlablamar.Data;
using ApiBlablamar.DTOs;
using ApiBlablamar.Models;
using Microsoft.EntityFrameworkCore;

namespace ApiBlablamar.Repositories
{
    public class RepositoryViajes
    {
        private BlaBlaMarContext context;

        public RepositoryViajes(BlaBlaMarContext context)
        {
            this.context = context;
        }

        // Consulta base: vista VW_VIAJES + evento + datos del conductor
        // (las características se cargan aparte, ver CargarCaracteristicasAsync)
        private IQueryable<ViajeDto> GetConsultaViajes()
        {
            return from v in this.context.VistaViajes
                   join e in this.context.Eventos on v.IdEvento equals e.IdEvento
                   join cu in this.context.CursosUsuarios on v.IdConductor equals cu.IdCursoUsuario
                   join u in this.context.Usuarios on cu.IdUsuario equals (int?)u.IdUsuario
                   select new ViajeDto
                   {
                       IdViaje = v.IdViaje,
                       IdEvento = v.IdEvento,
                       NombreEvento = e.Nombre,
                       IdConductor = v.IdConductor,
                       NombreConductor = u.Nombre + " " + u.Apellidos,
                       ImagenConductor = u.Imagen,
                       FechaHoraSalida = v.FechaHoraSalida,
                       FechaHoraLlegadaEstimada = v.FechaHoraLlegadaEstimada,
                       PlazasTotales = v.PlazasTotales,
                       PlazasDisponibles = v.PlazasDisponibles,
                       PuntoSalida = v.PuntoSalida,
                       PuntoRecogida = v.PuntoRecogida,
                       PuntoLlegada = v.PuntoLlegada,
                       Descripcion = v.Descripcion,
                       Precio = v.Precio,
                       Estado = v.Estado,
                       EstadoReal = v.EstadoReal
                   };
        }

        // Rellena la lista de características de cada viaje con UNA sola consulta
        private async Task CargarCaracteristicasAsync(List<ViajeDto> viajes)
        {
            List<int> idsViajes = viajes.Select(v => v.IdViaje).ToList();

            var filas = await (from vc in this.context.ViajesCaracteristicas
                               join c in this.context.Caracteristicas
                                   on vc.IdCaracteristica equals c.IdCaracteristica
                               where idsViajes.Contains(vc.IdViaje)
                               select new
                               {
                                   vc.IdViaje,
                                   Caracteristica = new CaracteristicaDto
                                   {
                                       IdCaracteristica = c.IdCaracteristica,
                                       Nombre = c.Nombre,
                                       Icono = c.Icono
                                   }
                               }).ToListAsync();

            foreach (ViajeDto viaje in viajes)
            {
                viaje.Caracteristicas = filas
                    .Where(f => f.IdViaje == viaje.IdViaje)
                    .Select(f => f.Caracteristica)
                    .ToList();
            }
        }

        public async Task<bool> ExisteEventoAsync(int idEvento)
        {
            return await this.context.Eventos.AnyAsync(e => e.IdEvento == idEvento);
        }

        // Viajes no cancelados de un evento, ordenados por salida.
        // Si llegan características, solo los viajes que tienen TODAS ellas.
        public async Task<List<ViajeDto>> GetViajesEventoAsync(int idEvento, List<int> caracteristicas)
        {
            IQueryable<ViajeDto> consulta = this.GetConsultaViajes()
                .Where(v => v.IdEvento == idEvento && v.Estado != "CANCELADO");

            if (caracteristicas.Count > 0)
            {
                List<int> ids = caracteristicas.Distinct().ToList();
                int total = ids.Count;

                // el viaje debe tener tantas de las características pedidas como se han pedido
                consulta = consulta.Where(v => this.context.ViajesCaracteristicas
                    .Count(vc => vc.IdViaje == v.IdViaje && ids.Contains(vc.IdCaracteristica)) == total);
            }

            List<ViajeDto> viajes = await consulta
                .OrderBy(v => v.FechaHoraSalida)
                .ToListAsync();

            await this.CargarCaracteristicasAsync(viajes);
            return viajes;
        }

        // Viajes que ofrece el alumno (todos los estados), más recientes primero
        public async Task<List<ViajeDto>> GetViajesConductorAsync(int idAlumno)
        {
            List<ViajeDto> viajes = await this.GetConsultaViajes()
                .Where(v => v.IdConductor == idAlumno)
                .OrderByDescending(v => v.FechaHoraSalida)
                .ToListAsync();

            await this.CargarCaracteristicasAsync(viajes);
            return viajes;
        }

        // Viajes en los que el alumno ha pedido plaza, con SU solicitud más reciente de cada uno
        public async Task<List<ViajePasajeroDto>> GetViajesPasajeroAsync(int idAlumno)
        {
            // 1. La solicitud más reciente de cada viaje (la de id más alto)
            List<int> idsSolicitudes = await this.context.Solicitudes
                .Where(s => s.IdPasajero == idAlumno)
                .GroupBy(s => s.IdViaje)
                .Select(g => g.Max(s => s.IdSolicitud))
                .ToListAsync();

            List<Solicitud> solicitudes = await this.context.Solicitudes
                .Where(s => idsSolicitudes.Contains(s.IdSolicitud))
                .ToListAsync();

            // 2. Los viajes de esas solicitudes
            List<int> idsViajes = solicitudes.Select(s => s.IdViaje).ToList();
            List<ViajeDto> viajes = await this.GetConsultaViajes()
                .Where(v => idsViajes.Contains(v.IdViaje))
                .ToListAsync();
            await this.CargarCaracteristicasAsync(viajes);

            // 3. Juntar cada viaje con su solicitud (en memoria)
            return viajes
                .Select(v =>
                {
                    Solicitud s = solicitudes.First(s => s.IdViaje == v.IdViaje);
                    return new ViajePasajeroDto
                    {
                        Viaje = v,
                        IdSolicitud = s.IdSolicitud,
                        EstadoSolicitud = s.Estado,
                        FechaSolicitud = s.FechaSolicitud
                    };
                })
                .OrderByDescending(vp => vp.Viaje.FechaHoraSalida)
                .ToList();
        }

        // Detalle de un viaje (cualquier estado) + pasajeros aceptados. null si no existe
        public async Task<ViajeDetalleDto?> FindViajeAsync(int idViaje)
        {
            ViajeDto? viaje = await this.GetConsultaViajes()
                .FirstOrDefaultAsync(v => v.IdViaje == idViaje);
            if (viaje == null) return null;

            // reutilizamos el método de la 6.1 pasándole una lista de un solo viaje
            await this.CargarCaracteristicasAsync(new List<ViajeDto> { viaje });

            List<PasajeroDto> pasajeros = await (
                from s in this.context.Solicitudes
                join cu in this.context.CursosUsuarios on s.IdPasajero equals cu.IdCursoUsuario
                join u in this.context.Usuarios on cu.IdUsuario equals (int?)u.IdUsuario
                where s.IdViaje == idViaje && s.Estado == "ACEPTADA"
                orderby s.FechaRespuesta
                select new PasajeroDto
                {
                    IdPasajero = s.IdPasajero,
                    Nombre = u.Nombre + " " + u.Apellidos,
                    Imagen = u.Imagen
                }).ToListAsync();

            return new ViajeDetalleDto
            {
                Viaje = viaje,
                Pasajeros = pasajeros
            };
        }

        // ¿Existen TODAS estas características en el catálogo?
        public async Task<bool> ExistenCaracteristicasAsync(List<int> ids)
        {
            int encontradas = await this.context.Caracteristicas
                .CountAsync(c => ids.Contains(c.IdCaracteristica));
            return encontradas == ids.Count;
        }

        // Crea el viaje y sus características. Devuelve el id del viaje.
        // Dos SaveChanges -> transacción explícita para que se guarde todo o nada.
        public async Task<int> InsertViajeAsync(int idEvento, int idConductor, ViajeCreateDto dto,
                                                DateTime salidaUtc, DateTime? llegadaUtc, List<int> caracteristicas)
        {
            using var transaccion = await this.context.Database.BeginTransactionAsync();

            Viaje viaje = new Viaje
            {
                IdEvento = idEvento,
                IdConductor = idConductor,
                FechaHoraSalida = salidaUtc,
                FechaHoraLlegadaEstimada = llegadaUtc,
                PlazasTotales = dto.PlazasTotales,
                PuntoSalida = dto.PuntoSalida,
                PuntoRecogida = dto.PuntoRecogida,
                PuntoLlegada = dto.PuntoLlegada,
                Descripcion = dto.Descripcion,
                Precio = dto.Precio
                // Estado y FechaCreacion ya tienen valor por defecto en el modelo
            };
            this.context.Viajes.Add(viaje);
            await this.context.SaveChangesAsync();          // 1º: ahora viaje.IdViaje ya tiene valor

            foreach (int idCaracteristica in caracteristicas)
            {
                this.context.ViajesCaracteristicas.Add(new ViajeCaracteristica
                {
                    IdViaje = viaje.IdViaje,
                    IdCaracteristica = idCaracteristica
                });
            }
            await this.context.SaveChangesAsync();          // 2º: las filas de VIAJECARACTERISTICAS

            await transaccion.CommitAsync();
            return viaje.IdViaje;
        }

        // Actualiza descripción, plazas y características. Un único SaveChanges.
        public async Task UpdateViajeAsync(Viaje viaje, ViajeUpdateDto dto, List<int> caracteristicas)
        {
            viaje.Descripcion = dto.Descripcion;
            viaje.PlazasTotales = dto.PlazasTotales;

            // Características: quitar las que ya no están y añadir las nuevas.
            // (Borrar todas y reinsertar fallaría: EF tendría dos objetos con la misma clave)
            List<ViajeCaracteristica> actuales = await this.context.ViajesCaracteristicas
                .Where(vc => vc.IdViaje == viaje.IdViaje)
                .ToListAsync();

            List<ViajeCaracteristica> sobran = actuales
                .Where(vc => !caracteristicas.Contains(vc.IdCaracteristica))
                .ToList();
            this.context.ViajesCaracteristicas.RemoveRange(sobran);

            List<int> idsActuales = actuales.Select(vc => vc.IdCaracteristica).ToList();
            foreach (int idCaracteristica in caracteristicas.Where(id => !idsActuales.Contains(id)))
            {
                this.context.ViajesCaracteristicas.Add(new ViajeCaracteristica
                {
                    IdViaje = viaje.IdViaje,
                    IdCaracteristica = idCaracteristica
                });
            }

            await this.context.SaveChangesAsync();
        }

        // La entidad tal cual está en la tabla (para modificarla). null si no existe
        public async Task<Viaje?> GetViajeEntidadAsync(int idViaje)
        {
            return await this.context.Viajes.FindAsync(idViaje);
        }

        // Cancela el viaje y avisa a sus pasajeros (aceptados y pendientes).
        // Las solicitudes no se tocan (mismo criterio que al cancelar un evento).
        // Un único SaveChanges = una única transacción.
        public async Task CancelarViajeAsync(Viaje viaje)
        {
            viaje.Estado = "CANCELADO";

            List<int> pasajeros = await this.context.Solicitudes
                .Where(s => s.IdViaje == viaje.IdViaje
                         && (s.Estado == "ACEPTADA" || s.Estado == "PENDIENTE"))
                .Select(s => s.IdPasajero)
                .Distinct()
                .ToListAsync();

            foreach (int idPasajero in pasajeros)
            {
                this.context.Notificaciones.Add(new Notificacion
                {
                    IdDestinatario = idPasajero,
                    Tipo = "VIAJE_CANCELADO",
                    IdEvento = viaje.IdEvento,
                    IdViaje = viaje.IdViaje
                });
            }

            await this.context.SaveChangesAsync();
        }
    }
}
