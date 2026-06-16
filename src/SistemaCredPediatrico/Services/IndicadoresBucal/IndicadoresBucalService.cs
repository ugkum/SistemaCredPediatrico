using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Services.Fed;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Services.IndicadoresBucal;

public interface IIndicadoresBucalService
{
    Task<IndicadoresBucalDashboardVm> ObtenerDashboardAsync(
        HisAlcance alcance,
        string rol,
        int anio,
        int? mes,
        int? filtroMicro,
        int? filtroIpress,
        string? agrupar);
}

public class IndicadoresBucalService : IIndicadoresBucalService
{
    private readonly DatabaseContext _context;
    private readonly IOrganizacionService _organizacion;
    private readonly IIndicadoresBucalMetaService _metas;

    public IndicadoresBucalService(
        DatabaseContext context,
        IOrganizacionService organizacion,
        IIndicadoresBucalMetaService metas)
    {
        _context = context;
        _organizacion = organizacion;
        _metas = metas;
    }

    public async Task<IndicadoresBucalDashboardVm> ObtenerDashboardAsync(
        HisAlcance alcance,
        string rol,
        int anio,
        int? mes,
        int? filtroMicro,
        int? filtroIpress,
        string? agrupar)
    {
        var (idRed, idMicrored, idIpress) = FedOrgHelper.ResolverFiltros(alcance, filtroMicro, filtroIpress);
        var estIds = await ObtenerEstablecimientosAlcanceAsync(idRed, idMicrored, idIpress, alcance.EsSuperAdmin);

        var vm = new IndicadoresBucalDashboardVm
        {
            Rol = rol,
            Anio = anio,
            Mes = mes,
            Agrupar = "panel",
            Subtitulo = ConstruirSubtitulo(anio, mes)
        };

        if (!alcance.EsSuperAdmin && estIds.Count == 0)
        {
            vm.Filtros = await CargarFiltrosAsync(alcance, rol, filtroMicro);
            return vm;
        }

        var rows = await CargarNominalAsync(anio, mes, estIds, alcance.EsSuperAdmin);
        var metas = await _metas.ObtenerMapaMetasAsync(anio, alcance.IdRed);
        vm.Graficos = ConstruirGraficos(rows, metas);
        vm.TieneMetasConfiguradas = metas.Count > 0;
        vm.Filtros = await CargarFiltrosAsync(alcance, rol, filtroMicro);
        return vm;
    }

    private static string ConstruirSubtitulo(int anio, int? mes)
    {
        if (mes is >= 1 and <= 12)
            return $"Año {anio} · {MesNombre(mes.Value)} · Odontología";
        return $"Año {anio} · Odontología";
    }

    private static string MesNombre(int mes) => mes switch
    {
        1 => "Enero", 2 => "Febrero", 3 => "Marzo", 4 => "Abril",
        5 => "Mayo", 6 => "Junio", 7 => "Julio", 8 => "Agosto",
        9 => "Septiembre", 10 => "Octubre", 11 => "Noviembre", 12 => "Diciembre",
        _ => mes.ToString()
    };

