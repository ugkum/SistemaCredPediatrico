namespace SistemaCredPediatrico.Respositories.Abstract;

public interface ICredMaterializadoService
{
    Task RefrescarPacienteAsync(int idPaciente);
    Task RefrescarPacientesAsync(IReadOnlyList<int> idsPaciente);
    Task RefrescarAlcanceAsync(int? idIpress, int? idMicrored, int? idRed);
    Task RefrescarTodosAsync();
    Task RefrescarResumenMensualAsync(int anio, int mes, int? idIpress, int? idMicrored, int? idRed);
    Task<int> RefrescarMaterializacionPendienteAsync(int lote = 250, CancellationToken cancellationToken = default);
}
