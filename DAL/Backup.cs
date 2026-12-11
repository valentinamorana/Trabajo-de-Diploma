using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;

namespace DAL
{
    public class Backup : BaseDAL, Interfaces.IBackupDAL
    {
        private readonly string _cadenaConexionMaster;

        public Backup()
        {
            var entrada = ConfigurationManager.ConnectionStrings["WardrobeFlowDB"];
            if (entrada != null)
            {
                var builder = new SqlConnectionStringBuilder(entrada.ConnectionString);
                builder.InitialCatalog = "master";
                _cadenaConexionMaster = builder.ConnectionString;
            }
        }

        public static string DirectorioTempSeguro()
        {
            string publico = Environment.GetEnvironmentVariable("PUBLIC");
            if (string.IsNullOrEmpty(publico)) publico = @"C:\Users\Public";
            string dir = Path.Combine(publico, "WardrobeFlow_Temp");
            try { if (!Directory.Exists(dir)) Directory.CreateDirectory(dir); return dir; }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning(
                    "[Backup.DirectorioTempSeguro] No se pudo usar la carpeta Public, se prueba el fallback: " + ex.Message);
            }

            string alt = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TempBackups");
            try
            {
                if (!Directory.Exists(alt)) Directory.CreateDirectory(alt);
                var dInfo = new DirectoryInfo(alt);
                var sec   = dInfo.GetAccessControl();
                sec.AddAccessRule(new FileSystemAccessRule(
                    new SecurityIdentifier(WellKnownSidType.WorldSid, null),
                    FileSystemRights.FullControl,
                    InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                    PropagationFlags.None, AccessControlType.Allow));
                dInfo.SetAccessControl(sec);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning(
                    "[Backup.DirectorioTempSeguro] No se pudo fijar la ACL en la carpeta de respaldo temporal: " + ex.Message);
            }
            return alt;
        }

        private string ObtenerDirectorioTemp() => DirectorioTempSeguro();

        public static int LimpiarTemporalesHuerfanos()
        {
            int borrados = 0;
            var carpetas = new List<string> { Path.GetTempPath() };
            string publico = Environment.GetEnvironmentVariable("PUBLIC");
            carpetas.Add(Path.Combine(string.IsNullOrEmpty(publico) ? @"C:\Users\Public" : publico, "WardrobeFlow_Temp"));
            carpetas.Add(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TempBackups"));
            carpetas.Add(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Backups"));
            DateTime limite = DateTime.Now.AddHours(-1);
            foreach (string dir in carpetas)
            {
                try
                {
                    if (!Directory.Exists(dir)) continue;
                    foreach (string patron in new[] { "WF_bak_*.bak", "WF_restore_*.bak", "WardrobeFlow_Temp_*.bak", "WardrobeFlow_Restore_*.bak", "~WF_*.partial" })
                        foreach (string archivo in Directory.GetFiles(dir, patron))
                            try
                            {
                                DateTime ultima = File.GetCreationTime(archivo) > File.GetLastWriteTime(archivo)
                                    ? File.GetCreationTime(archivo) : File.GetLastWriteTime(archivo);
                                if (ultima >= limite) continue;
                                File.Delete(archivo);
                                borrados++;
                            }
                            catch (Exception ex)
                            {
                                System.Diagnostics.Trace.TraceWarning($"[DAL.Backup] No se pudo borrar el temporal huérfano '{archivo}': {ex.Message}");
                            }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceWarning($"[DAL.Backup] No se pudo revisar '{dir}': {ex.Message}");
                }
            }
            return borrados;
        }

        public void RealizarBackup(string rutaDestino)
        {
            if (string.IsNullOrEmpty(_cadenaConexionMaster))
                throw new InvalidOperationException("Cadena de conexión no configurada.");

            string dirTemp  = ObtenerDirectorioTemp();
            string rutaTemp = Path.Combine(dirTemp, $"WardrobeFlow_Temp_{Guid.NewGuid():N}.bak");
            string rutaParcial = null;

            try
            {
                using (var conn = new SqlConnection(_cadenaConexionMaster))
                using (var cmd  = new SqlCommand(
                    "BACKUP DATABASE WardrobeFlowDB TO DISK = @Ruta WITH FORMAT, INIT, NAME = 'WardrobeFlowBackup';",
                    conn))
                {
                    cmd.Parameters.AddWithValue("@Ruta", rutaTemp);
                    cmd.CommandTimeout = 120;
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }

                rutaParcial = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(rutaDestino)),
                                           $"~WF_{Guid.NewGuid():N}.partial");
                File.Copy(rutaTemp, rutaParcial);
                if (File.Exists(rutaDestino)) File.Replace(rutaParcial, rutaDestino, null);
                else                          File.Move(rutaParcial, rutaDestino);
            }
            finally
            {
                if (rutaParcial != null && File.Exists(rutaParcial))
                    try { File.Delete(rutaParcial); } catch (Exception exParcial) { System.Diagnostics.Trace.TraceWarning($"[DAL.Backup] No se pudo borrar el parcial '{rutaParcial}': {exParcial.Message}"); }
                if (File.Exists(rutaTemp))
                    try { File.Delete(rutaTemp); } catch (Exception exTemp) { System.Diagnostics.Trace.TraceWarning($"[DAL.Backup] No se pudo borrar el temporal '{rutaTemp}': {exTemp.Message}"); }
            }
        }

