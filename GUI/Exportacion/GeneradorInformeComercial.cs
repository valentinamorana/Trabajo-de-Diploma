namespace GUI.Exportacion
{
    public class GeneradorInformeComercial : GeneradorReporte
    {
        private const string Origen = "Centro de decisiones comerciales";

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
