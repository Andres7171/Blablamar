using System.ComponentModel.DataAnnotations;

namespace ApiBlablamar.DTOs
{
    // Lo que envía el pasajero al pedir plaza (el pasajero sale del token)
    public class SolicitudCreateDto
    {
        [StringLength(250)]
        public string? Ubicacion { get; set; }      // dónde recogerle (opcional)

        [StringLength(300)]
        public string? Mensaje { get; set; }        // mensaje para el conductor (opcional)
    }
}
