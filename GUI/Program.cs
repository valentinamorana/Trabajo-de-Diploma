using System;
using System.Windows.Forms;

namespace GUI
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            var culturaNegocio = new System.Globalization.CultureInfo("es-AR", false);
            culturaNegocio.DateTimeFormat.ShortDatePattern = "dd/MM/yyyy";
            System.Globalization.CultureInfo.DefaultThreadCurrentCulture = culturaNegocio;
            System.Threading.Thread.CurrentThread.CurrentCulture         = culturaNegocio;

            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, a) => ManejarExcepcionGlobal(a.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, a) => ManejarExcepcionGlobal(a.ExceptionObject as Exception);

            if (!BLL.Configuracion.VerificarConexionDAL(out string errConexion))
            {
                MessageBox.Show(errConexion, BLL.Configuracion.TituloErrorConexion(), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            BLL.Backup.LimpiarTemporalesHuerfanos();

            InicializarIdiomaDesdeBD();

            bool integridadOk = BLL.Configuracion.VerificarIntegridadDV(out BLL.ResultadoIntegridad _);
            if (!integridadOk)
            {
                try
                {
                    new BLL.Bitacora().RegistrarSinSesion(
                        modulo:     "Arranque",
                        actividad:  "Integridad DV inválida detectada antes del Login",
                        criticidad: BE.Criticidad.Alta,
                        detalle:    "La verificación de dígitos verificadores (DVH/DVV) previa al Login " +
                                    "detectó una posible manipulación externa de la base. Se requiere que un " +
                                    "Administrador inicie sesión para reparar o restaurar el sistema.");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError(
                        "[Program] No se pudo auditar la falla de integridad de arranque: " + ex.Message);
                }
            }
            else
            {
                Servicios.Serializacion.RegistroErrores.SembrarEjemplos();

                string rutaAdmin2 = BLL.Configuracion.SeedAdminSecundario();
                if (rutaAdmin2 != null)
                    MessageBox.Show(
                        "Se creó el usuario administrador de respaldo 'admin2'.\n" +
                        "Sus credenciales fueron guardadas en:\n\n" + rutaAdmin2 +
                        "\n\nGuarde ese archivo en un lugar seguro.",
                        "Administrador de respaldo creado",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                BLL.Cliente.CifrarEmailsEnClaro();

                string rutaClaves = BLL.Configuracion.SeedClavesEmergencia();
                if (rutaClaves != null)
                    MessageBox.Show(
                        "Se generaron 10 claves de emergencia de un solo uso.\n" +
                        "Sirven para desbloquear una cuenta de Administrador bloqueada.\n\n" +
                        "Se guardaron en:\n" + rutaClaves +
                        "\n\nGuarde ese archivo en un lugar seguro.",
                        "Claves de emergencia generadas",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
            }

            using (var frmLogin = new Login())
            {
                if (frmLogin.ShowDialog() != DialogResult.OK)
                    return;

                if (!integridadOk)
                {
                    var usuario = BLL.Sesion.Usuario;

                    if (usuario == null || !usuario.EsAdministrador)
                    {
                        var t = Servicios.Multiidioma.Traductor.ObtenerTraducciones(
                                    Servicios.Multiidioma.GestorIdioma.IdiomaActual);
                        string Tx(string k, string fb) => t.ContainsKey(k) ? t[k].Texto : fb;
                        MessageBox.Show(
                            Tx("msg.mantenimiento.cuerpo",
                               "El sistema no está disponible en este momento por tareas de mantenimiento. Reintente más tarde o contacte al Administrador."),
                            Tx("msg.mantenimiento.titulo", "Sistema en mantenimiento"),
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                        new BLL.Usuario().Logout("Arranque");
                        return;
                    }

                    using (var rec = new RecuperacionEspejoForm())
                    {
                        Application.Run(rec);
                        if (!rec.RecuperadoExitosamente)
                            return;
                    }
                }

                Application.Run(new Menu());
            }
        }

        private static void InicializarIdiomaDesdeBD()
        {
            try
            {
                var svc = new BLL.IdiomaService();
                var def = Servicios.Multiidioma.Traductor.ObtenerIdiomaDefault();
                if (def == null) return;

                var dict = svc.CargarTraducciones(def.Id);
                if (dict != null && dict.Count > 0)
                    Servicios.Multiidioma.GestorIdioma.CambiarIdioma(def, dict);

                var activos = svc.ObtenerIdiomasActivosComoIdioma();
                if (activos != null && activos.Count > 0)
                    Servicios.Multiidioma.GestorIdioma.SetIdiomasDisponibles(activos);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("[Program.InicializarIdiomaDesdeBD] " + ex.Message);
            }
        }

        private static void ManejarExcepcionGlobal(Exception ex)
        {
            if (ex == null) return;
            try
            {
                int? idUsuario = BLL.Sesion.IdUsuario;
                new BLL.Bitacora().RegistrarSinSesion(
                    modulo:     "Aplicación",
                    actividad:  "Excepción no controlada: " + ex.GetType().Name,
                    criticidad: BE.Criticidad.Alta,
                    idUsuario:  idUsuario,
                    detalle:    ex.GetType().FullName + ": " + ex.Message);
            }
            catch { }

            string actor = null;
            try { actor = BLL.Sesion.Actor; } catch { }
            Servicios.Serializacion.RegistroErrores.Registrar(ex, "Aplicación", actor);

            string titulo  = "Error inesperado";
            string mensaje = "Ha ocurrido un error inesperado. Por favor, contacte al administrador del sistema.";
            try
            {
                var t = Servicios.Multiidioma.Traductor.ObtenerTraducciones(
                            Servicios.Multiidioma.GestorIdioma.IdiomaActual);
                if (t.ContainsKey("msg.error.titulo"))     titulo  = t["msg.error.titulo"].Texto;
                if (t.ContainsKey("msg.error.inesperado"))  mensaje = t["msg.error.inesperado"].Texto;
            }
            catch { }

            MessageBox.Show(mensaje, titulo, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
