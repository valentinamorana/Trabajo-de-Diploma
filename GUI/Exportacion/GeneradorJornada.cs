namespace GUI.Exportacion
{
    public class GeneradorJornada : GeneradorReporte
    {
        private const string Origen = "Reporte de Jornada";

        public override Exportador CrearExportador(string formato)
        {
            if (formato == "pdf")
                return new ExportadorPdf(Origen);
            else if (formato == "txt")
                return new ExportadorTxt(Origen);
            else if (formato == "csv")
                return new ExportadorCsv(Origen);
            else
                return null;
        }
    }
}
