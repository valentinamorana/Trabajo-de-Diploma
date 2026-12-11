using System;
using System.IO;
using System.Text;

namespace Servicios.Serializacion
{
    public abstract class SerializadorAbstracto
    {
        protected static readonly Encoding Utf8SinBom = new UTF8Encoding(false);

        public abstract string Extension { get; }

        public abstract string Formato { get; }

        public static void ExigirVersionFormato(int leida, int admitida)
        {
            if (leida <= 0)
                throw new BE.AppException("err.serial.sin_version",
                    "El archivo no indica su versión de formato: no fue generado por WardrobeFlow.");
            if (leida > admitida)
                throw new BE.AppException("err.serial.version_nueva",
                    "El archivo usa un formato más nuevo (versión {0}) que el que admite esta aplicación (versión {1}). Actualice WardrobeFlow para abrirlo.",
                    leida, admitida);
            if (leida < admitida)
                throw new BE.AppException("err.serial.version_vieja",
                    "El archivo usa un formato anterior (versión {0}) que esta aplicación ya no admite (versión {1}).",
                    leida, admitida);
        }

        protected static BE.AppException ErrorArchivoVacio() =>
            new BE.AppException("err.serial.vacio", "El archivo está vacío.");

        protected BE.AppException ErrorDeFormato(string detalle) =>
            new BE.AppException("err.serial.formato", "El archivo no tiene el formato {1} esperado: {0}", detalle, Formato);
    }

    public abstract class SerializadorAbstracto<T> : SerializadorAbstracto where T : class
    {
        public abstract void Serializar(T objeto, Stream destino);

        public abstract T Deserializar(Stream origen);

        public string Serializar(T objeto)
        {
            if (objeto == null) throw new ArgumentNullException(nameof(objeto));
            using (var memoria = new MemoryStream())
            {
                Serializar(objeto, memoria);
                return Utf8SinBom.GetString(memoria.ToArray());
            }
        }

        public T Deserializar(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) throw ErrorArchivoVacio();
            using (var memoria = new MemoryStream(Utf8SinBom.GetBytes(texto)))
                return Deserializar(memoria);
        }

        public void GuardarArchivo(T objeto, string ruta)
        {
            if (objeto == null) throw new ArgumentNullException(nameof(objeto));
            if (string.IsNullOrWhiteSpace(ruta)) throw new ArgumentNullException(nameof(ruta));
            string carpeta = Path.GetDirectoryName(Path.GetFullPath(ruta));
            if (!string.IsNullOrEmpty(carpeta)) Directory.CreateDirectory(carpeta);

            string temporal = ruta + ".tmp";
            try
            {
                using (var archivo = new FileStream(temporal, FileMode.Create, FileAccess.Write, FileShare.None))
                    Serializar(objeto, archivo);
                if (File.Exists(ruta)) File.Replace(temporal, ruta, null);
                else File.Move(temporal, ruta);
            }
            catch
            {
                try { if (File.Exists(temporal)) File.Delete(temporal); } catch { }
                throw;
            }
        }

        public T LeerArchivo(string ruta)
        {
            if (string.IsNullOrWhiteSpace(ruta) || !File.Exists(ruta))
                throw new BE.AppException("err.serial.no_existe", "No se encontró el archivo '{0}'.", ruta ?? "");
            byte[] contenido = File.ReadAllBytes(ruta);
            if (SinContenido(contenido)) throw ErrorArchivoVacio();

            int inicio = contenido.Length >= 3 && contenido[0] == 0xEF && contenido[1] == 0xBB && contenido[2] == 0xBF ? 3 : 0;
            using (var memoria = new MemoryStream(contenido, inicio, contenido.Length - inicio, writable: false))
                return Deserializar(memoria);
        }

        private static bool SinContenido(byte[] contenido)
        {
            if (contenido.Length == 0) return true;
            using (var lector = new StreamReader(new MemoryStream(contenido), Utf8SinBom, detectEncodingFromByteOrderMarks: true))
                return string.IsNullOrWhiteSpace(lector.ReadToEnd());
        }
    }
}
