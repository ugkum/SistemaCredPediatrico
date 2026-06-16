using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Respositories.Abstract;

namespace SistemaCredPediatrico.Services;

public class TipoDocumentoService : ITipoDocumentoService
{
    private readonly DatabaseContext _context;

    public TipoDocumentoService(DatabaseContext context)
    {
        _context = context;
    }

    public async Task<List<TipoDocumento>> ListarAsync()
    {
        return await _context.TiposDocumento
            .OrderBy(t => t.IdTipoDocumento)
            .ToListAsync();
    }
}
