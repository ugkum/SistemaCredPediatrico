using System.Reflection;
using SistemaCredPediatrico.Models.Reportes;

namespace SistemaCredPediatrico.Helpers;

/// <summary>
/// Carga QuestPDF solo al exportar PDF (evita Segmentation fault al arrancar en Azure Linux).
/// </summary>
public static class ReportePdfPluginLoader
{
    private const string PluginAssembly = "SistemaCredPediatrico.QuestPdf";
    private const string GeneratorType = "SistemaCredPediatrico.QuestPdf.ReportePdfGenerator";
    private const string GenerateMethod = "Generar";

    public static byte[] Generar(ControlIntegradoPdfDto dto)
    {
        var baseDir = AppContext.BaseDirectory;
        var pluginPath = Path.Combine(baseDir, $"{PluginAssembly}.dll");
        if (!File.Exists(pluginPath))
            throw new InvalidOperationException($"No se encontró {PluginAssembly}.dll en el servidor.");

        var asm = Assembly.LoadFrom(pluginPath);
        var type = asm.GetType(GeneratorType, throwOnError: true)!;
        var method = type.GetMethod(GenerateMethod, BindingFlags.Public | BindingFlags.Static)
            ?? throw new InvalidOperationException("Método Generar no encontrado en plugin PDF.");

        return (byte[])method.Invoke(null, new object[] { dto })!;
    }
}
