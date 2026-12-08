namespace ApiBlablamar.DTOs
{
    // Respuesta de GET /api/viajes/{id}/solicitudes (solo para el conductor)
    public class SolicitudesViajeDto
    {
        public int PlazasDisponibles { get; set; }
        public List<SolicitudDto> Aceptadas { get; set; } = new();
        public List<SolicitudDto> Pendientes { get; set; } = new();   // lista de espera, más antigua primero
    }
}
