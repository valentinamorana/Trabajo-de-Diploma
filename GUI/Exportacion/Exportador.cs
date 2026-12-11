using System.Windows.Forms;

namespace GUI.Exportacion
{
    public abstract class Exportador
    {
        protected string _formato;
        protected string _origen;

        public abstract string Exportar(ReporteExportable reporte, IWin32Window propietario);
    }
}
