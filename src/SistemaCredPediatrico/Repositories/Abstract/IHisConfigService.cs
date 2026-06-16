using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Respositories.Abstract;

public interface IHisConfigService
{
    Task<List<HisMapeoItemViewModel>> ListarMapeoAsync(HisAlcance alcance);
    Task<List<Ipress>> ListarIpressAlcanceAsync(HisAlcance alcance);
    Task SincronizarEstablecimientosAsync();
    Task GuardarMapeoAsync(int idEstablecimientoHis, int? idIpress, HisAlcance alcance);
    Task<int> AutoMapearPorRenipressAsync(HisAlcance alcance);
    Task<(int Mapeados, int Pendientes, int EnNominal)> ResumenMapeoAsync(HisAlcance alcance);
}
