namespace ApiBlablamar.DTOs
{
    public class ViajeDto
    {
        public int IdViaje { get; set; }
        public int IdEvento { get; set; }
        public string NombreEvento { get; set; } = string.Empty;

        public int IdConductor { get; set; }
        public string NombreConductor { get; set; } = string.Empty;
        public string? ImagenConductor { get; set; }

        public DateTime FechaHoraSalida { get; set; }
        public DateTime? FechaHoraLlegadaEstimada { get; set; }
        public byte PlazasTotales { get; set; }
        public int PlazasDisponibles { get; set; }          // calculada en VW_VIAJES

        public string PuntoSalida { get; set; } = string.Empty;
        public string? PuntoRecogida { get; set; }          // null = se recoge en la salida
        public string PuntoLlegada { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public decimal? Precio { get; set; }                // null = gratis

        public string Estado { get; set; } = string.Empty;
        public string EstadoReal { get; set; } = string.Empty;   // calculado en VW_VIAJES

        public List<CaracteristicaDto> Caracteristicas { get; set; } = new();
    }
}
