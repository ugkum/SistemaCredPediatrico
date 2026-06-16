using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Services;

public class ControlIntegradoService : IControlIntegradoService
{
    private readonly DatabaseContext _context;
    // ── Grupos CRED — NTS 238-2025 completa ──────────────
    private static readonly List<GrupoCred> GRUPOS = new()
    {
        // RN: días 3, 10, 17
        new("Recién Nacido",   3,    30,   3, new[]{7, 7}),
        // < 1 año: 1M,2M,3M,4M,6M,7M,9M → 7 controles
        new("Menor 1 año",     30,   365,  7, new[]{30,30,30,60,30,60}),
        // 1 año: 12M,15M,18M,21M → 4 controles trimestrales
        new("1 año",           365,  730,  4, new[]{90,90,90}),
        // 2-4 años: 2 controles semestrales por año
        new("2 años",          730,  1095, 2, new[]{180}),
        new("3 años",          1095, 1460, 2, new[]{180}),
        new("4 años",          1460, 1825, 2, new[]{180}),
        // 5-11 años: 1 control anual
        new("5 años",          1825, 2190, 1, new int[]{}),
        new("6 años",          2190, 2555, 1, new int[]{}),
        new("7 años",          2555, 2920, 1, new int[]{}),
        new("8 años",          2920, 3285, 1, new int[]{}),
        new("9 años",          3285, 3650, 1, new int[]{}),
        new("10 años",         3650, 4015, 1, new int[]{}),
        new("11 años",         4015, 4380, 1, new int[]{}),
    };

    // ── TABLA MAESTRA — normativa NTS 213-2024 ────────────
    // Cada entrada: (edadMeses, tocaHb, tocaSuple, tocaVitA, tipoSuple, numSuple)

    private static readonly List<ReglaMes> REGLAS_NORMAL = new()
{
    // Suplementación preventiva niño normal: 4M al 11M + 1año
    // COQUITO: 4M(1), 5M(2), 6M(3→Hb+VitA), 7M(4), 8M(5), 9M(6→Hb)
    //          10M(7), 11M(8), 12M(Hb+VitA200K)
    new(4,  false, true,  false, "POLIMALTOSADO", 1),
    new(5,  false, true,  false, "POLIMALTOSADO", 2),
    new(6,  true,  true,  true,  "POLIMALTOSADO", 3),  // Hb + VitA 100K
    new(7,  false, true,  false, "POLIMALTOSADO", 4),
    new(8,  false, true,  false, "POLIMALTOSADO", 5),
    new(9,  true,  true,  false, "POLIMALTOSADO", 6),  // Hb
    new(10, false, true,  false, "POLIMALTOSADO", 7),
    new(11, false, true,  false, "POLIMALTOSADO", 8),
    new(12, true,  false, true,  null,            0),  // Hb + VitA 200K
};

    private static readonly List<ReglaMes> REGLAS_PREMATURO = new()
{
    // Prematuro/bajo peso: desde 1M cada mes hasta 12M
    new(1,  true,  true,  false, "POLIMALTOSADO", 1),  // Hb
    new(2,  false, true,  false, "POLIMALTOSADO", 2),
    new(3,  false, true,  false, "POLIMALTOSADO", 3),
    new(4,  true,  true,  false, "POLIMALTOSADO", 4),  // Hb
    new(5,  false, true,  false, "POLIMALTOSADO", 5),
    new(6,  true,  true,  true,  "POLIMALTOSADO", 6),  // Hb + VitA 100K
    new(7,  false, true,  false, "POLIMALTOSADO", 7),
    new(8,  false, true,  false, "POLIMALTOSADO", 8),
    new(9,  true,  true,  false, "POLIMALTOSADO", 9),  // Hb
    new(10, false, true,  false, "POLIMALTOSADO", 10),
    new(11, false, true,  false, "POLIMALTOSADO", 11),
    new(12, true,  false, true,  null,            0),  // Hb + VitA 200K
};

