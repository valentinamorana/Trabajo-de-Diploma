using System.Data;

namespace GUI.Exportacion
{
    public class ReporteExportable
    {
        public string Titulo { get; set; }

        public string NombreArchivo { get; set; }

        public string[] Encabezados { get; set; }

        public DataTable Datos { get; set; }

        public string TextoPlano { get; set; }

        public bool EsTabular => Encabezados != null && Datos != null;

        public System.Collections.Generic.List<SeccionReporte> Secciones { get; set; }

        public bool EsCompuesto => Secciones != null && Secciones.Count > 0;
    }

    public class SeccionReporte
    {
        public string Titulo { get; set; }
        public System.Collections.Generic.List<string> Parrafos { get; set; } = new System.Collections.Generic.List<string>();
        public string[] Encabezados { get; set; }
        public DataTable Tabla { get; set; }
        public byte[] Imagen { get; set; }
        public bool EsPortada { get; set; }
        public bool PaginaNueva { get; set; }
    }
}
