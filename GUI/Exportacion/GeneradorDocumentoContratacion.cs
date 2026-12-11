namespace GUI.Exportacion
{
    public class GeneradorDocumentoContratacion : GeneradorReporte
    {
        private readonly string _origen;

        public GeneradorDocumentoContratacion(string origen)
        {
            _origen = origen;
        }

        public override Exportador CrearExportador(string formato)
        {
            if (formato == "pdf")
                return new ExportadorPdf(_origen);
            else if (formato == "txt")
                return new ExportadorTxt(_origen);
            else
                return null;
        }
    }
}
