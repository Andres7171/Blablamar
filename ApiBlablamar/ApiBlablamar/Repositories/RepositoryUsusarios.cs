using ApiBlablamar.Data;
using Microsoft.EntityFrameworkCore;

namespace ApiBlablamar.Repositories;

public class RepositoryUsuarios
{
    private readonly BlaBlaMarContext _context;

    public RepositoryUsuarios(BlaBlaMarContext context)
    {
        _context = context;
    }

    public async Task<int?> FindIdCursosUsuariosAsync(int idUsuario)
    {
        return await _context.CursosUsuarios
            .Where(c => c.IdUsuario == idUsuario)
            .OrderByDescending(c => c.IdCursoUsuario)
            .Select(c => (int?)c.IdCursoUsuario)
            .FirstOrDefaultAsync();
    }
}