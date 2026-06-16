namespace SistemaCredPediatrico.Services.Email;

public interface IVerificationCodeService
{
    string Generar(string userId, string proposito);
    bool Validar(string userId, string proposito, string codigo);
    void Eliminar(string userId, string proposito);
}
