using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Respositories.Abstract;

public interface ICredRegistroDiarioService
{
    Task<PaginacionResultado<RegistroDiarioFilaVm>> ListarFilasPaginadoAsync(
        string? grupoEdad,
        int? filtroAnio,
        int? filtroMes,
        int? filtroDia,
        int? idIpress,
        int? idMicrored,
        int? idRed,
        string? buscar,
        int pagina,
        int tamanoPagina);

    Task<List<RegistroDiarioFilaVm>> ListarFilasAsync(
        string? grupoEdad,
        int? filtroAnio,
        int? filtroMes,
        int? filtroDia,
        int? idIpress,
        int? idMicrored,
        int? idRed,
        string? buscar = null);

    Task<int> ContarImportadosAsync(
        int? filtroAnio,
        int? filtroMes,
        int? filtroDia,
        int? idIpress,
        int? idMicrored,
        int? idRed,
        string? buscar = null);

    Task<Dictionary<string, int>> ContarFilasPorGrupoAsync(
        int? filtroAnio,
        int? filtroMes,
        int? filtroDia,
        int? idIpress,
        int? idMicrored,
        int? idRed,
        string? buscar = null);

    Task<byte[]> GenerarExcelRegistroDiarioAsync(
        int? filtroAnio,
        int? filtroMes,
        int? filtroDia,
        int? idIpress,
        int? idMicrored,
        int? idRed);
}