    private static readonly List<ReglaMes> REGLAS_TRATAMIENTO_ANEMIA = new()
{
    // Tratamiento anemia detectada en 6M — NTS 213-2024
    // Polimaltosado 6M→11M (con Hb cada mes), luego Sulfato Ferroso 1año→1año6M
    new(6,  true,  true,  true,  "POLIMALTOSADO",   1),
    new(7,  true,  true,  false, "POLIMALTOSADO",   2),
    new(8,  true,  true,  false, "POLIMALTOSADO",   3),
    new(9,  true,  true,  false, "POLIMALTOSADO",   4),
    new(10, false, true,  false, "POLIMALTOSADO",   5),
    new(11, false, true,  false, "POLIMALTOSADO",   6),
    new(12, true,  true,  true,  "SULFATO_FERROSO",  1), // Hb + VitA 200K
    new(13, false, true,  false, "SULFATO_FERROSO",  2),
    new(14, false, true,  false, "SULFATO_FERROSO",  3),
    new(15, true,  true,  false, "SULFATO_FERROSO",  4), // Hb control 3er mes
    new(16, false, true,  false, "SULFATO_FERROSO",  5),
    new(17, false, true,  false, "SULFATO_FERROSO",  6),
    new(18, true,  false, true,  null,               0), // Hb final + VitA 200K
};
    public ControlIntegradoService(DatabaseContext context)
    {
        _context = context;

    }

    // ── GENERAR PROGRAMACIÓN COMPLETA ────────────────────
    public async Task<List<ProgramacionControl>> GenerarProgramacionCompletaAsync(int idPaciente)
    {
        var paciente = await _context.Pacientes
            .Include(p => p.ControlIntegradoList)
            .FirstOrDefaultAsync(p => p.IdPaciente == idPaciente);

        if (paciente == null) return new();
        return GenerarProgramacionInterna(paciente, paciente.ControlIntegradoList.ToList());
    }

    public List<ProgramacionControl> GenerarProgramacionEnMemoria(
        Paciente paciente, IReadOnlyList<ControlIntegrado> realizados) =>
        GenerarProgramacionInterna(paciente, realizados.ToList());

    public async Task<List<CalendarioEventoVm>> ListarEventosCalendarioAsync(
        int? idIpress, int? idMicrored, int? idRed,
        DateTime inicio, DateTime fin)
    {
        const int maxEventos = 3000;

        var inicioDate = inicio.Date;
        var finDate = fin.Date.AddDays(-1);
        if (finDate < inicioDate)
            finDate = inicioDate;

        var query = _context.CredAlertasPaciente
            .AsNoTracking()
            .Where(a => a.FechaProgramada >= inicioDate && a.FechaProgramada <= finDate);

        if (idIpress.HasValue)
            query = query.Where(a => a.IdIpress == idIpress);
        else if (idMicrored.HasValue)
            query = query.Where(a => a.IdMicrored == idMicrored);
        else if (idRed.HasValue)
            query = query.Where(a => a.IdRed == idRed);

        var hoy = DateTime.Today;
        var filas = await query
            .OrderBy(a => a.FechaProgramada)
            .Take(maxEventos)
            .Select(a => new CalendarioAlertaRow
            {
                IdPaciente = a.IdPaciente,
                FechaProgramada = a.FechaProgramada,
                GrupoEdad = a.GrupoEdad,
                NumeroControl = a.NumeroControl,
                Realizado = a.Realizado,
                TocaHemoglobina = a.TocaHemoglobina,
                TocaSuplementacion = a.TocaSuplementacion,
                TocaVitaminaA = a.TocaVitaminaA,
                TocaTamizajeEDI = a.TocaTamizajeEDI,
                Nombres = a.Paciente != null ? a.Paciente.Nombres : "",
                Apellidos = a.Paciente != null ? a.Paciente.Apellidos : "",
                Dni = a.Paciente != null ? a.Paciente.Dni : null
            })
            .ToListAsync();

        return filas.Select(a => MapAlertaACalendario(a, hoy)).ToList();
    }

