using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Servicios
{
    public static class GeneradorCredenciales
    {
        private const string CarpetaCredenciales = "CredencialesGeneradas";

        private static readonly char[] Mayusculas = "ABCDEFGHJKLMNPQRSTUVWXYZ".ToCharArray();
        private static readonly char[] Minusculas = "abcdefghjkmnpqrstuvwxyz".ToCharArray();
        private static readonly char[] Numeros    = "23456789".ToCharArray();
        private static readonly char[] Simbolos   = "!@#$%&*?".ToCharArray();
        private static readonly char[] Todos;

        private static readonly char[] CaracteresClave = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789".ToCharArray();

        static GeneradorCredenciales()
        {
            var lista = new System.Collections.Generic.List<char>();
            lista.AddRange(Mayusculas);
            lista.AddRange(Minusculas);
            lista.AddRange(Numeros);
            lista.AddRange(Simbolos);
            Todos = lista.ToArray();
        }

        public static string GenerarContrasena()
        {
            using (var rng = RandomNumberGenerator.Create())
            {
                char[] buf = new char[10];
                buf[0] = ElegirAleatorio(rng, Mayusculas);
                buf[1] = ElegirAleatorio(rng, Minusculas);
                buf[2] = ElegirAleatorio(rng, Numeros);
                buf[3] = ElegirAleatorio(rng, Simbolos);
                for (int i = 4; i < buf.Length; i++)
                    buf[i] = ElegirAleatorio(rng, Todos);

                for (int i = buf.Length - 1; i > 0; i--)
                {
                    int j = ObtenerIndice(rng, i + 1);
                    char tmp = buf[i]; buf[i] = buf[j]; buf[j] = tmp;
                }

                return new string(buf);
            }
        }

        public static string ExportarCredenciales(string username, string contrasena)
        {
            string carpeta = ObtenerCarpeta();
            string nombre  = string.Format("credenciales_{0}_{1:yyyyMMdd_HHmm}.txt", username, DateTime.Now);
            string ruta    = Path.Combine(carpeta, nombre);

            var sb = new StringBuilder();
            sb.AppendLine("Usuario: "    + username);
            sb.AppendLine("Contraseña: " + contrasena);
            sb.AppendLine("Fecha: "      + DateTime.Now.ToString("dd/MM/yyyy HH:mm"));

            EscribirPrivado(ruta, sb.ToString());
            return ruta;
        }

        public static string GenerarClaveRecuperacion()
        {
            using (var rng = RandomNumberGenerator.Create())
            {
                var grupos = new string[3];
                for (int g = 0; g < grupos.Length; g++)
                {
                    char[] buf = new char[4];
                    for (int i = 0; i < buf.Length; i++)
                        buf[i] = ElegirAleatorio(rng, CaracteresClave);
                    grupos[g] = new string(buf);
                }
                return string.Join("-", grupos);
            }
        }

        public static string ExportarClavesRecuperacion(System.Collections.Generic.IList<string> claves)
        {
            string carpeta = ObtenerCarpeta();
            string nombre  = string.Format("ClavesEmergencia_{0:yyyyMMdd_HHmm}.txt", DateTime.Now);
            string ruta    = Path.Combine(carpeta, nombre);

            var sb = new StringBuilder();
            sb.AppendLine("=== CLAVES DE EMERGENCIA: WardrobeFlow ===");
            sb.AppendLine("Sirven para DESBLOQUEAR una cuenta de Administrador bloqueada.");
            sb.AppendLine("Cada clave es de UN SOLO USO. Guarde este archivo en un lugar seguro.");
            sb.AppendLine("Generadas: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
            sb.AppendLine(new string('-', 44));
            int n = 1;
            foreach (var c in claves)
                sb.AppendLine(string.Format("  {0,2}. {1}", n++, c));
            sb.AppendLine(new string('-', 44));
            sb.AppendLine("Uso: en el Login → \"¿Cuenta bloqueada? Usar clave de emergencia\".");

            EscribirPrivado(ruta, sb.ToString());
            return ruta;
        }

        public static void EscribirPrivado(string ruta, string contenido)
        {
            var yo = System.Security.Principal.WindowsIdentity.GetCurrent().User;
            var seguridad = new System.Security.AccessControl.FileSecurity();
            seguridad.SetAccessRuleProtection(true, false);
            seguridad.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(
                yo, System.Security.AccessControl.FileSystemRights.FullControl,
                System.Security.AccessControl.AccessControlType.Allow));
            seguridad.SetOwner(yo);

            using (var fs = new FileStream(ruta, FileMode.Create, FileAccess.Write, FileShare.None))
            { }
            try
            {
                File.SetAccessControl(ruta, seguridad);
                File.WriteAllText(ruta, contenido, Encoding.UTF8);
            }
            catch
            {
                try { File.Delete(ruta); } catch { }
                throw;
            }
        }

        private static string ObtenerCarpeta()
        {
            string baseDir;
            try
            {
                baseDir = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (string.IsNullOrEmpty(baseDir)) baseDir = AppDomain.CurrentDomain.BaseDirectory;
                else baseDir = Path.Combine(baseDir, "WardrobeFlow");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning($"[GeneradorCredenciales] No se pudo resolver MyDocuments: {ex.Message}");
                baseDir = AppDomain.CurrentDomain.BaseDirectory;
            }

            string ruta = Path.Combine(baseDir, CarpetaCredenciales);
            if (!Directory.Exists(ruta))
                Directory.CreateDirectory(ruta);
            return ruta;
        }

        private static char ElegirAleatorio(RandomNumberGenerator rng, char[] chars)
        {
            return chars[ObtenerIndice(rng, chars.Length)];
        }

        private static int ObtenerIndice(RandomNumberGenerator rng, int max)
        {
            byte[] buf = new byte[4];
            rng.GetBytes(buf);
            return (int)(BitConverter.ToUInt32(buf, 0) % (uint)max);
        }
    }
}
