using SistemaCredPediatrico.Models.Domain;

namespace SistemaCredPediatrico.Respositories.Abstract;

public interface ITipoDocumentoService
{
    Task<List<TipoDocumento>> ListarAsync();
}
