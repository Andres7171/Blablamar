namespace ApiBlablamar.DTOs;

public class UsuarioActualDto
{
    public int IdCursosUsuarios { get; set; }
    public int IdUsuario { get; set; }
    public string? Nombre { get; set; }
    public string? Apellidos { get; set; }
    public string? Email { get; set; }
    public string? Imagen { get; set; }
}