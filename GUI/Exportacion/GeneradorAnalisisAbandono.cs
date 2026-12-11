namespace GUI.Exportacion
{
    public class GeneradorAnalisisAbandono : GeneradorReporte
    {
        private const string Origen = "Análisis de Abandono";

        public override Exportador CrearExportador(string formato)
        {
            if (formato == "pdf")
                return new ExportadorPdf(Origen);
            else if (formato == "csv")
                return new ExportadorCsv(Origen);
            else
                return null;
        }
    }
}
