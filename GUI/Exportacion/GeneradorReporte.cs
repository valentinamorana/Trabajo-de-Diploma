using System;
using System.Windows.Forms;

namespace GUI.Exportacion
{
    public abstract class GeneradorReporte
    {
        public abstract Exportador CrearExportador(string formato);

        public string Exportar(string formato, ReporteExportable reporte, IWin32Window propietario)
        {
            Exportador exportador = CrearExportador(formato)
                ?? throw new ArgumentException($"Formato de exportación no soportado: '{formato}'.", nameof(formato));
            return exportador.Exportar(reporte, propietario);
        }
    }
}
