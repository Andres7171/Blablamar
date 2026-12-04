namespace ApiBlablamar.DTOs;

// Respuesta de GET /api/Usuarios/Perfil de la API del profe
public class PerfilTajamarDto
{
    public UsuarioTajamarDto? Usuario { get; set; }
}

public class UsuarioTajamarDto
{
    public int IdUsuario { get; set; }
    public string? Nombre { get; set; }
    public string? Apellidos { get; set; }
    public string? Email { get; set; }
    public string? Imagen { get; set; }
    public int IdRole { get; set; }
    public string? Role { get; set; }
    public int IdCurso { get; set; }
    public string? Curso { get; set; }
    public int IdCursoUsuario { get; set; }
}