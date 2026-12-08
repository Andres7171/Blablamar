namespace ApiBlablamar.DTOs
{
    // Respuesta de GET /api/eventos/mios: dos listas en una sola petición
    public class MisEventosDto
    {
        public List<EventoDto> Creados { get; set; } = new();   // eventos que he creado
        public List<EventoDto> Asisto { get; set; } = new();    // eventos a los que estoy apuntado
    }
}
