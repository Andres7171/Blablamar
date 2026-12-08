namespace ApiBlablamar.DTOs
{
    // Una notificación de la campanita, con el texto ya redactado por el back
    public class NotificacionDto
    {
        public int IdNotificacion { get; set; }
        public string Tipo { get; set; } = string.Empty;
        public string Mensaje { get; set; } = string.Empty;   // texto listo para mostrar
        public bool Leida { get; set; }
        public DateTime Fecha { get; set; }

        // Para enlazar desde el front
        public int? IdEvento { get; set; }
        public string? NombreEvento { get; set; }
        public int? IdViaje { get; set; }
        public int? IdSolicitud { get; set; }
        public string? NombrePasajero { get; set; }            // solo en SOLICITUD_NUEVA / SOLICITUD_CANCELADA
    }
}
