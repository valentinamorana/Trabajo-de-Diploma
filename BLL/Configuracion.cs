using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace BLL
{
    public class ResultadoIntegridad
    {
        public List<string> FilasCorruptas { get; set; } = new List<string>();
        public int? DvvAlmacenado  { get; set; }
        public int  DvvCalculado   { get; set; }
        public bool HayDvhInvalido { get; set; }
        public bool HayDvvInvalido { get; set; }
        public string ErrorTecnico { get; set; }

        public string MensajeES
        {
            get
            {
                if (ErrorTecnico != null) return $"Advertencia al verificar integridad DV:\n{ErrorTecnico}";
                var sb = new StringBuilder();
                sb.AppendLine("ALERTA DE INTEGRIDAD: Tabla Usuario");
                sb.AppendLine(new string('─', 50));
                sb.AppendLine();
                if (HayDvhInvalido)
                {
                    sb.AppendLine($"Se detectaron {FilasCorruptas.Count} fila(s) con DVH inválido:");
                    foreach (var f in FilasCorruptas) sb.AppendLine($"  • Usuario {f}");
                    sb.AppendLine();
                }
                if (HayDvvInvalido)
                {
                    sb.AppendLine("El DVV de la tabla no coincide con el valor almacenado.");
                    sb.AppendLine($"  Almacenado: {(DvvAlmacenado?.ToString() ?? "-")}  |  Calculado: {DvvCalculado}");
                    sb.AppendLine();
                }
                sb.AppendLine("Posibles causas: modificación directa en la base de datos,");
                sb.AppendLine("restauración parcial de backup o error en la migración.");
                sb.AppendLine();
                sb.AppendLine("Para restaurar la integridad, un Administrador debe:");
                sb.AppendLine("  1. Revisar los registros alterados en SQL Server.");
                sb.AppendLine("  2. Corregir los valores afectados manualmente.");
                sb.AppendLine("  3. Ejecutar el recálculo de DVH/DVV desde Administrar → Usuarios.");
                return sb.ToString();
            }
        }
    }

    public static class OrigenVerificacion
    {
        public const string Arranque       = "Arranque";
        public const string Operacion      = "Operacion";
        public const string Manual         = "Manual";
        public const string Timer          = "Timer";
        public const string Inicializacion = "Inicializacion";
    }

    public class ResultadoDiagnostico
    {
        public bool   Integro          { get; set; }
        public int?   DVVAlmacenado    { get; set; }
        public int    DVVCalculado     { get; set; }
        public List<BE.FilaUsuarioDV> FilasRotas { get; set; } = new List<BE.FilaUsuarioDV>();
        public List<string> TablasAdicionalesCorruptas { get; set; } = new List<string>();
    }

    public class Configuracion
    {
        public static bool VerificarConexionDAL(out string mensajeError)
        {
            mensajeError = null;
            Exception error;
            try
            {
                if (DAL.Acceso.GetInstance().VerificarConexion(out error)) return true;
            }
            catch (Exception ex) { error = ex; }

            int? numero = NumeroErrorSql(error);
            var causa = ClasificarErrorConexion(numero, error);
            System.Diagnostics.Trace.TraceError(
                $"[Configuracion.VerificarConexionDAL] Causa: {causa}; SqlException.Number: {(numero.HasValue ? numero.ToString() : "-")}; " +
                $"servidor '{ServidorConfigurado()}'; {error?.GetType().Name}: {error?.Message}");
            mensajeError = MensajeErrorConexion(causa, numero, error?.Message, ServidorConfigurado(), BaseDeDatosConfigurada(),
                RutaConfiguracion(), TextoPrevioALaConexion);
            return false;
        }

        public static string TituloErrorConexion() => TextoPrevioALaConexion("conexion.error.titulo", "Error de conexión");

        private static string TextoPrevioALaConexion(string clave, string respaldo)
        {
            try
            {
                var textos = Servicios.Multiidioma.Traductor.ObtenerTraduccionesHardcode(IdiomaPrevioALaConexion());
                return textos != null && textos.ContainsKey(clave) && !string.IsNullOrWhiteSpace(textos[clave].Texto) ? textos[clave].Texto : respaldo;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("[Configuracion] " + ex.Message);
                return respaldo;
            }
        }

        public enum CausaConexion
        {
            BaseInexistente,
            SinPermiso,
            ServidorNoResponde,
            Otra
        }

        public static readonly IReadOnlyCollection<int> NumerosServidorNoResponde = new[] { -2, -1, 2, 53, 258, 26 };

        public static CausaConexion ClasificarErrorConexion(int? numeroSql, Exception error = null)
        {
            var numeros = new List<int>();
            if (numeroSql.HasValue) numeros.Add(numeroSql.Value);
            numeros.AddRange(NumerosErrorSql(error));
            if (numeros.Contains(4060)) return CausaConexion.BaseInexistente;
            if (numeros.Contains(18456) || numeros.Contains(18452)) return CausaConexion.SinPermiso;
            foreach (int n in numeros)
                if (System.Linq.Enumerable.Contains(NumerosServidorNoResponde, n)) return CausaConexion.ServidorNoResponde;
            return CausaConexion.Otra;
        }

        public static int? NumeroErrorSql(Exception error)
        {
            foreach (int n in NumerosErrorSql(error)) return n;
            return null;
        }

        private static IEnumerable<int> NumerosErrorSql(Exception error)
        {
            for (var e = error; e != null; e = e.InnerException)
                if (e is System.Data.SqlClient.SqlException sql)
                {
                    if (sql.Errors != null && sql.Errors.Count > 0)
                        foreach (System.Data.SqlClient.SqlError err in sql.Errors) yield return err.Number;
                    else yield return sql.Number;
                }
        }

        public static bool EsLocalDb(string servidor) =>
            !string.IsNullOrEmpty(servidor) && servidor.IndexOf("(localdb)", StringComparison.OrdinalIgnoreCase) >= 0;

        public static string MensajeErrorConexion(CausaConexion causa, int? numero, string detalle, string servidor, string baseDatos,
                                                  string rutaConfiguracion, Func<string, string, string> T)
        {
            T = T ?? ((k, fb) => fb);
            string srv = string.IsNullOrWhiteSpace(servidor) ? "?" : servidor;
            string bd = string.IsNullOrWhiteSpace(baseDatos) ? "WardrobeFlowDB" : baseDatos;
            string cuerpo;
            switch (causa)
            {
                case CausaConexion.BaseInexistente:
                    cuerpo = Formato(T("conexion.error.base",
                        "La base de datos '{1}' no existe en el servidor '{0}'. Instale WardrobeFlow (o reinstálelo) para crearla, o elija en la instalación el servidor donde está la base."),
                        srv, bd);
                    break;
                case CausaConexion.SinPermiso:
                    cuerpo = Formato(T("conexion.error.permiso",
                        "El servidor '{0}' rechazó el inicio de sesión: su usuario de Windows no tiene permiso sobre la base '{1}'. Pida acceso al administrador del servidor de SQL Server."),
                        srv, bd);
                    break;
                case CausaConexion.ServidorNoResponde:
                    cuerpo = EsLocalDb(srv)
                        ? Formato(T("conexion.error.localdb",
                            "La instancia LocalDB '{0}' no responde. LocalDB se inicia sola al conectarse; si no lo hace, abra una consola y ejecute: sqllocaldb start MSSQLLocalDB. Verifique también que SQL Server Express LocalDB esté instalado."),
                            srv, bd)
                        : Formato(T("conexion.error.servidor",
                            "El servidor '{0}' no responde: no se encuentra en la red o el servicio de SQL Server está detenido. Para iniciarlo: Windows + R → services.msc → «SQL Server (SQLEXPRESS)» (o el de su instancia) → Iniciar. Verifique también el nombre del servidor."),
                            srv, bd);
                    break;
                default:
                    cuerpo = Formato(T("conexion.error.otro",
                        "No se pudo conectar a la base de datos en el servidor '{0}'. Verifique que SQL Server esté en ejecución. (Error {2}: {3})"),
                        srv, bd, numero.HasValue ? numero.Value.ToString() : "-", detalle ?? "-");
                    break;
            }
            return cuerpo + "\n\n" + Formato(T("conexion.ayuda.cadena",
                "La cadena de conexión 'WardrobeFlowDB' está en:\n{0}\n(o reinstale WardrobeFlow y elija otra instancia de SQL Server)."), rutaConfiguracion ?? "?");
        }

        private static string Formato(string plantilla, params object[] args)
        {
            try { return string.Format(plantilla, args); }
            catch (FormatException) { return plantilla; }
        }

        public static Servicios.Multiidioma.Idioma IdiomaPrevioALaConexion(System.Globalization.CultureInfo cultura = null)
        {
            string codigo = (cultura ?? System.Globalization.CultureInfo.CurrentUICulture).TwoLetterISOLanguageName;
            foreach (var i in Servicios.Multiidioma.Traductor.ObtenerIdiomasHardcode())
                if (string.Equals(i.Id, codigo, StringComparison.OrdinalIgnoreCase)) return i;
            return Servicios.Multiidioma.Traductor.ObtenerIdiomaDefault();
        }

        private static string RutaConfiguracion() => AppDomain.CurrentDomain.SetupInformation.ConfigurationFile;

        public static string ServidorConfigurado()
        {
            try
            {
                var entry = System.Configuration.ConfigurationManager.ConnectionStrings["WardrobeFlowDB"];
                return entry == null ? "?" : new System.Data.SqlClient.SqlConnectionStringBuilder(entry.ConnectionString).DataSource;
            }
            catch { return "?"; }
        }

        public static string BaseDeDatosConfigurada()
        {
            try
            {
                var entry = System.Configuration.ConfigurationManager.ConnectionStrings["WardrobeFlowDB"];
                return entry == null ? "?" : new System.Data.SqlClient.SqlConnectionStringBuilder(entry.ConnectionString).InitialCatalog;
            }
            catch { return "?"; }
        }

        public static bool IntegridadComprometida { get; internal set; }

        private sealed class TablaProtegida
        {
            public string Nombre;
            public Func<List<BE.FilaDV>> ObtenerFilas;
            public Action RecalcularTodo;
        }

        private static List<TablaProtegida> TablasAdicionales()
        {
            var dv = new DAL.DigitoVerificador();
            var pedido = new DAL.Pedido();
            var permiso = new DAL.Permiso();
            return new List<TablaProtegida>
            {
                new TablaProtegida { Nombre = DAL.Cliente.DV_Tabla,
                    ObtenerFilas   = () => dv.ObtenerFilas(DAL.Cliente.DV_Tabla, DAL.Cliente.DV_Pk, DAL.Cliente.DV_Columnas),
                    RecalcularTodo = () => dv.RecalcularTabla(DAL.Cliente.DV_Tabla, DAL.Cliente.DV_Pk, DAL.Cliente.DV_Columnas) },
                new TablaProtegida { Nombre = DAL.Empleado.DV_Tabla,
                    ObtenerFilas   = () => dv.ObtenerFilas(DAL.Empleado.DV_Tabla, DAL.Empleado.DV_Pk, DAL.Empleado.DV_Columnas),
                    RecalcularTodo = () => dv.RecalcularTabla(DAL.Empleado.DV_Tabla, DAL.Empleado.DV_Pk, DAL.Empleado.DV_Columnas) },
                new TablaProtegida { Nombre = DAL.Contratacion.DV_Tabla,
                    ObtenerFilas   = () => dv.ObtenerFilas(DAL.Contratacion.DV_Tabla, DAL.Contratacion.DV_Pk, DAL.Contratacion.DV_Columnas),
                    RecalcularTodo = () => dv.RecalcularTabla(DAL.Contratacion.DV_Tabla, DAL.Contratacion.DV_Pk, DAL.Contratacion.DV_Columnas) },
                new TablaProtegida { Nombre = DAL.Pedido.DV_Tabla,
                    ObtenerFilas   = () => pedido.ObtenerFilasDV(),
                    RecalcularTodo = () => pedido.RecalcularDV() },
                new TablaProtegida { Nombre = DAL.Permiso.DV_TablaRelacion,
                    ObtenerFilas   = () => permiso.ObtenerFilasDVRelacion(),
                    RecalcularTodo = () => permiso.RecalcularDVRelaciones() },
            };
        }

        internal const int LecturasVerificacion = 3;
        internal static int PausaEntreLecturasMs = 250;

        internal static (List<int> Rotas, int DvvCalculado, bool DvvOk) CompararReleyendo(
            Action releer, Func<(List<int> Rotas, int DvvCalculado, bool DvvOk)> comparar)
        {
            var cmp = comparar();
            for (int i = 1; i < LecturasVerificacion && (cmp.Rotas.Count > 0 || !cmp.DvvOk); i++)
            {
                System.Threading.Thread.Sleep(PausaEntreLecturasMs);
                releer();
                cmp = comparar();
            }
            return cmp;
        }

        internal static (List<int> Rotas, int DvvCalculado, bool DvvOk) Comparar(
            IList<string[]> campos, IList<int?> dvhAlmacenados, int? dvvAlmacenado, Seguridad.ICalculadorDV svc)
        {
            var rotas = new List<int>();
            var dvhs  = new List<int>(campos.Count);
            for (int i = 0; i < campos.Count; i++)
            {
                int calc = svc.CalcularDVH(campos[i]);
                dvhs.Add(calc);
                if (dvhAlmacenado(dvhAlmacenados, i) != calc) rotas.Add(i);
            }
            int dvv = svc.CalcularDVV(dvhs);
            return (rotas, dvv, dvvAlmacenado.HasValue && dvvAlmacenado.Value == dvv);
        }

        private static int? dvhAlmacenado(IList<int?> l, int i) => l[i];

        internal static bool CorrespondeInicializar(bool pendiente, int? dvvAlmacenado, IEnumerable<int?> dvhs)
        {
            if (!pendiente || dvvAlmacenado.HasValue) return false;
            foreach (var d in dvhs) if (d.HasValue && d.Value != 0) return false;
            return true;
        }

        public static bool VerificarIntegridadDV(out ResultadoIntegridad resultado,
                                                 string origen = OrigenVerificacion.Arranque)
        {
            resultado = null;
            try
            {
                var dvDAL = new DAL.DigitoVerificador();
                var svc   = Seguridad.CalculadorDV.Crear();

                string formato = dvDAL.ObtenerParametro(DAL.DigitoVerificador.ClaveFormato);
                if (formato != DAL.DigitoVerificador.FormatoActual.ToString())
                {
                    resultado = new ResultadoIntegridad
                    {
                        HayDvhInvalido = true,
                        FilasCorruptas = new List<string>
                        {
                            $"Formato de dígitos verificadores de la base: '{formato ?? "(sin marca)"}'; " +
                            $"esta versión requiere el formato {DAL.DigitoVerificador.FormatoActual}. " +
                            "Ejecute el instalador (script de la base) antes de usar el sistema."
                        }
                    };
                    LogearVerificacion("Formato DV", null, 0, false, 1, origen);
                    IntegridadComprometida = true;
                    return false;
                }

                bool pendiente = dvDAL.ObtenerParametro(DAL.DigitoVerificador.ClavePendiente) == "1";
                var corruptas = new List<string>();
                var inicializadas = new List<string>();

                var filas = dvDAL.ObtenerFilasUsuario();
                int? dvvUsuario = dvDAL.ObtenerDVV("Usuario");
                int dvvUsuarioCalc = 0;
                bool dvhUsuarioOk = true, dvvUsuarioOk = true;
                if (CorrespondeInicializar(pendiente, dvvUsuario, filas.ConvertAll(f => f.DVHAlmacenado)))
                {
                    RecalcularTodoDV(dvDAL, svc, filas);
                    inicializadas.Add("Usuario");
                    LogearVerificacion("Usuario", dvDAL.ObtenerDVV("Usuario"), dvDAL.ObtenerDVV("Usuario") ?? 0, true, 0, OrigenVerificacion.Inicializacion);
                }
                else
                {
                    var cmp = CompararReleyendo(
                        () => { filas = dvDAL.ObtenerFilasUsuario(); dvvUsuario = dvDAL.ObtenerDVV("Usuario"); },
                        () => Comparar(filas.ConvertAll(f => f.CamposParaDVH()), filas.ConvertAll(f => f.DVHAlmacenado), dvvUsuario, svc));
                    foreach (int i in cmp.Rotas) corruptas.Add($"Usuario '{filas[i].Username}' (ID {filas[i].Id})");
                    dvvUsuarioCalc = cmp.DvvCalculado;
                    dvhUsuarioOk   = cmp.Rotas.Count == 0;
                    dvvUsuarioOk   = cmp.DvvOk;
                    if (!dvvUsuarioOk) corruptas.Add(dvvUsuario.HasValue ? "Usuario (DVV)" : "Usuario (DVV ausente)");
                    LogearVerificacion("Usuario", dvvUsuario, dvvUsuarioCalc, dvhUsuarioOk && dvvUsuarioOk,
                                       cmp.Rotas.Count, origen);
                    if (dvhUsuarioOk && dvvUsuarioOk) SeedEspejoSiVacio(filas);
                }

                foreach (var t in TablasAdicionales())
                    VerificarUnaTabla(dvDAL, svc, t, pendiente, corruptas, inicializadas, origen);

                if (inicializadas.Count > 0)
                    RegistrarInicializacion(inicializadas);

                if (pendiente && corruptas.Count == 0)
                    dvDAL.GuardarParametro(DAL.DigitoVerificador.ClavePendiente, "0");

                if (corruptas.Count == 0)
                {
                    IntegridadComprometida = false;
                    return true;
                }

                resultado = new ResultadoIntegridad
                {
                    FilasCorruptas = corruptas,
                    DvvAlmacenado  = dvvUsuario,
                    DvvCalculado   = dvvUsuarioCalc,
                    HayDvhInvalido = true,
                    HayDvvInvalido = !dvvUsuarioOk
                };
                IntegridadComprometida = true;
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError($"[Configuracion.VerificarIntegridadDV] {ex.Message}");
                resultado = new ResultadoIntegridad
                {
                    HayDvhInvalido = true,
                    FilasCorruptas = new List<string> { "Error técnico al verificar la integridad: " + ex.Message },
                    DvvAlmacenado  = null,
                    DvvCalculado   = 0,
                    ErrorTecnico   = ex.Message
                };
                IntegridadComprometida = true;
                return false;
            }
        }

        private static void VerificarUnaTabla(DAL.DigitoVerificador dvDAL, Seguridad.ICalculadorDV svc,
            TablaProtegida t, bool pendiente, List<string> corruptas, List<string> inicializadas, string origen)
        {
            var filas = t.ObtenerFilas();
            int? dvvAlm = dvDAL.ObtenerDVV(t.Nombre);

            if (CorrespondeInicializar(pendiente, dvvAlm, filas.ConvertAll(f => f.DVHAlmacenado)))
            {
                t.RecalcularTodo();
                inicializadas.Add(t.Nombre);
                int? dvvNuevo = dvDAL.ObtenerDVV(t.Nombre);
                LogearVerificacion(t.Nombre, dvvNuevo, dvvNuevo ?? 0, true, 0, OrigenVerificacion.Inicializacion);
                return;
            }

            var cmp = CompararReleyendo(
                () => { filas = t.ObtenerFilas(); dvvAlm = dvDAL.ObtenerDVV(t.Nombre); },
                () => Comparar(filas.ConvertAll(f => f.Campos), filas.ConvertAll(f => f.DVHAlmacenado), dvvAlm, svc));
            foreach (int i in cmp.Rotas) corruptas.Add(filas[i].Descripcion + " (DVH)");
            if (!cmp.DvvOk) corruptas.Add(t.Nombre + (dvvAlm.HasValue ? " (DVV)" : " (DVV ausente)"));
            int rotas = cmp.Rotas.Count + (cmp.DvvOk ? 0 : 1);
            LogearVerificacion(t.Nombre, dvvAlm, cmp.DvvCalculado, rotas == 0, rotas, origen);
        }

        private static void RegistrarInicializacion(List<string> tablas)
        {
            try
            {
                FabricaBitacora().RegistrarSinSesion(
                    modulo:     "Integridad de Datos",
                    actividad:  "Inicialización de Dígitos Verificadores",
                    criticidad: BE.Criticidad.Alta,
                    detalle:    "El instalador dejó pendiente la inicialización de los dígitos verificadores " +
                                $"(formato {DAL.DigitoVerificador.FormatoActual}). Se calcularon para: " +
                                string.Join(", ", tablas) + $" a las {DateTime.Now:HH:mm:ss}.");
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceError("[Configuracion] " + ex.Message); }
        }

        private static Servicios.IRegistroBitacora FabricaBitacora() => Servicios.FabricaBitacora.CrearSistema();

        internal static Func<bool> VerificadorIntegridadUsuarios =
            () => VerificarIntegridadDV(out ResultadoIntegridad _, OrigenVerificacion.Operacion);

        public static void AsegurarIntegridadUsuarios()
        {
            if (!VerificadorIntegridadUsuarios())
                throw new BE.AppException("err.bll.integridad.revisar",
                    "Operación cancelada: se detectó una posible manipulación de los datos de usuarios " +
                    "(dígito verificador inválido). Use Administrar → Sistema → Diagnóstico de Integridad " +
                    "para revisarla y repararla antes de continuar.");
        }

        internal const string MarcaAdmin2   = "SeedAdmin2";
        internal const string MarcaClaves   = "SeedClavesEmergencia";

        public static string SeedAdminSecundario()
        {
            const string Username = "admin2";
            try
            {
                var dv = new DAL.DigitoVerificador();
                if (dv.ObtenerParametro(MarcaAdmin2) != null) return null;

                var usuarioDAL = new DAL.Usuario();
                if (usuarioDAL.ObtenerPorUsername(Username) != null)
                {
                    dv.GuardarParametro(MarcaAdmin2, "existente");
                    return null;
                }

                string contrasena    = Servicios.GeneradorCredenciales.GenerarContrasena();
                string claveHasheada = Seguridad.Encriptador.Hash(contrasena);
                usuarioDAL.Alta(Username, claveHasheada, BE.Roles.Administrador);
                dv.GuardarParametro(MarcaAdmin2, DateTime.Now.ToString("s"));

                string ruta = Servicios.GeneradorCredenciales.ExportarCredenciales(Username, contrasena);
                FabricaBitacora().RegistrarSinSesion(
                    modulo:     "Arranque",
                    actividad:  "Alta del administrador de respaldo (admin2)",
                    criticidad: BE.Criticidad.Alta,
                    detalle:    $"Primer arranque: se creó 'admin2' y sus credenciales se exportaron a '{ruta}' " +
                                $"(acceso restringido al usuario de Windows {Environment.UserName}) a las {DateTime.Now:HH:mm:ss}.");
                return ruta;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError($"[Configuracion.SeedAdminSecundario] {ex.Message}");
                return null;
            }
        }

        public static string SeedClavesEmergencia()
        {
            try
            {
                var dv = new DAL.DigitoVerificador();
                if (dv.ObtenerParametro(MarcaClaves) != null) return null;

                if (new DAL.ClaveRecuperacion().ContarTotal() > 0)
                {
                    dv.GuardarParametro(MarcaClaves, "existente");
                    return null;
                }

                string ruta = RecuperacionAdmin.GenerarClavesEmergencia(10);
                dv.GuardarParametro(MarcaClaves, DateTime.Now.ToString("s"));
                FabricaBitacora().RegistrarSinSesion(
                    modulo:     "Arranque",
                    actividad:  "Generación del set inicial de claves de emergencia",
                    criticidad: BE.Criticidad.Alta,
                    detalle:    $"Primer arranque: se generaron 10 claves de emergencia exportadas a '{ruta}' " +
                                $"(acceso restringido al usuario de Windows {Environment.UserName}) a las {DateTime.Now:HH:mm:ss}.");
                return ruta;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError($"[Configuracion.SeedClavesEmergencia] {ex.Message}");
                return null;
            }
        }

        public static ResultadoDiagnostico ObtenerDiagnostico()
        {
            var dvDAL = new DAL.DigitoVerificador();
            var svc   = Seguridad.CalculadorDV.Crear();
            var filas = dvDAL.ObtenerFilasUsuario();
            bool pendiente = dvDAL.ObtenerParametro(DAL.DigitoVerificador.ClavePendiente) == "1";
            bool formatoOk = dvDAL.ObtenerParametro(DAL.DigitoVerificador.ClaveFormato)
                             == DAL.DigitoVerificador.FormatoActual.ToString();

            int? dvvAlmacenado = dvDAL.ObtenerDVV("Usuario");
            var cmp = CompararReleyendo(
                () => { filas = dvDAL.ObtenerFilasUsuario(); dvvAlmacenado = dvDAL.ObtenerDVV("Usuario"); },
                () => Comparar(filas.ConvertAll(f => f.CamposParaDVH()), filas.ConvertAll(f => f.DVHAlmacenado), dvvAlmacenado, svc));
            var rotas = cmp.Rotas.ConvertAll(i => filas[i]);

            var adicionales = new List<string>();
            foreach (var t in TablasAdicionales())
            {
                List<BE.FilaDV> ft;
                try { ft = t.ObtenerFilas(); }
                catch { adicionales.Add(t.Nombre); continue; }
                int? dvv = dvDAL.ObtenerDVV(t.Nombre);
                if (CorrespondeInicializar(pendiente, dvv, ft.ConvertAll(f => f.DVHAlmacenado))) continue;
                (List<int> Rotas, int DvvCalculado, bool DvvOk) c;
                try
                {
                    c = CompararReleyendo(
                        () => { ft = t.ObtenerFilas(); dvv = dvDAL.ObtenerDVV(t.Nombre); },
                        () => Comparar(ft.ConvertAll(f => f.Campos), ft.ConvertAll(f => f.DVHAlmacenado), dvv, svc));
                }
                catch { adicionales.Add(t.Nombre); continue; }
                if (c.Rotas.Count > 0 || !c.DvvOk) adicionales.Add(t.Nombre);
            }

            bool usuarioPendiente = CorrespondeInicializar(pendiente, dvvAlmacenado, filas.ConvertAll(f => f.DVHAlmacenado));
            bool usuarioOk = usuarioPendiente || (rotas.Count == 0 && cmp.DvvOk);
            if (!formatoOk) adicionales.Add("Formato DV");
            return new ResultadoDiagnostico
            {
                Integro       = usuarioOk && adicionales.Count == 0,
                DVVAlmacenado = dvvAlmacenado,
                DVVCalculado  = cmp.DvvCalculado,
                FilasRotas    = usuarioPendiente ? new List<BE.FilaUsuarioDV>() : rotas,
                TablasAdicionalesCorruptas = adicionales
            };
        }

        private static void ExigirAdminParaDV(string operacion)
        {
            if (!Seguridad.SessionManager.IsLoggedIn)
                throw new BE.AppException("err.bll.sesion_expirada",
                    "La sesión expiró. Vuelva a iniciar sesión.");

            var u = Seguridad.SessionManager.GetInstance().Usuario;
            if (u != null && u.EsAdministrador) return;

            try
            {
                FabricaBitacora().RegistrarSinSesion(
                    modulo:     "Integridad de Datos",
                    actividad:  "Acceso DENEGADO a Dígitos Verificadores",
                    criticidad: BE.Criticidad.Alta,
                    idUsuario:  u?.Id,
                    detalle:    $"El usuario '{u?.Username ?? "?"}' (rol '{u?.Perfil ?? "?"}') intentó ejecutar " +
                                $"'{operacion}' sin permiso de Administrador a las {DateTime.Now:HH:mm:ss}.");
            }
            catch { }

            throw new BE.AppException("err.bll.dv.sin_permiso",
                "No tiene permiso para ejecutar operaciones sobre los Dígitos Verificadores. " +
                "Esta acción es exclusiva del Administrador y quedó registrada.");
        }

        public static void RecalcularIntegridadDV()
        {
            ExigirAdminParaDV("Recalcular DV");
            var dvDAL = new DAL.DigitoVerificador();
            var svc   = Seguridad.CalculadorDV.Crear();
            RecalcularTodoDV(dvDAL, svc, dvDAL.ObtenerFilasUsuario());

            var tablas = new List<string> { "Usuario" };
            foreach (var t in TablasAdicionales())
            {
                t.RecalcularTodo();
                tablas.Add(t.Nombre);
            }
            dvDAL.GuardarParametro(DAL.DigitoVerificador.ClaveFormato, DAL.DigitoVerificador.FormatoActual.ToString());
            dvDAL.GuardarParametro(DAL.DigitoVerificador.ClavePendiente, "0");
            IntegridadComprometida = false;

            var u = Seguridad.SessionManager.GetInstance().Usuario;
            FabricaBitacora().RegistrarSinSesion(
                modulo:     "Integridad de Datos",
                actividad:  "Recálculo de Dígitos Verificadores",
                criticidad: BE.Criticidad.Alta,
                idUsuario:  u.Id,
                detalle:    $"{u.Username} ejecutó el recálculo de DVH/DVV ({string.Join(", ", tablas)}) " +
                            $"a las {DateTime.Now:HH:mm:ss}.");
        }

        private static void RecalcularTodoDV(DAL.DigitoVerificador dvDAL,
                                              Seguridad.ICalculadorDV svc,
                                              List<BE.FilaUsuarioDV> filas)
        {
            filas.Clear();
            filas.AddRange(dvDAL.RecalcularTablaUsuario());
            new DAL.EspejoUsuario().Reconstruir(filas);
        }

        public static void RecalcularUsuario()
        {
            ExigirAdminParaDV("Recalcular Usuario (DV)");
            var dvDAL = new DAL.DigitoVerificador();
            RecalcularTodoDV(dvDAL, Seguridad.CalculadorDV.Crear(), dvDAL.ObtenerFilasUsuario());
        }

        public static void ExigirAdminDV(string operacion) => ExigirAdminParaDV(operacion);

        private static void SeedEspejoSiVacio(List<BE.FilaUsuarioDV> filas)
        {
            try
            {
                var esp = new DAL.EspejoUsuario();
                if (filas != null && filas.Count > 0 && esp.ObtenerFilas().Count == 0)
                    esp.Reconstruir(filas);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError($"[Configuracion.SeedEspejoSiVacio] {ex.Message}");
            }
        }

        public static List<string> ObtenerTablasAdicionalesCorruptas()
        {
            return ObtenerDiagnostico().TablasAdicionalesCorruptas;
        }

        public static List<BE.HistorialIntegridad> ObtenerHistorialIntegridad(int n)
        {
            return new DAL.HistorialIntegridad().ObtenerUltimos(n);
        }

        public static void RegistrarVerificacionPeriodica(ResultadoDiagnostico diag)
        {
            if (!Seguridad.SessionManager.IsLoggedIn)
                throw new BE.AppException("err.bll.sesion_expirada", "La sesión expiró. Vuelva a iniciar sesión.");
            try
            {
                new DAL.HistorialIntegridad().Insertar(new BE.HistorialIntegridad
                {
                    NombreTabla    = "Usuario",
                    DVVAlmacenado  = diag.DVVAlmacenado,
                    DVVCalculado   = diag.DVVCalculado,
                    Resultado      = diag.Integro,
                    FilasCorruptas = diag.FilasRotas.Count + diag.TablasAdicionalesCorruptas.Count,
                    DisparadoPor   = OrigenVerificacion.Timer
                });
            }
            catch { }
        }

        private static readonly string RutaConfigRecordatorio =
            Path.Combine(Backup.CarpetaBackups, "recordatorio.cfg");

        private const int DiasRecordatorioDefault = 7;

        public static int ObtenerDiasRecordatorio()
        {
            try
            {
                if (File.Exists(RutaConfigRecordatorio) &&
                    int.TryParse(File.ReadAllText(RutaConfigRecordatorio).Trim(), out int d) && d > 0)
                    return d;
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceError("[Configuracion.ObtenerDiasRecordatorio] " + ex.Message); }
            return DiasRecordatorioDefault;
        }

        public static void GuardarDiasRecordatorio(int dias)
        {
            BLLHelper.ExigirAdministrador("err.bll.backup.sin_permiso",
                "Solo un Administrador puede configurar el recordatorio de backup.");
            try
            {
                string dir = Path.GetDirectoryName(RutaConfigRecordatorio);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(RutaConfigRecordatorio, dias.ToString());
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceError("[Configuracion.GuardarDiasRecordatorio] " + ex.Message); }
        }

        private static readonly string RutaConfigIntervaloBackup =
            Path.Combine(Backup.CarpetaBackups, "intervalo_backup_login.cfg");

        public const int IntervaloBackupLoginDefault = 60;
        public const int IntervaloBackupLoginMaximo  = 1440;

        public static int ObtenerIntervaloBackupLoginMinutos()
        {
            try
            {
                if (File.Exists(RutaConfigIntervaloBackup) &&
                    int.TryParse(File.ReadAllText(RutaConfigIntervaloBackup).Trim(), out int m) &&
                    m >= 0 && m <= IntervaloBackupLoginMaximo)
                    return m;
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceError("[Configuracion.ObtenerIntervaloBackupLoginMinutos] " + ex.Message); }
            return IntervaloBackupLoginDefault;
        }

        public static void GuardarIntervaloBackupLoginMinutos(int minutos)
        {
            BLLHelper.ExigirAdministrador("err.bll.backup.sin_permiso",
                "Solo un Administrador puede configurar el backup automático.");
            if (minutos < 0 || minutos > IntervaloBackupLoginMaximo)
                throw new BE.AppException("err.bll.backup.intervalo",
                    $"El intervalo debe estar entre 0 y {IntervaloBackupLoginMaximo} minutos.");
            int anterior = ObtenerIntervaloBackupLoginMinutos();
            Directory.CreateDirectory(Path.GetDirectoryName(RutaConfigIntervaloBackup));
            File.WriteAllText(RutaConfigIntervaloBackup, minutos.ToString());
            Servicios.FabricaBitacora.CrearSistema().Registrar("Backup",
                $"Intervalo del backup al iniciar sesión: {anterior} → {minutos} minutos", BE.Criticidad.Media);
        }

        private static void LogearVerificacion(string tabla, int? dvvAlm, int dvvCalc, bool resultado, int filasRotas, string origen)
        {
            try
            {
                new DAL.HistorialIntegridad().Insertar(new BE.HistorialIntegridad
                {
                    NombreTabla    = tabla,
                    DVVAlmacenado  = dvvAlm,
                    DVVCalculado   = dvvCalc,
                    Resultado      = resultado,
                    FilasCorruptas = filasRotas,
                    DisparadoPor   = origen
                });
            }
            catch { }
        }
    }
}