    private async Task<List<NominalBucalRow>> CargarNominalAsync(
        int anio, int? mes, HashSet<int> estIds, bool sinFiltroEst)
    {
        var query = _context.HisNominalStaging.AsNoTracking().Where(n => n.Anio == anio);
        if (mes.HasValue) query = query.Where(n => n.Mes == mes.Value);
        if (!sinFiltroEst) query = query.Where(n => estIds.Contains(n.IdEstablecimiento));

        query = query.Where(n =>
            n.CodigoItem.StartsWith("D0150") || n.CodigoItem.StartsWith("D1330")
            || n.CodigoItem.StartsWith("D1310") || n.CodigoItem.StartsWith("D1110")
            || n.CodigoItem.StartsWith("D1206") || n.CodigoItem.StartsWith("D1208")
            || n.CodigoItem.StartsWith("D1351") || n.CodigoItem.StartsWith("U510")
            || n.CodigoItem.StartsWith("Z3591") || n.CodigoItem.StartsWith("Z3592")
            || n.CodigoItem.StartsWith("Z3593")
            || n.CodigoItem.StartsWith("D2395") || n.CodigoItem.StartsWith("E2398")
            || n.CodigoItem.StartsWith("E2395") || n.CodigoItem.StartsWith("E2396")
            || n.CodigoItem.StartsWith("D2330") || n.CodigoItem.StartsWith("D2331")
            || n.CodigoItem.StartsWith("D2391") || n.CodigoItem.StartsWith("D2392")
            || n.CodigoItem.StartsWith("D7140") || n.CodigoItem.StartsWith("D7111")
            || n.CodigoItem.StartsWith("D7176") || n.CodigoItem.StartsWith("D4355")
            || n.CodigoItem.StartsWith("D4341") || n.CodigoItem.StartsWith("E1352"));

        var raw = await query
            .Select(n => new
            {
                n.Mes,
                n.IdEstablecimiento,
                n.IdCita,
                n.IdPacienteHis,
                n.CodigoItem,
                n.ValorLab,
                n.IdCorrelativo,
                n.TipoEdad,
                n.EdadReg
            })
            .ToListAsync();

        return raw.Select(n => new NominalBucalRow(
            n.Mes,
            n.IdEstablecimiento,
            n.IdCita,
            n.IdPacienteHis,
            n.CodigoItem.Trim(),
            n.ValorLab,
            n.IdCorrelativo,
            n.TipoEdad,
            n.EdadReg)).ToList();
    }

    private static List<IndicadoresBucalGraficoVm> ConstruirGraficos(
        List<NominalBucalRow> rows, IReadOnlyDictionary<string, int> metas)
    {
        var porCita = rows.GroupBy(r => r.IdCita).ToDictionary(g => g.Key, g => g.ToList());
        var pacientesGestante = rows
            .Where(r => HisSaludBucalHelper.EsCodigo(r.CodigoItem, "Z3591", "Z3592", "Z3593"))
            .Select(r => r.IdPacienteHis)
            .ToHashSet();
        var citasLabG = rows.Where(r => HisSaludBucalHelper.LabEs(r.ValorLab, "G"))
            .Select(r => r.IdCita).ToHashSet();

        var evalOralMenor11 = Contar(rows, r =>
            HisSaludBucalHelper.EsCodigo(r.CodigoItem, "D0150")
            && HisSaludBucalHelper.LabVacio(r.ValorLab)
            && HisSaludBucalHelper.EsMenor11(r.TipoEdad, r.EdadReg));

        return
        [
            GraficoPreventivoMenor11(rows, evalOralMenor11, metas),
            GraficoGestantes(rows, porCita, metas),
            GraficoRecuperativosMenor11(rows, metas),
            GraficoAdolescentes(rows, porCita, pacientesGestante, citasLabG, metas),
            GraficoRecuperativosTodos(rows, metas),
            GraficoAltaBasica(rows, metas)
        ];
    }

