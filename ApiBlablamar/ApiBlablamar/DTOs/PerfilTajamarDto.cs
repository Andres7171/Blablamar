namespace ApiBlablamar.DTOs;

// Lo que nos devuelve la API del profe
public class PerfilTajamarDto
{
    public int IdUsuario { get; set; }
    public string? Nombre { get; set; }
    public string? Apellidos { get; set; }
    public string? Email { get; set; }
    public string? Imagen { get; set; }
}

// Lo que usaremos nosotros en el resto de la API
public class UsuarioActualDto
{
    public int IdCursosUsuarios { get; set; }
    public int IdUsuario { get; set; }
    public string? Nombre { get; set; }
    public string? Apellidos { get; set; }
    public string? Email { get; set; }
    public string? Imagen { get; set; }
}