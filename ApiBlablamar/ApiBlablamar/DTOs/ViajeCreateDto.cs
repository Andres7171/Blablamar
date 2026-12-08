using System.ComponentModel.DataAnnotations;

namespace ApiBlablamar.DTOs
{
    // Lo que envía el front al crear un viaje (el conductor sale del token)
    public class ViajeCreateDto
    {
        [Required]
        public DateTime FechaHoraSalida { get; set; }

        public DateTime? FechaHoraLlegadaEstimada { get; set; }     // opcional

        [Range(1, 8, ErrorMessage = "Las plazas deben estar entre 1 y 8")]
        public byte PlazasTotales { get; set; }

        [Required, StringLength(250)]
        public string PuntoSalida { get; set; } = string.Empty;

        [StringLength(250)]
        public string? PuntoRecogida { get; set; }                  // null = se recoge en la salida

        [Required, StringLength(250)]
        public string PuntoLlegada { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Descripcion { get; set; }

        [Range(0, 9999.99, ErrorMessage = "El precio no puede ser negativo")]
        public decimal? Precio { get; set; }                        // null = gratis

        public List<int> Caracteristicas { get; set; } = new();     // ids del catálogo
    }
}
