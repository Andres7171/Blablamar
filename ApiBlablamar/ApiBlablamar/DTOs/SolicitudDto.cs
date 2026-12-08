namespace ApiBlablamar.DTOs
{
    // Una solicitud de plaza con los datos del pasajero
    public class SolicitudDto
    {
        public int IdSolicitud { get; set; }
        public int IdViaje { get; set; }
        public int IdPasajero { get; set; }
        public string NombrePasajero { get; set; } = string.Empty;
        public string? ImagenPasajero { get; set; }
        public string? Ubicacion { get; set; }
        public string? Mensaje { get; set; }
        public string Estado { get; set; } = string.Empty;     // PENDIENTE | ACEPTADA | RECHAZADA | CANCELADA
        public DateTime FechaSolicitud { get; set; }
        public DateTime? FechaRespuesta { get; set; }
    }
}
