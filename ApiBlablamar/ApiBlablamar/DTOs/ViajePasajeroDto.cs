namespace ApiBlablamar.DTOs
{
    // Un viaje visto desde el pasajero: el viaje + el estado de MI solicitud
    public class ViajePasajeroDto
    {
        public ViajeDto Viaje { get; set; } = new();
        public int IdSolicitud { get; set; }
        public string EstadoSolicitud { get; set; } = string.Empty;   // PENDIENTE | ACEPTADA | RECHAZADA | CANCELADA
        public DateTime FechaSolicitud { get; set; }
    }
}
