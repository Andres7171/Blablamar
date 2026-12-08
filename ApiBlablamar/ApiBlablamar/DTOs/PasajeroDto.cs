namespace ApiBlablamar.DTOs
{
    // Pasajero aceptado de un viaje (sin ubicación ni mensaje: el detalle es público)
    public class PasajeroDto
    {
        public int IdPasajero { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Imagen { get; set; }
    }
}
