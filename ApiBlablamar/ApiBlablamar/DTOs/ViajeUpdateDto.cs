using System.ComponentModel.DataAnnotations;

namespace ApiBlablamar.DTOs
{
    // Lo único editable de un viaje (cambios que no alteran el plan del pasajero).
    // Si cambia hora, puntos o precio, el conductor cancela y crea otro viaje.
    public class ViajeUpdateDto
    {
        [StringLength(500)]
        public string? Descripcion { get; set; }

        [Range(1, 8, ErrorMessage = "Las plazas deben estar entre 1 y 8")]
        public byte PlazasTotales { get; set; }                     // solo se pueden aumentar

        public List<int> Caracteristicas { get; set; } = new();     // reemplaza la lista completa
    }
}
