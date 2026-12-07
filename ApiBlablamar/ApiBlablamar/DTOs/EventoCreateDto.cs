using System.ComponentModel.DataAnnotations;

namespace ApiBlablamar.DTOs
{
    public class EventoCreateDto
    {
        [Required, StringLength(150)]
        public string Nombre { get; set; } = string.Empty;

        [Required]
        public string Descripcion { get; set; } = string.Empty;

        [Required]
        public DateTime FechaHora { get; set; }

        [Required, StringLength(150)]
        public string Lugar { get; set; } = string.Empty;

        [Required, StringLength(250)]
        public string Direccion { get; set; } = string.Empty;

        [StringLength(600)]
        public string? Imagen { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "El aforo debe ser mayor que 0")]
        public int? Aforo { get; set; }     // null = sin límite
    }
}