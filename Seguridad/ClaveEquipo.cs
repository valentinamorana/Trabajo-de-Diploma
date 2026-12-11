using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Seguridad
{
    [Serializable]
    public class ClaveEquipoException : Exception
    {
        public string Nombre { get; }
        public ClaveEquipoException(string nombre, string mensaje, Exception interna = null)
            : base(mensaje, interna) { Nombre = nombre; }
        protected ClaveEquipoException(
            System.Runtime.Serialization.SerializationInfo info,
            System.Runtime.Serialization.StreamingContext context) : base(info, context) { }
    }

    public static class ClaveEquipo
    {
        public const string BackupAutomatico = "clave_backup_auto";
        public const string Campos = "clave_campos";

        public const int LargoPorDefecto = 32;

        internal static string Carpeta { get; set; } = CarpetaPorDefecto;

        internal static string CarpetaPorDefecto =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "WardrobeFlow");

        private static readonly object _bloqueo = new object();
        private static readonly Dictionary<string, byte[]> _cache = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);

        public static string Ruta(string nombre) => Path.Combine(Carpeta, Validar(nombre) + ".dat");

        public static bool Existe(string nombre) => File.Exists(Ruta(nombre));

        public static byte[] Obtener(string nombre, int bytes = LargoPorDefecto)
        {
            lock (_bloqueo)
            {
                string ruta = Ruta(nombre);
                if (_cache.TryGetValue(ruta, out var enCache)) return Copia(enCache, nombre, bytes);
                if (File.Exists(ruta)) return Cargar(nombre, ruta, bytes);

                byte[] clave = new byte[bytes];
                using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(clave);
                byte[] protegida = ProtectedData.Protect(clave, Entropia(nombre), DataProtectionScope.LocalMachine);

                Directory.CreateDirectory(Carpeta);
                string temporal = ruta + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.WriteAllBytes(temporal, protegida);
                    File.Move(temporal, ruta);
                }
                catch (IOException) when (File.Exists(ruta))
                {
                    return Cargar(nombre, ruta, bytes);
                }
                finally
                {
                    try { if (File.Exists(temporal)) File.Delete(temporal); } catch { }
                }
                _cache[ruta] = clave;
                return (byte[])clave.Clone();
            }
        }

        public static byte[] Leer(string nombre, int bytes = LargoPorDefecto)
        {
            lock (_bloqueo)
            {
                string ruta = Ruta(nombre);
                if (_cache.TryGetValue(ruta, out var enCache)) return Copia(enCache, nombre, bytes);
                if (!File.Exists(ruta))
                    throw new ClaveEquipoException(nombre,
                        $"Falta la clave del equipo «{nombre}» ({ruta}). Sin ella no se puede descifrar lo que se cifró en este equipo.");
                return Cargar(nombre, ruta, bytes);
            }
        }

        internal static void LimpiarCache()
        {
            lock (_bloqueo) _cache.Clear();
        }

        private static byte[] Cargar(string nombre, string ruta, int bytes)
        {
            byte[] clave;
            try
            {
                clave = ProtectedData.Unprotect(File.ReadAllBytes(ruta), Entropia(nombre), DataProtectionScope.LocalMachine);
            }
            catch (CryptographicException ex)
            {
                throw new ClaveEquipoException(nombre,
                    $"La clave del equipo «{nombre}» ({ruta}) existe pero no se puede descifrar: " +
                    "probablemente se copió de otro equipo. No se genera una nueva, porque dejaría ilegible lo cifrado con ella.", ex);
            }
            if (clave.Length != bytes)
                throw new ClaveEquipoException(nombre,
                    $"La clave del equipo «{nombre}» ({ruta}) tiene {clave.Length} bytes y se esperaban {bytes}.");
            _cache[ruta] = clave;
            return (byte[])clave.Clone();
        }

        private static byte[] Copia(byte[] clave, string nombre, int bytes)
        {
            if (clave.Length != bytes)
                throw new ClaveEquipoException(nombre,
                    $"La clave del equipo «{nombre}» tiene {clave.Length} bytes y se esperaban {bytes}.");
            return (byte[])clave.Clone();
        }

        private static byte[] Entropia(string nombre) => Encoding.UTF8.GetBytes("WardrobeFlow|" + nombre);

        private static string Validar(string nombre)
        {
            if (string.IsNullOrEmpty(nombre) || !Regex.IsMatch(nombre, "^[A-Za-z0-9_]+$"))
                throw new ArgumentException("Nombre de clave del equipo inválido.", nameof(nombre));
            return nombre;
        }
    }
}