    private static IndicadoresBucalGraficoVm GraficoPreventivoMenor11(
        List<NominalBucalRow> rows, int evalOral, IReadOnlyDictionary<string, int> metas)
    {
        var g = new IndicadoresBucalGraficoVm
        {
            Id = "preventivo-menor11",
            Titulo = "Niños y niñas menores de 11 años que cumplen con el paquete preventivo estomatológico",
            Modo = "1ra2da"
        };

        var citasSellanteLab = rows
            .Where(r => HisSaludBucalHelper.EsCodigo(r.CodigoItem, "D1351") && TieneLabNumerico(r.ValorLab))
            .Select(r => r.IdCita)
            .ToHashSet();

        var flu2 = ContarLab(rows, "2", r => HisSaludBucalHelper.EsMenor11(r.TipoEdad, r.EdadReg)
            && HisSaludBucalHelper.EsCodigo(r.CodigoItem, "D1206", "D1208"));
        var as2 = ContarLab(rows, "2", r => HisSaludBucalHelper.EsMenor11(r.TipoEdad, r.EdadReg)
            && HisSaludBucalHelper.EsCodigo(r.CodigoItem, "D1310"));
        var hi2 = ContarLab(rows, "2", r => HisSaludBucalHelper.EsMenor11(r.TipoEdad, r.EdadReg)
            && HisSaludBucalHelper.EsCodigo(r.CodigoItem, "D1330"));
        var pr2 = ContarLab(rows, "2", r => HisSaludBucalHelper.EsMenor11(r.TipoEdad, r.EdadReg)
            && HisSaludBucalHelper.EsCodigo(r.CodigoItem, "D1110"));
        var sell = Contar(rows, r => HisSaludBucalHelper.EsMenor11(r.TipoEdad, r.EdadReg)
            && HisSaludBucalHelper.EsCodigo(r.CodigoItem, "D1351")
            && HisSaludBucalHelper.LabEs(r.ValorLab, "FIN")
            && r.IdCorrelativo == 2
            && citasSellanteLab.Contains(r.IdCita));

        g.Categorias =
        [
            CatBaseEval("preventivo-menor11", "fluor", "Aplicación flúor barniz", flu2, evalOral, metas),
            CatBaseEval("preventivo-menor11", "asesoria", "Asesoría nutricional", as2, evalOral, metas),
            CatBaseEval("preventivo-menor11", "eval-oral", "Evaluación oral completa", evalOral, evalOral, metas),
            CatBaseEval("preventivo-menor11", "higiene", "Instrucción higiene oral", hi2, evalOral, metas),
            CatBaseEval("preventivo-menor11", "profilaxis", "Profilaxis dental", pr2, evalOral, metas),
            CatBaseEval("preventivo-menor11", "sellantes", "Sellantes", sell, evalOral, metas)
        ];
        return g;
    }

    private static IndicadoresBucalGraficoVm GraficoGestantes(
        List<NominalBucalRow> rows, Dictionary<long, List<NominalBucalRow>> porCita,
        IReadOnlyDictionary<string, int> metas)
    {
        var g = new IndicadoresBucalGraficoVm
        {
            Id = "gestantes-odonto",
            Titulo = "Gestantes con atención odontológica",
            Modo = "1ra2da"
        };

        var primera = rows.Count(r =>
            HisSaludBucalHelper.EsCodigo(r.CodigoItem, "D0150")
            && HisSaludBucalHelper.LabEs(r.ValorLab, "G")
            && porCita.TryGetValue(r.IdCita, out var cita)
            && cita.Any(x => HisSaludBucalHelper.EsCodigo(x.CodigoItem, "D1330", "D1310", "D1110", "D1208")
                && x.IdCorrelativo == 1 && HisSaludBucalHelper.LabEs(x.ValorLab, "1")));

        var segunda = rows.Count(r =>
            HisSaludBucalHelper.EsCodigo(r.CodigoItem, "D1330")
            && HisSaludBucalHelper.LabEs(r.ValorLab, "G")
            && porCita.TryGetValue(r.IdCita, out var cita)
            && cita.Any(x => HisSaludBucalHelper.EsCodigo(x.CodigoItem, "D1310", "D1110", "D1208")
                && x.IdCorrelativo == 1 && HisSaludBucalHelper.LabEs(x.ValorLab, "2")));

        var pct = HisSaludBucalHelper.Pct(segunda, primera);
        g.Categorias =
        [
            CatGestante("fluor-g", "Aplicación flúor", primera, segunda, pct, metas),
            CatGestante("ases-g", "Asesoría nutricional", primera, segunda, pct, metas),
            CatGestante("eval-g", "Evaluación oral completa", primera, segunda, pct, metas),
            CatGestante("hig-g", "Instrucción higiene oral", primera, segunda, pct, metas),
            CatGestante("prof-g", "Profilaxis dental", primera, segunda, pct, metas)
        ];
        return g;
    }

