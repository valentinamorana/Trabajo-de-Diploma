using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace BLL
{
    public class Backup
    {
        private readonly DAL.Interfaces.IBackupDAL _dal;
        private Servicios.IRegistroBitacora _bitacoraLazy;
        private Servicios.IRegistroBitacora _bitacora => _bitacoraLazy ?? (_bitacoraLazy = Servicios.FabricaBitacora.CrearSistema());

        public Backup() : this(new DAL.Backup()) { }
        public Backup(DAL.Interfaces.IBackupDAL dal)
        {
            _dal = dal;
        }

        public static int LimpiarTemporalesHuerfanos() => DAL.Backup.LimpiarTemporalesHuerfanos();

        public const string ExtensionCifrada = ".wfbak";

        public static readonly string CarpetaBackups =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Backups");

        public static List<FileInfo> ObtenerBackups()
        {
            if (!Directory.Exists(CarpetaBackups)) return new List<FileInfo>();
            var dir = new DirectoryInfo(CarpetaBackups);
            return dir.GetFiles("*.bak")
                .Concat(dir.GetFiles("*" + ExtensionCifrada))
                .OrderByDescending(f => f.LastWriteTime)
                .ToList();
        }

        public static FileInfo ObtenerUltimoBackup() => ObtenerBackups().FirstOrDefault();

        public static string AsegurarCarpetaBackups()
        {
            Directory.CreateDirectory(CarpetaBackups);
            return CarpetaBackups;
        }

        internal static bool EstaDentroDeCarpetaBackups(string rutaArchivo, string carpeta = null)
        {
            if (string.IsNullOrWhiteSpace(rutaArchivo)) return false;
            try
            {
                string baseDir = Path.GetFullPath(carpeta ?? CarpetaBackups)
                                     .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string completa = Path.GetFullPath(rutaArchivo);
                return string.Equals(Path.GetDirectoryName(completa)?.TrimEnd(Path.DirectorySeparatorChar), baseDir,
                                     StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception) { return false; }
        }

        private static void ValidarAdministrador()
        {
            BLLHelper.ExigirAdministrador("err.bll.backup.sin_permiso",
                "Solo un Administrador puede realizar operaciones de backup y restauración.");
        }

        private static void VerificarIntegridadAntesDeRespaldar(bool automatico = false)
        {
            bool comprometidaAntes = Configuracion.IntegridadComprometida;
            if (!Configuracion.VerificarIntegridadDV(out ResultadoIntegridad r, OrigenVerificacion.Operacion))
            {
                if (automatico && r?.ErrorTecnico != null)
                {
                    Configuracion.IntegridadComprometida = comprometidaAntes;
                    throw new InvalidOperationException("No se pudo verificar la integridad de la base: " + r.ErrorTecnico);
                }

                string detalle = r?.MensajeES ?? "Se detectaron inconsistencias en los dígitos verificadores.";
                throw new BE.AppException("err.bll.backup.integridad",
                    "No se puede generar el backup: la base tiene problemas de integridad.\n" +
                    "Repárelos desde Administrar → Diagnóstico de Integridad antes de respaldar.\n\n" + detalle);
            }
        }

        private string HacerBackup(OrigenBackup origen, string modulo, string dirDestino, string claveCifrado, DateTime fecha)
        {
            VerificarIntegridadAntesDeRespaldar(EsOrigenAutomatico(origen));

            string filename = NombreArchivo(origen, fecha);
            string ruta     = Path.Combine(dirDestino, filename);

            if (EsOrigenAutomatico(origen))
                GenerarBackupAutomaticoCifrado(ruta);
            else if (origen == OrigenBackup.PrevioDemo)
                _dal.RealizarBackup(ruta);
            else
                GenerarBackupCifrado(ruta, claveCifrado);

            _bitacora.Registrar(modulo, ActividadBitacora(origen, filename),
                EsOrigenAutomatico(origen) ? BE.Criticidad.Media : BE.Criticidad.Alta);
            return filename;
        }

        private static bool EsOrigenAutomatico(OrigenBackup origen)
            => origen == OrigenBackup.Login || origen == OrigenBackup.Programado;

        private static string NombreArchivo(OrigenBackup origen, DateTime fecha)
        {
            if (EsOrigenAutomatico(origen)) return NombreArchivoAutomatico(fecha);

            string usuario = Seguridad.SessionManager.IsLoggedIn
                ? Seguridad.SessionManager.GetInstance().Usuario.Username
                : "sistema";
            string usuarioSanitizado = Regex.Replace(usuario, @"[^\w]", "_");
            if (origen == OrigenBackup.PrevioDemo)
                return $"{PrefijoPrevioDemo}{fecha:yyyyMMddHHmmss}_{usuarioSanitizado}.bak";
            string tipo = origen == OrigenBackup.Inicial ? "Inicial" : "Backup";
            return $"WardrobeFlow_{tipo}_{fecha:yyyyMMddHHmmss}_{usuarioSanitizado}{ExtensionCifrada}";
        }

        private static string ActividadBitacora(OrigenBackup origen, string filename)
        {
            switch (origen)
            {
                case OrigenBackup.Inicial: return $"{BE.ActividadesBitacora.BackupInstalacionLimpiaPrefijo}'{filename}'";
                case OrigenBackup.Manual:  return $"{BE.ActividadesBitacora.BackupCifradoGeneradoPrefijo}'{filename}'";
                case OrigenBackup.PrevioDemo: return $"{BE.ActividadesBitacora.BackupPrevioDemoPrefijo}'{filename}'";
                default:                  return $"{BE.ActividadesBitacora.BackupAutomaticoGeneradoPrefijo}'{filename}' {BE.ActividadesBitacora.SufijoOrigenBackup(origen.ToString())}";
            }
        }

        public string RealizarBackup(string modulo, string dirDestino, string claveCifrado)
        {
            ValidarAdministrador();
            lock (_operacionEnCurso)
                return HacerBackup(OrigenBackup.Manual, modulo, dirDestino, claveCifrado, DateTime.Now);
        }

        public const string PrefijoPrevioDemo = "WardrobeFlow_PrevioDemo_";

        public string RestablecerDemoConResguardo(string modulo, Action restablecer)
        {
            ValidarAdministrador();
            if (restablecer == null) throw new ArgumentNullException(nameof(restablecer));
            lock (_operacionEnCurso)
            {
                string backup = HacerBackup(OrigenBackup.PrevioDemo, modulo, AsegurarCarpetaBackups(), null, DateTime.Now);

                restablecer();

                if (!Configuracion.VerificarIntegridadDV(out ResultadoIntegridad r, OrigenVerificacion.Operacion))
                    throw new BE.AppException("err.bll.demo.integridad",
                        "Los datos de demo se cargaron, pero la verificación de integridad no cerró. " +
                        "Revise Administrar → Sistema → Diagnóstico de Integridad.\n\n" + (r?.MensajeES ?? ""));
                return backup;
            }
        }

        private static readonly object _operacionEnCurso = new object();

        private void GenerarBackupCifrado(string rutaFinal, string claveCifrado)
        {
            if (string.IsNullOrEmpty(claveCifrado))
                throw new BE.AppException("err.bll.backup.clave_requerida",
                    "Debe ingresar una contraseña para cifrar el backup.");

            string tempPlano = Path.Combine(Path.GetTempPath(), $"WF_bak_{Guid.NewGuid():N}.bak");
            try
            {
                _dal.RealizarBackup(tempPlano);
                Seguridad.CifradorArchivos.Cifrar(tempPlano, rutaFinal, claveCifrado);
            }
            finally
            {
                if (File.Exists(tempPlano)) try { File.Delete(tempPlano); } catch { }
            }
        }

        private void GenerarBackupAutomaticoCifrado(string rutaFinal)
        {
            byte[] clave = Seguridad.ClaveEquipo.Obtener(Seguridad.ClaveEquipo.BackupAutomatico);
            string tempPlano = Path.Combine(Path.GetTempPath(), $"WF_bak_{Guid.NewGuid():N}.bak");
            try
            {
                _dal.RealizarBackup(tempPlano);
                string tempCifrado = rutaFinal + ".tmp";
                Seguridad.CifradorArchivos.CifrarConClaveEquipo(tempPlano, tempCifrado, clave);
                if (File.Exists(rutaFinal)) File.Delete(rutaFinal);
                File.Move(tempCifrado, rutaFinal);

                string legado = Path.ChangeExtension(rutaFinal, ".bak");
                if (File.Exists(legado)) try { File.Delete(legado); } catch { }
            }
            finally
            {
                Array.Clear(clave, 0, clave.Length);
                if (File.Exists(tempPlano)) try { File.Delete(tempPlano); } catch { }
            }
        }

        public string RealizarBackupInicial(string modulo, string dirDestino, string claveCifrado)
        {
            ValidarAdministrador();
            lock (_operacionEnCurso)
                return HacerBackup(OrigenBackup.Inicial, modulo, dirDestino, claveCifrado, DateTime.Now);
        }

        public const string PrefijoAutomatico = "auto_";

        private static readonly string[] DiasSemana =
            { "domingo", "lunes", "martes", "miercoles", "jueves", "viernes", "sabado" };

        public static string NombreArchivoAutomatico(DateTime fecha)
            => $"{PrefijoAutomatico}{DiasSemana[(int)fecha.DayOfWeek]}{ExtensionCifrada}";

        public static bool EsAutomatico(string nombreArchivo)
            => !string.IsNullOrEmpty(nombreArchivo) &&
               Path.GetFileName(nombreArchivo).StartsWith(PrefijoAutomatico, StringComparison.OrdinalIgnoreCase);

        public static DateTime? FechaUltimoBackup() => ObtenerUltimoBackup()?.LastWriteTime;

        public static DateTime ProximoBackupProgramado(DateTime ahora)
        {
            DateTime? ultimo = FechaUltimoBackup();
            return ultimo.HasValue ? ultimo.Value.AddHours(24) : ahora;
        }

        public ResultadoBackupAutomatico HacerBackupAlIniciarSesion()
        {
            try
            {
                int intervalo = Configuracion.ObtenerIntervaloBackupLoginMinutos();
                DateTime? ultimo = FechaUltimoBackup();
                if (intervalo > 0 && ultimo.HasValue && DateTime.Now - ultimo.Value < TimeSpan.FromMinutes(intervalo))
                    return ResultadoBackupAutomatico.Salteado("Hay un backup más nuevo que el intervalo configurado.");

                return HacerBackupAutomatico(OrigenBackup.Login);
            }
            catch (Exception ex)
            {
                return ResultadoBackupAutomatico.Fallido(CarpetaBackups, ex.Message);
            }
        }

        public ResultadoBackupAutomatico HacerBackupAutomatico(OrigenBackup origen)
        {
            if (!EsOrigenAutomatico(origen))
                throw new ArgumentException("Solo Login o Programado son backups automáticos.", nameof(origen));

            DateTime fecha = DateTime.Now;
            string ruta = Path.Combine(CarpetaBackups, NombreArchivoAutomatico(fecha));
            bool tomado = false;
            try
            {
                if (Configuracion.IntegridadComprometida)
                    return ResultadoBackupAutomatico.Salteado("La integridad de la base está comprometida.");

                System.Threading.Monitor.TryEnter(_operacionEnCurso, ref tomado);
                if (!tomado)
                    return ResultadoBackupAutomatico.Salteado("Hay un backup o una restauración en curso.");

                HacerBackup(origen, "Backup automático", AsegurarCarpetaBackups(), null, fecha);
                return ResultadoBackupAutomatico.Realizado(ruta);
            }
            catch (BE.AppException ex) when (ex.Clave == "err.bll.backup.integridad")
            {
                return ResultadoBackupAutomatico.Salteado("La integridad de la base está comprometida.");
            }
            catch (Exception ex)
            {
                return ResultadoBackupAutomatico.Fallido(ruta, ex.Message);
            }
            finally
            {
                if (tomado) System.Threading.Monitor.Exit(_operacionEnCurso);
            }
        }

        public void RegistrarFalloAutomatico(OrigenBackup origen, ResultadoBackupAutomatico r)
        {
            try
            {
                _bitacora.Registrar("Backup automático",
                    $"{BE.ActividadesBitacora.BackupAutomaticoFallidoPrefijo}{BE.ActividadesBitacora.SufijoOrigenBackup(origen.ToString())} {r.Ruta}: {r.Error}",
                    BE.Criticidad.Alta);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("[Backup.RegistrarFalloAutomatico] " + ex.Message);
            }
        }

        private static ResultadoBackupAutomatico _avisoLogin;

        public static void GuardarAvisoLogin(ResultadoBackupAutomatico r)
            => _avisoLogin = r != null && r.Estado == EstadoBackupAutomatico.Fallido ? r : null;

        public static ResultadoBackupAutomatico TomarAvisoLogin()
        {
            var r = _avisoLogin;
            _avisoLogin = null;
            return r;
        }

        public DateTime? ObtenerFechaBackup(string rutaArchivo)
        {
            if (EsCifrado(rutaArchivo) && File.Exists(rutaArchivo))
                return FechaBackupCifrado(rutaArchivo, DateTime.Now);
            return _dal.ObtenerFechaBackup(rutaArchivo);
        }

        private static readonly Regex MarcaFechaEnNombre = new Regex(@"(?:^|_)(\d{14})(?=_|$)");

        public static DateTime FechaBackupCifrado(string rutaArchivo, DateTime ahora)
        {
            DateTime escritura = File.GetLastWriteTime(rutaArchivo);
            string nombre = Path.GetFileNameWithoutExtension(rutaArchivo) ?? string.Empty;

            Match marca = MarcaFechaEnNombre.Match(nombre);
            if (marca.Success &&
                DateTime.TryParseExact(marca.Groups[1].Value, "yyyyMMddHHmmss", CultureInfo.InvariantCulture,
                                       DateTimeStyles.None, out DateTime fechaNombre))
                return fechaNombre;

            if (EsAutomatico(nombre))
            {
                int dia = Array.IndexOf(DiasSemana, nombre.Substring(PrefijoAutomatico.Length).ToLowerInvariant());
                if (dia >= 0)
                {
                    bool escrituraValida = escritura <= ahora;
                    DateTime diaDelNombre = (escrituraValida ? escritura : ahora).Date;
                    while ((int)diaDelNombre.DayOfWeek != dia) diaDelNombre = diaDelNombre.AddDays(-1);
                    if (escrituraValida && escritura < diaDelNombre.AddDays(2)) return escritura;
                    return diaDelNombre;
                }
            }

            return escritura;
        }

        public List<BE.CambioPosterior> ObtenerCambiosDesde(DateTime? fechaBackup)
        {
            if (!fechaBackup.HasValue) return new List<BE.CambioPosterior>();
            return _dal.ContarCambiosPosterioresA(fechaBackup.Value);
        }

        public static bool EsCifrado(string rutaArchivo)
        {
            return !string.IsNullOrEmpty(rutaArchivo) &&
                   rutaArchivo.EndsWith(ExtensionCifrada, StringComparison.OrdinalIgnoreCase);
        }

        public static bool RequiereContrasena(string rutaArchivo)
            => EsCifrado(rutaArchivo) && !Seguridad.CifradorArchivos.UsaClaveEquipo(rutaArchivo);

        public void RestaurarBackup(string modulo, string rutaArchivo, string claveCifrado = null)
        {
            ValidarAdministrador();
            lock (_operacionEnCurso)
                RestaurarBackupSinBloqueo(modulo, rutaArchivo, claveCifrado);
        }

        public const string RestauracionFallidaPrefijo = BE.ActividadesBitacora.RestauracionFallidaPrefijo;

        private void RestaurarBackupSinBloqueo(string modulo, string rutaArchivo, string claveCifrado)
        {
            bool sinVerificacion;
            try
            {
                sinVerificacion = RestaurarArchivo(rutaArchivo, claveCifrado);
            }
            catch (Exception ex)
            {
                RegistrarFalloRestauracion(modulo, rutaArchivo, claveCifrado, ex);
                throw;
            }

            _bitacora.Registrar(modulo,
                $"{BE.ActividadesBitacora.BaseDeDatosRestauradaPrefijo}'{Path.GetFileName(rutaArchivo)}'",
                BE.Criticidad.Alta);
            if (sinVerificacion)
                _bitacora.Registrar(modulo,
                    $"{BE.ActividadesBitacora.BackupSinVerificacionPrefijo}'{Path.GetFileName(rutaArchivo)}'",
                    BE.Criticidad.Alta);
        }

        private void RegistrarFalloRestauracion(string modulo, string rutaArchivo, string claveCifrado, Exception ex)
        {
            try
            {
                string motivo = ex.Message ?? string.Empty;
                if (!string.IsNullOrEmpty(claveCifrado))
                    motivo = motivo.Replace(claveCifrado, "***");
                string actividad = $"{RestauracionFallidaPrefijo}'{Path.GetFileName(rutaArchivo ?? string.Empty)}': {motivo}";
                _bitacora.Registrar(modulo, actividad, BE.Criticidad.Alta);
            }
            catch (Exception exBitacora)
            {
                System.Diagnostics.Trace.TraceError("[Backup.RegistrarFalloRestauracion] " + exBitacora.Message);
            }
        }

        private bool RestaurarArchivo(string rutaArchivo, string claveCifrado)
        {
            bool sinVerificacion = false;
            if (EsCifrado(rutaArchivo))
            {
                string tempPlano = Path.Combine(DAL.Backup.DirectorioTempSeguro(), $"WF_restore_{Guid.NewGuid():N}.bak");
                try
                {
                    Seguridad.FormatoArchivoCifrado formato = Seguridad.FormatoArchivoCifrado.V2Autenticado;
                    try
                    {
                        if (Seguridad.CifradorArchivos.UsaClaveEquipo(rutaArchivo))
                            DescifrarAutomatico(rutaArchivo, tempPlano);
                        else
                            formato = Seguridad.CifradorArchivos.Descifrar(rutaArchivo, tempPlano, claveCifrado);
                    }
                    catch (Seguridad.ArchivoCifradoAlteradoException)
                    {
                        throw new BE.AppException("err.bll.backup.alterado",
                            "El backup fue alterado o está incompleto: no pasó la verificación de integridad y no se restauró.");
                    }
                    catch (CryptographicException)
                    {
                        throw new BE.AppException("err.bll.backup.clave_invalida",
                            "La contraseña del backup es incorrecta o el archivo está dañado.");
                    }
                    sinVerificacion = formato == Seguridad.FormatoArchivoCifrado.V1SinAutenticacion;
                    _dal.RestaurarBackup(tempPlano);
                }
                finally
                {
                    if (File.Exists(tempPlano)) try { File.Delete(tempPlano); } catch { }
                }
            }
            else
            {
                _dal.RestaurarBackup(rutaArchivo);
            }
            return sinVerificacion;
        }

        private static void DescifrarAutomatico(string rutaArchivo, string tempPlano)
        {
            byte[] clave;
            try
            {
                clave = Seguridad.ClaveEquipo.Leer(Seguridad.ClaveEquipo.BackupAutomatico);
            }
            catch (Seguridad.ClaveEquipoException ex)
            {
                throw new BE.AppException("err.bll.backup.sin_clave_equipo",
                    "Este backup automático se cifró con la clave de este equipo y la clave no está disponible: " +
                    "no se puede restaurar. Use un backup manual (con contraseña).\n\n{0}", ex.Message);
            }
            try
            {
                Seguridad.CifradorArchivos.DescifrarConClaveEquipo(rutaArchivo, tempPlano, clave);
            }
            catch (Seguridad.ArchivoCifradoAlteradoException) { throw; }
            catch (CryptographicException)
            {
                throw new BE.AppException("err.bll.backup.otro_equipo",
                    "Este backup automático se generó en otro equipo: solo se puede restaurar en el equipo que lo generó.");
            }
            finally
            {
                Array.Clear(clave, 0, clave.Length);
            }
        }

        public void EliminarBackup(string modulo, string rutaArchivo)
        {
            ValidarAdministrador();
            string extension = Path.GetExtension(rutaArchivo ?? "");
            if (!EstaDentroDeCarpetaBackups(rutaArchivo) ||
                !(extension.Equals(".bak", StringComparison.OrdinalIgnoreCase) ||
                  extension.Equals(ExtensionCifrada, StringComparison.OrdinalIgnoreCase)))
                throw new BE.AppException("err.bll.backup.fuera_de_carpeta",
                    "Solo se pueden eliminar archivos de backup de la carpeta de backups del sistema.");
            if (!File.Exists(rutaArchivo))
                throw new FileNotFoundException("El archivo de backup no existe.", rutaArchivo);

            string filename = Path.GetFileName(rutaArchivo);
            File.Delete(rutaArchivo);
            _bitacora.Registrar(modulo,
                $"{BE.ActividadesBitacora.BackupEliminadoPrefijo}'{filename}'",
                BE.Criticidad.Alta);
        }

        private static readonly string[] PrefijosConocidos = { "WardrobeFlow_Backup_", "WardrobeFlow_Inicial_", PrefijoPrevioDemo };

        public string ExtraerAutorDeNombre(string nombreArchivo)
        {
            if (EsAutomatico(nombreArchivo)) return "sistema (automático)";

            string prefix = PrefijosConocidos.FirstOrDefault(p => nombreArchivo.StartsWith(p));
            if (prefix == null || nombreArchivo.Length <= prefix.Length + 15)
                return "-";

            string rest = nombreArchivo.Substring(prefix.Length);
            bool isNewFormat = rest.Length >= 15
                && rest.Substring(0, 14).All(char.IsDigit)
                && rest[14] == '_';

            if (!isNewFormat) return "-";

            return Path.GetFileNameWithoutExtension(rest.Substring(15));
        }
    }

    public enum OrigenBackup { Manual, Inicial, Login, Programado, PrevioDemo }

    public enum EstadoBackupAutomatico { Realizado, Salteado, Fallido }

    public class ResultadoBackupAutomatico
    {
        public EstadoBackupAutomatico Estado { get; private set; }
        public string Ruta   { get; private set; }
        public string Motivo { get; private set; }
        public string Error  { get; private set; }

        public static ResultadoBackupAutomatico Realizado(string ruta)
            => new ResultadoBackupAutomatico { Estado = EstadoBackupAutomatico.Realizado, Ruta = ruta };
        public static ResultadoBackupAutomatico Salteado(string motivo)
            => new ResultadoBackupAutomatico { Estado = EstadoBackupAutomatico.Salteado, Motivo = motivo };
        public static ResultadoBackupAutomatico Fallido(string ruta, string error)
            => new ResultadoBackupAutomatico { Estado = EstadoBackupAutomatico.Fallido, Ruta = ruta, Error = error };
    }
}
