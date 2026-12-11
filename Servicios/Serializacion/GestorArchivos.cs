using System;
using System.IO;

namespace Servicios.Serializacion
{
    public sealed class GestorArchivos
    {
        public const string NombreAplicacion    = "WardrobeFlow";
        public const string SubcarpetaVersiones = "Versiones";
        public const string SubcarpetaErrores   = "Errores";
        public const string SubcarpetaClientes  = "Clientes";

        public static readonly string SubcarpetaErroresExportados = Path.Combine(SubcarpetaErrores, "Exportados");

        private static readonly GestorArchivos _instancia = new GestorArchivos();

        public static GestorArchivos Instancia => _instancia;

        private GestorArchivos() { }

        public static string CarpetaRaizPorDefecto => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), NombreAplicacion);

        private string _carpetaRaiz;

        public string CarpetaRaiz
        {
            get => _carpetaRaiz ?? CarpetaRaizPorDefecto;
            internal set => _carpetaRaiz = string.IsNullOrWhiteSpace(value) ? null : value;
        }

        public string Carpeta(string subcarpeta)
        {
            if (string.IsNullOrWhiteSpace(subcarpeta)) throw new ArgumentNullException(nameof(subcarpeta));
            return Path.Combine(CarpetaRaiz, subcarpeta);
        }

        public string PrepararCarpeta(string subcarpeta)
        {
            string carpeta = Carpeta(subcarpeta);
            Directory.CreateDirectory(carpeta);
            return carpeta;
        }

        public string NombreArchivoSugerido(string prefijo, string detalle, DateTime fecha, string extension)
        {
            string nombre = string.IsNullOrWhiteSpace(detalle)
                ? $"{prefijo}_{fecha:yyyyMMdd_HHmmss}"
                : $"{prefijo}_{detalle.Trim()}_{fecha:yyyyMMdd_HHmmss}";
            foreach (char c in Path.GetInvalidFileNameChars())
                nombre = nombre.Replace(c, '_');
            string ext = string.IsNullOrWhiteSpace(extension) ? "" : extension.Trim();
            if (ext.Length > 0 && ext[0] != '.') ext = "." + ext;
            return nombre + ext;
        }
    }
}