    private static IndicadoresBucalGraficoVm GraficoRecuperativosMenor11(
        List<NominalBucalRow> rows, IReadOnlyDictionary<string, int> metas)
    {
        var ion = Contar(rows, r => HisSaludBucalHelper.EsMenor11(r.TipoEdad, r.EdadReg)
            && HisSaludBucalHelper.EsCodigo(r.CodigoItem, "E1352", "E2395", "E2396")
            && TieneLabNumerico(r.ValorLab));
        var res = Contar(rows, r => HisSaludBucalHelper.EsMenor11(r.TipoEdad, r.EdadReg)
            && HisSaludBucalHelper.EsCodigo(r.CodigoItem, "D2330", "D2331", "D2391", "D2392")
            && TieneLabNumerico(r.ValorLab));

        return new IndicadoresBucalGraficoVm
        {
            Id = "recuperativo-menor11",
            Titulo = "Procedimientos recuperativos menores de 11 años",
            Modo = "metaEjec",
            Categorias =
            [
                CatMetaEjec("recuperativo-menor11", "ion-m11", "Restauración ionómero", ion, metas),
                CatMetaEjec("recuperativo-menor11", "res-m11", "Restauración resina", res, metas)
            ]
        };
    }

    private static IndicadoresBucalGraficoVm GraficoAdolescentes(
        List<NominalBucalRow> rows,
        Dictionary<long, List<NominalBucalRow>> porCita,
        HashSet<long> pacientesGestante,
        HashSet<long> citasLabG,
        IReadOnlyDictionary<string, int> metas)
    {
        bool EsAdolOk(NominalBucalRow r) =>
            HisSaludBucalHelper.EsAdolescente12a17(r.TipoEdad, r.EdadReg)
            && !pacientesGestante.Contains(r.IdPacienteHis)
            && !citasLabG.Contains(r.IdCita);

        var eval = Contar(rows, r => EsAdolOk(r)
            && HisSaludBucalHelper.EsCodigo(r.CodigoItem, "D0150")
            && HisSaludBucalHelper.LabVacio(r.ValorLab));

        var flu2 = ContarLab(rows, "2", r => EsAdolOk(r) && HisSaludBucalHelper.EsCodigo(r.CodigoItem, "D1206", "D1208"));
        var as2 = ContarLab(rows, "2", r => EsAdolOk(r) && HisSaludBucalHelper.EsCodigo(r.CodigoItem, "D1310"));
        var hi2 = ContarLab(rows, "2", r => EsAdolOk(r) && HisSaludBucalHelper.EsCodigo(r.CodigoItem, "D1330"));
        var pr2 = ContarLab(rows, "2", r => EsAdolOk(r) && HisSaludBucalHelper.EsCodigo(r.CodigoItem, "D1110"));

        return new IndicadoresBucalGraficoVm
        {
            Id = "preventivo-adolescente",
            Titulo = "Adolecentes que cumplen con el paquete preventivo estomatológico",
            Modo = "1ra2da",
            Categorias =
            [
                CatBaseEval("preventivo-adolescente", "a-fluor", "Aplicación flúor", flu2, eval, metas),
                CatBaseEval("preventivo-adolescente", "a-ases", "Asesoría nutricional", as2, eval, metas),
                CatBaseEval("preventivo-adolescente", "a-eval", "Evaluación oral completa", eval, eval, metas),
                CatBaseEval("preventivo-adolescente", "a-hig", "Instrucción higiene oral", hi2, eval, metas),
                CatBaseEval("preventivo-adolescente", "a-prof", "Profilaxis dental", pr2, eval, metas)
            ]
        };
    }

