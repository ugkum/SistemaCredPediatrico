using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Services;

public class HemoglobinaService : IHemoglobinaService
{
    private readonly DatabaseContext _context;

    public HemoglobinaService(DatabaseContext context)
    {
        _context = context;
    }

    // ── LISTAR POR PACIENTE ───────────────────────────────
    public async Task<List<Hemoglobina>> ListarPorPacienteAsync(int idPaciente)
    {
        return await _context.Hemoglobinas
            .Where(h => h.IdPaciente == idPaciente)
            .OrderByDescending(h => h.FechaEvaluacion)
            .ToListAsync();
    }

    public async Task<Hemoglobina?> ObtenerPorIdAsync(int id)
    {
        return await _context.Hemoglobinas
            .Include(h => h.Paciente)
            .FirstOrDefaultAsync(h => h.IdHemoglobina == id);
    }

    // ── REGISTRAR CON CÁLCULO AUTOMÁTICO ─────────────────
    public async Task<bool> RegistrarAsync(
        Hemoglobina hemo, int edadMeses, string sexo, bool esGestante)
    {
        try
        {
            // 1. Ajustar por altitud
            hemo.HbAjustada = AjustarPorAltitud(hemo.HbOriginal, hemo.Altitud);

            // 2. Diagnosticar automáticamente
            var (diagnostico, severidad, badge, tratamiento) =
                Diagnosticar(hemo.HbAjustada, edadMeses, sexo, esGestante);

            hemo.Diagnostico  = diagnostico;
            hemo.Severidad    = severidad;
            hemo.ColorBadge   = badge;
            hemo.Tratamiento  = tratamiento;

            _context.Hemoglobinas.Add(hemo);
            await _context.SaveChangesAsync();
            return true;
        }
        catch { return false; }
    }

    public async Task<bool> EliminarAsync(int id)
    {
        try
        {
            var hemo = await _context.Hemoglobinas.FindAsync(id);
            if (hemo == null) return false;
            _context.Hemoglobinas.Remove(hemo);
            await _context.SaveChangesAsync();
            return true;
        }
        catch { return false; }
    }

    // ── AJUSTE POR ALTITUD — Fórmula Dirren/MINSA ────────
    // Directiva Sanitaria 068-MINSA/2017
    public decimal AjustarPorAltitud(decimal hbOriginal, int altitudMsnm)
    {
        if (altitudMsnm < 1000) return hbOriginal; // sin ajuste

        double a = altitudMsnm / 1000.0;
        double factor = -0.032 * a + 0.022 * a * a; // fórmula Dirren
        return Math.Round(hbOriginal - (decimal)factor, 1);
    }

    // ── DIAGNÓSTICO — Tabla MINSA correcta ───────────────
    public (string diagnostico, string severidad, string badge, string tratamiento)
        Diagnosticar(decimal hbAjustada, int edadMeses, string sexo, bool esGestante)
    {
        decimal umbralNormal;

        // Umbral normal según grupo — Directiva MINSA 2017
        if (edadMeses < 6)
            return ("No aplica evaluación de anemia < 6 meses", "N/A", "secondary", "Control pediátrico");

        if (edadMeses >= 6 && edadMeses <= 59)        // 6 meses a 4 años
            umbralNormal = 11.0m;
        else if (edadMeses >= 60 && edadMeses <= 131) // 5 a 10 años
            umbralNormal = 11.5m;
        else if (edadMeses >= 132 && edadMeses <= 167) // 11 a 13 años
            umbralNormal = 12.0m;
        else if (esGestante)
            umbralNormal = 11.0m;
        else if (sexo == "F")  // mujeres >= 14 años
            umbralNormal = 12.0m;
        else                   // varones >= 14 años
            umbralNormal = 13.0m;

        // Sin anemia
        if (hbAjustada >= umbralNormal)
            return ("Sin anemia", "Normal", "success",
                    "Continuar con alimentación balanceada y controles periódicos.");

        // Con anemia — clasificar severidad
        if (hbAjustada >= umbralNormal - 2.0m)
            return ("Anemia leve", "Leve", "warning",
                    "Suplementación con hierro oral. Control en 3 meses.");

        if (hbAjustada >= 7.0m)
            return ("Anemia moderada", "Moderada", "orange",
                    "Suplementación con hierro oral intensiva. Referir a médico. Control en 1 mes.");

        return ("Anemia severa", "Severa", "danger",
                "REFERENCIA URGENTE al médico. Evaluación hospitalaria inmediata.");
    }
}