        public void VerificarBackup(string rutaArchivo)
        {
            if (string.IsNullOrEmpty(_cadenaConexionMaster))
                throw new InvalidOperationException("Cadena de conexión no configurada.");
            if (!File.Exists(rutaArchivo))
                throw new FileNotFoundException("El archivo de backup no existe.", rutaArchivo);

            try
            {
                using (var conn = new SqlConnection(_cadenaConexionMaster))
                using (var cmd  = new SqlCommand("RESTORE VERIFYONLY FROM DISK = @Ruta;", conn))
                {
                    cmd.Parameters.AddWithValue("@Ruta", rutaArchivo);
                    cmd.CommandTimeout = 120;
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            catch (SqlException ex)
            {
                throw new BE.AppException("err.dal.backup_corrupto",
                    "El archivo de backup es inválido o está corrupto y no puede restaurarse.\n\nDetalle: " + ex.Message);
            }
        }

        public DateTime? ObtenerFechaBackup(string rutaArchivo)
        {
            if (string.IsNullOrEmpty(_cadenaConexionMaster) || !File.Exists(rutaArchivo) || EsArchivoCifrado(rutaArchivo))
                return null;
            try
            {
                using (var conn = new SqlConnection(_cadenaConexionMaster))
                using (var cmd  = new SqlCommand("RESTORE HEADERONLY FROM DISK = @Ruta;", conn))
                {
                    cmd.Parameters.AddWithValue("@Ruta", rutaArchivo);
                    cmd.CommandTimeout = 120;
                    conn.Open();
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (rd.Read())
                        {
                            int col = rd.GetOrdinal("BackupFinishDate");
                            if (!rd.IsDBNull(col)) return rd.GetDateTime(col);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning(
                    $"[DAL.Backup] No se pudo leer el header del backup '{rutaArchivo}': {ex.Message}");
            }
            return null;
        }

        private static bool EsArchivoCifrado(string rutaArchivo)
            => string.Equals(Path.GetExtension(rutaArchivo), ".wfbak", StringComparison.OrdinalIgnoreCase);

        public List<BE.CambioPosterior> ContarCambiosPosterioresA(DateTime fecha)
        {
            var fuentes = new (string Entidad, string Tabla, string Columna)[]
            {
                ("Pedidos",                       "Pedido",             "FechaPedido"),
                ("Clientes nuevos",               "Cliente",            "FechaAlta"),
                ("Prendas nuevas",                "Prenda",             "FechaAlta"),
                ("Cambios de estado de pedidos",  "PedidoHistorial",    "Fecha"),
                ("Mantenimientos de prendas",     "MantenimientoPrenda","FechaEntrada"),
                ("Cambios sobre usuarios",        "HistorialUsuario",   "Fecha"),
                ("Movimientos de negocio",        "BitacoraNegocio",    "Fecha"),
                ("Registros de bitácora",         "Bitacora",           "fecha"),
            };

            var resultado = new List<BE.CambioPosterior>();

            foreach (var f in fuentes)
            {
                try
                {
                    string sql = "SELECT COUNT(*) AS Cantidad FROM " + SqlIdentificador.Validar(f.Tabla) +
                                 " WHERE " + SqlIdentificador.Validar(f.Columna) + " > @fecha";
                    DataTable dt = acceso.Leer(sql, new[] { new SqlParameter("@fecha", fecha) });
                    int cant = (dt != null && dt.Rows.Count > 0) ? Convert.ToInt32(dt.Rows[0]["Cantidad"]) : 0;
                    if (cant > 0)
                        resultado.Add(new BE.CambioPosterior { Entidad = f.Entidad, Cantidad = cant });
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceWarning(
                        $"[DAL.Backup] No se pudo contar cambios posteriores en '{f.Tabla}': {ex.Message}");
                }
            }

            return resultado;
        }

        public void RestaurarBackup(string rutaOrigen)
        {
            if (string.IsNullOrEmpty(_cadenaConexionMaster))
                throw new InvalidOperationException("Cadena de conexión no configurada.");

            string dirTemp  = ObtenerDirectorioTemp();
            string rutaTemp = Path.Combine(dirTemp, $"WardrobeFlow_Restore_{Guid.NewGuid():N}.bak");

            try
            {
                File.Copy(rutaOrigen, rutaTemp, true);

                VerificarBackup(rutaTemp);

                const string sql =
                    "ALTER DATABASE WardrobeFlowDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE; " +
                    "BEGIN TRY " +
                    "    RESTORE DATABASE WardrobeFlowDB FROM DISK = @Ruta WITH REPLACE; " +
                    "END TRY " +
                    "BEGIN CATCH " +
                    "    ALTER DATABASE WardrobeFlowDB SET MULTI_USER; " +
                    "    THROW; " +
                    "END CATCH " +
                    "ALTER DATABASE WardrobeFlowDB SET MULTI_USER;";

                using (var conn = new SqlConnection(_cadenaConexionMaster))
                using (var cmd  = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Ruta", rutaTemp);
                    cmd.CommandTimeout = 240;
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            finally
            {
                if (File.Exists(rutaTemp))
                    try { File.Delete(rutaTemp); } catch (Exception exTemp) { System.Diagnostics.Trace.TraceWarning($"[DAL.Backup] No se pudo borrar el temporal '{rutaTemp}': {exTemp.Message}"); }
            }
        }
    }
}