    private static IndicadoresBucalGraficoVm GraficoRecuperativosTodos(
        List<NominalBucalRow> rows, IReadOnlyDictionary<string, int> metas)
    {
        var ion = Contar(rows, r => HisSaludBucalHelper.EsCodigo(r.CodigoItem, "D2395", "E2398", "E2395", "E2396")
            && TieneLabNumerico(r.ValorLab));
        var res = Contar(rows, r => HisSaludBucalHelper.EsCodigo(r.CodigoItem, "D2330", "D2331", "D2391", "D2392")
            && TieneLabNumerico(r.ValorLab));
        var exo = Contar(rows, r => HisSaludBucalHelper.EsCodigo(r.CodigoItem, "D7140", "D7111", "D7176")
            && TieneLabNumerico(r.ValorLab));
        var des = Contar(rows, r => HisSaludBucalHelper.EsCodigo(r.CodigoItem, "D4355", "D4341"));

        return new IndicadoresBucalGraficoVm
        {
            Id = "recuperativo-todos",
            Titulo = "Procedimientos recuperativos",
            Modo = "metaEjec",
            Categorias =
            [
                CatMetaEjec("recuperativo-todos", "ion-t", "Restauración ionómero", ion, metas),
                CatMetaEjec("recuperativo-todos", "res-t", "Restauración resina", res, metas),
                CatMetaEjec("recuperativo-todos", "des-t", "Destartraje", des, metas),
                CatMetaEjec("recuperativo-todos", "exo-t", "Exodoncia dentales", exo, metas)
            ]
        };
    }

    private static IndicadoresBucalGraficoVm GraficoAltaBasica(
        List<NominalBucalRow> rows, IReadOnlyDictionary<string, int> metas)
    {
        var ejec = Contar(rows, r => HisSaludBucalHelper.Es3a11Anios(r.TipoEdad, r.EdadReg)
            && HisSaludBucalHelper.EsCodigo(r.CodigoItem, "U510"));

        return new IndicadoresBucalGraficoVm
        {
            Id = "alta-basica-3-11",
            Titulo = "Niñas y niños de menores de 3 a 11 años con alta básica odontológica",
            Modo = "metaEjec",
            Categorias =
            [
                CatMetaEjec("alta-basica-3-11", "abo", "Alta básica odontológica", ejec, metas)
            ]
        };
    }

    private static IndicadoresBucalCategoriaVm Cat(string clave, string etiqueta, int primera, int segunda, decimal? pct = null) =>
        new()
        {
            Clave = clave,
            Etiqueta = etiqueta,
            Primera = primera,
            Segunda = segunda,
            Pct = pct ?? HisSaludBucalHelper.Pct(segunda, primera)
        };

    private static IndicadoresBucalCategoriaVm CatBaseEval(
        string grafico, string clave, string etiqueta, int segunda, int evalOral,
        IReadOnlyDictionary<string, int> metas)
    {
        var c = Cat(clave, etiqueta, evalOral, segunda);
        AplicarMetaPlanificada(c, grafico, metas);
        return c;
    }

    private static IndicadoresBucalCategoriaVm CatGestante(
        string clave, string etiqueta, int primera, int segunda, decimal pct,
        IReadOnlyDictionary<string, int> metas)
    {
        var c = Cat(clave, etiqueta, primera, segunda, pct);
        AplicarMetaPlanificada(c, "gestantes-odonto", metas);
        return c;
    }

    private static IndicadoresBucalCategoriaVm CatMetaEjec(
        string grafico, string clave, string etiqueta, int ejecutado,
        IReadOnlyDictionary<string, int> metas)
    {
        var metaDb = MetaDe(metas, grafico, clave);
        var meta = metaDb ?? (ejecutado > 0 ? (int)Math.Ceiling(ejecutado / 0.62m) : 0);
        return new IndicadoresBucalCategoriaVm
        {
            Clave = clave,
            Etiqueta = etiqueta,
            Primera = meta,
            Segunda = ejecutado,
            Pct = HisSaludBucalHelper.Pct(ejecutado, meta),
            MetaPlanificada = metaDb,
            PctMeta = metaDb.HasValue ? HisSaludBucalHelper.Pct(ejecutado, metaDb.Value) : null
        };
    }