    private sealed class CalendarioAlertaRow
    {
        public int IdPaciente { get; init; }
        public DateTime FechaProgramada { get; init; }
        public string GrupoEdad { get; init; } = "";
        public int NumeroControl { get; init; }
        public bool Realizado { get; init; }
        public bool TocaHemoglobina { get; init; }
        public bool TocaSuplementacion { get; init; }
        public bool TocaVitaminaA { get; init; }
        public bool TocaTamizajeEDI { get; init; }
        public string? Nombres { get; init; }
        public string? Apellidos { get; init; }
        public string? Dni { get; init; }
    }

    private static CalendarioEventoVm MapAlertaACalendario(CalendarioAlertaRow a, DateTime hoy)
    {
        var esVencido = !a.Realizado && a.FechaProgramada < hoy;
        var esProximo = !a.Realizado && a.FechaProgramada >= hoy && a.FechaProgramada <= hoy.AddDays(30);

        var color = a.Realizado ? "#1cc88a" :
                    esVencido ? "#e74a3b" :
                    esProximo ? "#f6c23e" : "#4e73df";

        var extras = new List<string>();
        if (a.TocaHemoglobina) extras.Add("🩸Hb");
        if (a.TocaSuplementacion) extras.Add("💊Suple");
        if (a.TocaVitaminaA) extras.Add("🟡VitA");
        if (a.TocaTamizajeEDI) extras.Add("🧠EDI");

        var estado = a.Realizado ? "✓ Realizado" :
                     esVencido ? "⚠ Vencido" :
                     esProximo ? "Próximo" : "Pendiente";

        var primerNombre = (a.Nombres ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
        return new CalendarioEventoVm
        {
            Id = $"{a.IdPaciente}-{a.NumeroControl}-{a.GrupoEdad}",
            Title = $"{primerNombre} — Control {a.NumeroControl}",
            Start = a.FechaProgramada,
            Color = color,
            IdPaciente = a.IdPaciente,
            NombreCompleto = $"{a.Nombres} {a.Apellidos}".Trim(),
            Dni = a.Dni,
            Grupo = a.GrupoEdad,
            NumeroControl = a.NumeroControl,
            Estado = estado,
            Extras = string.Join(" · ", extras),
            Realizado = a.Realizado
        };
    }

    private async Task<List<CalendarioEventoVm>> ListarEventosCalendarioComputadoAsync(
        int? idIpress, int? idMicrored, int? idRed,
        DateTime inicioDate, DateTime finDate, int maxEventos)
    {
        const int maxDiasCred = 4015;
        var fechaNacMin = inicioDate.AddDays(-maxDiasCred);
        var fechaNacMax = finDate;

        var pacientesQuery = _context.Pacientes.AsNoTracking().AsQueryable();

        if (idIpress.HasValue)
            pacientesQuery = pacientesQuery.Where(p => p.IdIpress == idIpress);
        else if (idMicrored.HasValue)
            pacientesQuery = pacientesQuery.Where(p =>
                p.Ipress != null && p.Ipress.IdMicrored == idMicrored);
        else if (idRed.HasValue)
            pacientesQuery = pacientesQuery.Where(p =>
                p.Ipress != null && p.Ipress.Microred != null && p.Ipress.Microred.IdRed == idRed);

        pacientesQuery = pacientesQuery.Where(p =>
            p.FechaNacimiento >= fechaNacMin && p.FechaNacimiento <= fechaNacMax);

        var pacientes = await pacientesQuery.ToListAsync();
        if (pacientes.Count == 0) return new();

        var ids = pacientes.Select(p => p.IdPaciente).ToList();
        var controles = await _context.ControlIntegrados
            .AsNoTracking()
            .Where(c => ids.Contains(c.IdPaciente))
            .ToListAsync();

        var controlesPorPaciente = controles
            .GroupBy(c => c.IdPaciente)
            .ToDictionary(g => g.Key, g => g.ToList());

        var eventos = new List<CalendarioEventoVm>();

        foreach (var pac in pacientes)
        {
            controlesPorPaciente.TryGetValue(pac.IdPaciente, out var realizados);
            realizados ??= new List<ControlIntegrado>();

            foreach (var ctrl in GenerarProgramacionInterna(pac, realizados))
            {
                var fecha = ctrl.FechaProgramada.Date;
                if (fecha < inicioDate || fecha > finDate) continue;

                var color = ctrl.EsRealizado ? "#1cc88a" :
                            ctrl.EsVencido ? "#e74a3b" :
                            ctrl.EsProximo ? "#f6c23e" : "#4e73df";

                var extras = new List<string>();
                if (ctrl.TocaHemoglobina) extras.Add("🩸Hb");
                if (ctrl.TocaSuplementacion) extras.Add("💊Suple");
                if (ctrl.TocaVitaminaA) extras.Add("🟡VitA");
                if (ctrl.TocaTamizajeEDI) extras.Add("🧠EDI");

                eventos.Add(new CalendarioEventoVm
                {
                    Id = $"{pac.IdPaciente}-{ctrl.NumeroControl}-{ctrl.GrupoEdad}",
                    Title = $"{pac.Nombres?.Split(' ')[0]} — Control {ctrl.NumeroControl}",
                    Start = fecha,
                    Color = color,
                    IdPaciente = pac.IdPaciente,
                    NombreCompleto = $"{pac.Nombres} {pac.Apellidos}".Trim(),
                    Dni = pac.Dni,
                    Grupo = ctrl.GrupoEdad,
                    NumeroControl = ctrl.NumeroControl,
                    Estado = ctrl.EstadoTexto,
                    Extras = string.Join(" · ", extras),
                    Realizado = ctrl.EsRealizado
                });

                if (eventos.Count >= maxEventos)
                    return eventos;
            }
        }

        return eventos;
    }

    private List<ProgramacionControl> GenerarProgramacionInterna(
        Paciente paciente, List<ControlIntegrado> realizados)
    {
        var hoy = DateTime.Today;
        var fechaNac = paciente.FechaNacimiento;
        var edadDiasHoy = (int)(hoy - fechaNac).TotalDays;
        var resultado = new List<ProgramacionControl>();

        // ── Detectar si tiene anemia (último control con Hb) ──
        var tieneAnemia = realizados
            .Where(c => c.SeveridadAnemia != null &&
                        c.SeveridadAnemia != "Normal" &&
                        c.SeveridadAnemia != "N/A")
            .OrderByDescending(c => c.FechaControl)
            .Any();

        var tipoProtocolo = tieneAnemia ? "TRATAMIENTO" :
                            paciente.Prematuro ? "PREMATURO" : "PREVENTIVO";

        // ── BLOQUE 1: Controles CRED ──────────────────────────
        foreach (var grupo in GRUPOS)
        {
            if (edadDiasHoy < grupo.Hito && resultado.Count > 0) break;

            for (int i = 0; i < grupo.N; i++)
            {
                var diasCtrl = grupo.Hito + grupo.Iv.Take(i).Sum();
                var fechaCtrl = fechaNac.AddDays(diasCtrl);
                var edadMeses = diasCtrl / 30;
                var numControl = i + 1;

                var regla = ObtenerRegla(edadMeses, paciente.Prematuro, tipoProtocolo);

                var realizado = realizados.FirstOrDefault(c =>
                    c.GrupoEdad == grupo.Nombre &&
                    c.NumeroControl == numControl);

                resultado.Add(new ProgramacionControl
                {
                    NumeroControl = numControl,
                    GrupoEdad = grupo.Nombre,
                    EdadDiasEsperada = diasCtrl,
                    EdadTexto = FormatearEdad(diasCtrl),
                    FechaProgramada = fechaCtrl,
                    EsRealizado = realizado != null,
                    IdControlRealizado = realizado?.IdControl,
                    ControlRealizado = realizado,
                    TipoProgramacion = "CRED",

                    // Lo que corresponde según normativa
                    TocaHemoglobina = regla?.TocaHb ?? false,
                    TocaSuplementacion = regla?.TocaSuple ?? false,
                    TocaVitaminaA = regla?.TocaVitA ?? false,
                    TocaTamizajeEDI = CorrespondeTamizajeEDI(edadMeses),
                    TipoSuplemento = regla?.TipoSuple,
                    NumeroSuplemento = regla?.NumSuple > 0 ? regla.NumSuple : null,
                    VacunasCorresponden = ObtenerVacunas(edadMeses),
                });
            }
        }

        // ── BLOQUE 2: Eventos suplementación SIN control CRED ─
        // Meses que tienen suplemento pero NO tienen control CRED
        var mesesConCred = resultado.Select(r => r.EdadDiasEsperada / 30).ToHashSet();

        var reglasActivas = tipoProtocolo == "TRATAMIENTO" ? REGLAS_TRATAMIENTO_ANEMIA :
                            paciente.Prematuro ? REGLAS_PREMATURO :
                                                             REGLAS_NORMAL;

        foreach (var regla in reglasActivas.Where(r => r.TocaSuple))
        {
            // Si ese mes ya tiene un control CRED no lo duplicamos
            if (mesesConCred.Contains(regla.EdadMeses)) continue;

            var diasSuple = regla.EdadMeses * 30;
            var fechaSuple = fechaNac.AddDays(diasSuple);

            // Buscar si ya fue registrado como suplemento
            var realizadoSuple = realizados.FirstOrDefault(c =>
                c.EdadMeses == regla.EdadMeses &&
                c.SuplementoEntregado);

            resultado.Add(new ProgramacionControl
            {
                NumeroControl = regla.NumSuple,
                GrupoEdad = $"Suplemento {regla.TipoSuple}",
                EdadDiasEsperada = diasSuple,
                EdadTexto = FormatearEdad(diasSuple),
                FechaProgramada = fechaSuple,
                EsRealizado = realizadoSuple != null,
                IdControlRealizado = realizadoSuple?.IdControl,
                TipoProgramacion = "SUPLEMENTO",
                TocaHemoglobina = regla.TocaHb,
                TocaSuplementacion = true,
                TocaVitaminaA = regla.TocaVitA,
                TipoSuplemento = regla.TipoSuple,
                NumeroSuplemento = regla.NumSuple,
            });
        }

        return resultado.OrderBy(r => r.FechaProgramada).ToList();
    }

    public async Task<ProgramacionControl?> ObtenerProximoControlAsync(int idPaciente)
    {
        var programacion = await GenerarProgramacionCompletaAsync(idPaciente);
        return programacion.FirstOrDefault(c => !c.EsRealizado);
    }

    // ── LISTAR CONTROLES REALIZADOS ───────────────────────
    public async Task<List<ControlIntegrado>> ListarPorPacienteAsync(int idPaciente)
    {
        return await _context.ControlIntegrados
            .Where(c => c.IdPaciente == idPaciente)
            .OrderByDescending(c => c.FechaControl)
            .ToListAsync();
    }

    public async Task<ControlIntegrado?> ObtenerPorIdAsync(int id)
    {
        return await _context.ControlIntegrados
            .Include(c => c.Paciente!)
                .ThenInclude(p => p.TipoDocumento)
            .FirstOrDefaultAsync(c => c.IdControl == id);
    }

    // ── PREPARAR CONTROL (pre-llenar datos) ──────────────
    public async Task<ControlIntegrado> PrepararControlAsync(
    int idPaciente, int numeroControl, string? grupoEdad = null)
    {
        var paciente = await _context.Pacientes
            .FirstOrDefaultAsync(p => p.IdPaciente == idPaciente);
        if (paciente == null) throw new Exception("Paciente no encontrado");

        var fechaNac = ObtenerFechaCorregida(paciente);
        var hoy = DateTime.Today;

        // Buscar el grupo específico del timeline
        GrupoCred? grupo;
        int edadDiasControl;

        if (!string.IsNullOrEmpty(grupoEdad))
        {
            // Usar el grupo exacto del timeline
            grupo = GRUPOS.FirstOrDefault(g => g.Nombre == grupoEdad);
            if (grupo != null)
            {
                // Calcular la edad exacta de ESE control
                edadDiasControl = grupo.Hito + grupo.Iv.Take(numeroControl - 1).Sum();
            }
            else
            {
                edadDiasControl = (int)(hoy - fechaNac).TotalDays;
            }
        }
        else
        {
            edadDiasControl = (int)(hoy - fechaNac).TotalDays;
            grupo = ObtenerGrupo(edadDiasControl);
        }

        var edadMeses = edadDiasControl / 30;
        var fechaControl = fechaNac.AddDays(edadDiasControl);

        return new ControlIntegrado
        {
            IdPaciente = idPaciente,
            Paciente = paciente,
            FechaControl = fechaControl, // fecha real del control
            NumeroControl = numeroControl,
            GrupoEdad = grupo?.Nombre ?? grupoEdad ?? "Sin grupo",
            EdadDias = edadDiasControl,
            EdadMeses = edadMeses,
            AltitudMsnm = 154,
            RequiereHemoglobina = CorrespondeHemoglobina(edadMeses, paciente.Prematuro, numeroControl),
            RequiereSuplementacion = CorrespondeSuplementacion(edadMeses, paciente.Prematuro),
            RequiereVitaminaA = CorrespondeVitaminaA(edadMeses),
            TipoSuplemento = ObtenerTipoSuplemento(edadMeses, paciente.Prematuro),
            TipoProtocolo = paciente.Prematuro ? "PREMATURO" : "PREVENTIVO",
            DosisVitaminaA = CoquitoVitaminaCatalog.LabEsperadoCoquito(edadMeses),
            VacunasCorresponden = ObtenerVacunas(edadMeses),
            FechaProximoControl = CalcularFechaProximoControl(
                fechaNac, edadDiasControl, numeroControl, grupo),
        };
    }
    // ── REGISTRAR CONTROL ─────────────────────────────────
    public async Task<bool> RegistrarAsync(ControlIntegrado control)
    {
        try
        {
            var paciente = await _context.Pacientes.FindAsync(control.IdPaciente);
            if (paciente == null) return false;

            // Calcular indicadores nutricionales
            control = CalcularIndicadores(control, paciente);

            // Calcular hemoglobina ajustada si se ingresó
            if (control.Hemoglobina.HasValue && control.AltitudMsnm.HasValue)
            {
                // Fórmula Dirren/MINSA — sin depender de servicio externo
                var altitud = control.AltitudMsnm.Value;
                decimal hbAjustada;
                if (altitud < 1000)
                {
                    hbAjustada = control.Hemoglobina.Value;
                }
                else
                {
                    double a = altitud / 1000.0;
                    double factor = -0.032 * a + 0.022 * a * a;
                    hbAjustada = Math.Round(
                        control.Hemoglobina.Value - (decimal)factor, 1);
                }
                control.HemoglobinaAjustada = hbAjustada;

                // Diagnóstico anemia según edad y sexo
                var edadMeses = control.EdadMeses;
                decimal umbral = edadMeses switch
                {
                    >= 6 and <= 59 => 11.0m,
                    >= 60 and <= 131 => 11.5m,
                    >= 132 => 12.0m,
                    _ => 11.0m
                };

                if (hbAjustada >= umbral)
                {
                    control.DiagnosticoAnemia = "Sin anemia";
                    control.SeveridadAnemia = "Normal";
                }
                else if (hbAjustada >= umbral - 2.0m)
                {
                    control.DiagnosticoAnemia = "Anemia leve";
                    control.SeveridadAnemia = "Leve";
                    control.TipoProtocolo = "TRATAMIENTO";
                }
                else if (hbAjustada >= 7.0m)
                {
                    control.DiagnosticoAnemia = "Anemia moderada";
                    control.SeveridadAnemia = "Moderada";
                    control.TipoProtocolo = "TRATAMIENTO";
                }
                else
                {
                    control.DiagnosticoAnemia = "Anemia severa";
                    control.SeveridadAnemia = "Severa";
                    control.TipoProtocolo = "TRATAMIENTO";
                }
            }

            if (control.VitaminaAEntregada)
            {
                control.DosisVitaminaA =
                    CoquitoVitaminaCatalog.EtiquetaPresentacion(control.DosisVitaminaA, control.EdadMeses)
                    ?? CoquitoVitaminaCatalog.LabEsperadoCoquito(control.EdadMeses);
            }
            else
                control.DosisVitaminaA = null;

            _context.ControlIntegrados.Add(control);
            await _context.SaveChangesAsync();
            return true;
        }
        catch { return false; }
    }

    public async Task<bool> EliminarAsync(int id)
    {
        try
        {
            var c = await _context.ControlIntegrados.FindAsync(id);
            if (c == null) return false;
            _context.ControlIntegrados.Remove(c);
            await _context.SaveChangesAsync();
            return true;
        }
        catch { return false; }
    }

    // ── CÁLCULO DE INDICADORES NUTRICIONALES ─────────────
    public ControlIntegrado CalcularIndicadores(ControlIntegrado c, Paciente p)
    {
        if (!c.Peso.HasValue || !c.Talla.HasValue) return c;

        // IMC
        var tallaM = c.Talla.Value / 100m;
        c.IMC = Math.Round(c.Peso.Value / (tallaM * tallaM), 2);

        // Clasificación nutricional según NTS 238-2025
        if (c.EdadMeses < 60) // < 5 años: usar P/T
        {
            c.DiagnosticoNutricional = c.IMC switch
            {
                // Aproximación simplificada — en producción usar tablas Z-score OMS
                > 18m => "Obesidad",
                > 17m => "Sobrepeso",
                > 14m => "Normal",
                > 12m => "Bajo peso / Emaciado",
                _ => "Bajo peso severo"
            };
        }
        else // 5-11 años: usar IMC/edad
        {
            c.DiagnosticoNutricional = c.IMC switch
            {
                > 25m => "Obesidad",
                > 22m => "Sobrepeso",
                > 14m => "Normal",
                > 12m => "Delgadez",
                _ => "Delgadez severa"
            };
        }
        return c;
    }

    // Tamizaje EDI según NTS 238-2025
    // En ControlIntegradoService.cs — cambiar private a public
    public bool CorrespondeTamizajeEDI(int edadMeses)
    {
        return edadMeses is 1 or 6 or 9 or 18 or 30 or 42 or 60;
    }

    public string? ObtenerVacunas(int edadMeses) => edadMeses switch
    {
        0 => "BCG, Hepatitis B",
        2 => "APO, Penta, Rotavirus, Neumococo",
        4 => "APO, Penta, Rotavirus, Neumococo",
        6 => "APO, Penta, Influenza",
        12 => "SPR, Varicela, Neumococo, Influenza",
        18 => "DPT, APO",
        _ => null
    };

    // ── HELPERS ───────────────────────────────────────────
    private GrupoCred? ObtenerGrupo(int edadDias) =>
        GRUPOS.FirstOrDefault(g => edadDias >= g.Hito && edadDias < g.Lim);

    private DateTime? CalcularFechaProximoControl(
        DateTime fechaNac, int edadDias, int numControl, GrupoCred? grupo)
    {
        if (grupo == null || numControl >= grupo.N) return null;
        var intervalo = grupo.Iv.Length > numControl - 1 ? grupo.Iv[numControl - 1] : 0;
        return intervalo > 0 ? fechaNac.AddDays(edadDias + intervalo) : null;
    }

    private string FormatearEdad(int dias)
    {
        if (dias < 30) return $"{dias} días";
        if (dias < 365) return $"{dias / 30} mes(es)";
        int a = dias / 365, m = (dias % 365) / 30;
        return m > 0 ? $"{a} año(s) {m} mes(es)" : $"{a} año(s)";
    }
    // ── MÉTODO PRINCIPAL — obtener regla por edad ─────────
    private ReglaMes? ObtenerRegla(int edadMeses, bool esPrematuro, string tipoProtocolo)
    {
        if (tipoProtocolo == "TRATAMIENTO")
            return REGLAS_TRATAMIENTO_ANEMIA.FirstOrDefault(r => r.EdadMeses == edadMeses);
        if (esPrematuro)
            return REGLAS_PREMATURO.FirstOrDefault(r => r.EdadMeses == edadMeses);
        return REGLAS_NORMAL.FirstOrDefault(r => r.EdadMeses == edadMeses);
    }

    public bool CorrespondeHemoglobina(int edadMeses, bool esPrematuro, int numControl)
    {
        // Usar tipoProtocolo PREVENTIVO por defecto aquí
        // el tratamiento se evalúa en GenerarProgramacion
        var regla = esPrematuro
            ? REGLAS_PREMATURO.FirstOrDefault(r => r.EdadMeses == edadMeses)
            : REGLAS_NORMAL.FirstOrDefault(r => r.EdadMeses == edadMeses);
        return regla?.TocaHb ?? false;
    }

    public bool CorrespondeSuplementacion(int edadMeses, bool esPrematuro)
    {
        var regla = esPrematuro
            ? REGLAS_PREMATURO.FirstOrDefault(r => r.EdadMeses == edadMeses)
            : REGLAS_NORMAL.FirstOrDefault(r => r.EdadMeses == edadMeses);
        return regla?.TocaSuple ?? false;
    }

    public bool CorrespondeVitaminaA(int edadMeses)
    {
        // VitA en meses: 6 (100K), 12, 18, 24, 30, 36, 42, 48, 54 (200K)
        return edadMeses is 6 or 12 or 18 or 24 or 30 or 36 or 42 or 48 or 54;
    }

    private string? ObtenerTipoSuplemento(int edadMeses, bool esPrematuro)
    {
        if (esPrematuro)
            return REGLAS_PREMATURO
                .FirstOrDefault(r => r.EdadMeses == edadMeses)?.TipoSuple;
        return REGLAS_NORMAL
            .FirstOrDefault(r => r.EdadMeses == edadMeses)?.TipoSuple;
    }
    private DateTime ObtenerFechaCorregida(Paciente p)
    {
        // ← Para desarrollo usar edad corregida
        var fecha = p.FechaNacimiento;
        if (p.Prematuro && p.SemanaGestacion.HasValue)
            fecha = fecha.AddDays((40 - p.SemanaGestacion.Value) * 7);
        return fecha;
    }

    private DateTime ObtenerFechaParaControles(Paciente p)
    {
        // ← Para controles CRED siempre fecha real de nacimiento
        return p.FechaNacimiento;
    }
}
// Al final del archivo, fuera de la clase ControlIntegradoService
public record GrupoCred(string Nombre, int Hito, int Lim, int N, int[] Iv);
public record ReglaMes(
    int EdadMeses,
    bool TocaHb,
    bool TocaSuple,
    bool TocaVitA,
    string? TipoSuple,
    int NumSuple);