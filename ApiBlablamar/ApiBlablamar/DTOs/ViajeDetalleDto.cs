namespace ApiBlablamar.DTOs
{
    // Respuesta de GET /api/viajes/{id}: el viaje + sus pasajeros aceptados
    public class ViajeDetalleDto
    {
        public ViajeDto Viaje { get; set; } = new();
        public List<PasajeroDto> Pasajeros { get; set; } = new();
    }
}
