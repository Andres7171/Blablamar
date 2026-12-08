using ApiBlablamar.DTOs;
using ApiBlablamar.Helpers;
using ApiBlablamar.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace ApiBlablamar.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ViajesController : ControllerBase
    {
        private RepositoryViajes repo;
        private HelperUsuarioToken helper;

        public ViajesController(RepositoryViajes repo, HelperUsuarioToken helper)
        {
            this.repo = repo;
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

        // GET /api/viajes/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<ViajeDetalleDto>> FindViaje(int id)
        {
            ViajeDetalleDto? detalle = await this.repo.FindViajeAsync(id);
            if (detalle == null) return NotFound();             // 404
            return detalle;                                     // 200
        }
    }
}