    private static void AplicarMetaPlanificada(
        IndicadoresBucalCategoriaVm c, string grafico, IReadOnlyDictionary<string, int> metas)
    {
        var m = MetaDe(metas, grafico, c.Clave);
        if (!m.HasValue) return;
        c.MetaPlanificada = m;
        c.PctMeta = HisSaludBucalHelper.Pct(c.Segunda, m.Value);
    }

    private static int? MetaDe(IReadOnlyDictionary<string, int> metas, string grafico, string clave) =>
        metas.TryGetValue($"{grafico}|{clave}", out var v) && v > 0 ? v : null;

    private static int Contar(IEnumerable<NominalBucalRow> rows, Func<NominalBucalRow, bool> pred) =>
        rows.Count(pred);

    private static int ContarLab(IEnumerable<NominalBucalRow> rows, string lab, Func<NominalBucalRow, bool> extra) =>
        rows.Count(r => extra(r) && HisSaludBucalHelper.LabEs(r.ValorLab, lab));

    private static bool TieneLabNumerico(string? lab)
    {
        var n = HisSaludBucalHelper.NormalizarLab(lab);
        return n != null && int.TryParse(n, out _);
    }

    private async Task<HashSet<int>> ObtenerEstablecimientosAlcanceAsync(
        int? idRed, int? idMicrored, int? idIpress, bool superAdmin)
    {
        if (superAdmin && !FedOrgHelper.TieneAlcanceRestrictivo(idRed, idMicrored, idIpress))
            return [];

        if (!idRed.HasValue && !idMicrored.HasValue && !idIpress.HasValue)
            return superAdmin ? [] : new HashSet<int>();

        var ipressQuery = _context.IpressList.AsNoTracking().Where(i => i.Activo);
        if (idIpress.HasValue) ipressQuery = ipressQuery.Where(i => i.IdIpress == idIpress);
        else if (idMicrored.HasValue) ipressQuery = ipressQuery.Where(i => i.IdMicrored == idMicrored);
        else if (idRed.HasValue) ipressQuery = ipressQuery.Where(i => i.Microred != null && i.Microred.IdRed == idRed);

        var ipressIds = await ipressQuery.Select(i => i.IdIpress).ToListAsync();
        if (ipressIds.Count == 0) return new HashSet<int>();

        return (await _context.HisEstablecimientos.AsNoTracking()
            .Where(e => e.IdIpress != null && ipressIds.Contains(e.IdIpress.Value))
            .Select(e => e.IdEstablecimientoHis)
            .ToListAsync()).ToHashSet();
    }

    private async Task<IndicadoresMaternoFiltrosVm> CargarFiltrosAsync(HisAlcance alcance, string rol, int? filtroMicro)
    {
        var f = new IndicadoresMaternoFiltrosVm { AgrupacionesPermitidas = [] };

        if (rol is "JefeRed" or "Informatica" or "SuperAdmin")
        {
            f.MostrarMicrored = rol is "JefeRed" or "Informatica" or "SuperAdmin";
            if (alcance.IdRed.HasValue)
            {
                var micros = await _organizacion.ListarMicroredesAsync(alcance.IdRed.Value);
                f.Microredes = micros.Select(m => new SeguimientoOrgItemVm { Id = m.IdMicrored, Nombre = m.Nombre }).ToList();
            }
            var microId = filtroMicro ?? alcance.IdMicrored;
            if (microId.HasValue)
            {
                f.MostrarIpress = true;
                var ipress = await _organizacion.ListarIpressAsync(microId.Value);
                f.Ipress = ipress.Select(i => new SeguimientoOrgItemVm { Id = i.IdIpress, Nombre = i.Nombre }).ToList();
            }
        }
        else if (rol == "JefeMicrored" && alcance.IdMicrored.HasValue)
        {
            f.MostrarIpress = true;
            var ipress = await _organizacion.ListarIpressAsync(alcance.IdMicrored.Value);
            f.Ipress = ipress.Select(i => new SeguimientoOrgItemVm { Id = i.IdIpress, Nombre = i.Nombre }).ToList();
        }

        return f;
    }
}
