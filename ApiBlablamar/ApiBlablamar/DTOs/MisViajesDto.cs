namespace ApiBlablamar.DTOs
{
    // Respuesta de GET /api/viajes/mios: dos listas en una sola petición
    public class MisViajesDto
    {
        public List<ViajeDto> ComoConductor { get; set; } = new();
        public List<ViajePasajeroDto> ComoPasajero { get; set; } = new();
    }
}
