using SistemaCredPediatrico.Models.Domain;

namespace SistemaCredPediatrico.Services.Interfaces;

public interface IHemoglobinaService
{
    Task<List<Hemoglobina>> ListarPorPacienteAsync(int idPaciente);
    Task<Hemoglobina?> ObtenerPorIdAsync(int id);
    Task<bool> RegistrarAsync(Hemoglobina hemoglobina, int edadMeses, string sexo, bool esGestante);
    Task<bool> EliminarAsync(int id);

    // Lógica MINSA
    decimal AjustarPorAltitud(decimal hbOriginal, int altitudMsnm);
    (string diagnostico, string severidad, string badge, string tratamiento)
        Diagnosticar(decimal hbAjustada, int edadMeses, string sexo, bool esGestante);
}