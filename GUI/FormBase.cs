using Servicios.Multiidioma;
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace GUI
{
    public partial class FormBase : Form
    {
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F1)
            {
                Ayuda.AyudaEnLinea.Mostrar(this, GetType().Name, AyudaAdicional());
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected virtual string AyudaAdicional() => null;

        internal string TextoAyudaAdicional => AyudaAdicional();

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            if (this is IIdiomaObserver observador)
                GestorIdioma.SuscribirObservador(observador);

            try
            {
                string ico = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icon.ico");
                if (File.Exists(ico))
                    this.Icon = new Icon(ico);
            }
            catch { }

            try { PreferenciasUI.Aplicar(this); } catch { }

            try
            {
                if (BLL.Sesion.Activa)
                    ManejadorSeguridad.AplicarSeguridad(this, BLL.Sesion.Usuario);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning(
                    $"[FormBase.OnLoad] No se pudo aplicar seguridad de controles en {this.GetType().Name}: {ex.Message}");
            }

            IniciarUsabilidad();
        }

        protected virtual Label MensajeLabel => null;

        public virtual (string Clave, string TextoEs)? PistaPropia => null;

        protected string MostrarEmail(string email)
        {
            if (string.IsNullOrEmpty(email)) return "-";
            return BLL.Cliente.EmailNoDisponible(email) ? Tr("cli.email.nodisponible", "(no disponible)") : email;
        }

        protected string Tr(string clave, string fallback, object[] args = null)
            => Traductor.Resolver(clave, fallback, args, GestorIdioma.IdiomaActual);

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            try
            {
                if (this is IIdiomaObserver observador)
                    GestorIdioma.DesuscribirObservador(observador);
                FinalizarUsabilidad();
            }
            finally { base.OnFormClosed(e); }
        }

        protected void InvocarSeguro(Action accion)
        {
            if (accion == null || IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke(new Action(() => { if (!IsDisposed) accion(); }));
            }
            catch (InvalidOperationException) { }
        }

        protected bool ConfirmarSiNo(string texto, string titulo, bool porDefectoNo = false)
            => MostrarConfirmacionSiNo(this, texto, titulo, porDefectoNo);

        internal static bool MostrarConfirmacionSiNo(IWin32Window owner, string texto, string titulo,
                                                      bool porDefectoNo = false)
        {
            string T(string clave, string fallback)
                => Traductor.Resolver(clave, fallback, null, GestorIdioma.IdiomaActual);

            using (var dlg = new ConfirmacionDialog())
            {
                dlg.StartPosition = owner != null ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen;
                dlg.Configurar(texto, titulo, T("btn.si", "Sí"), T("btn.no", "No"), porDefectoNo);
                return (owner != null ? dlg.ShowDialog(owner) : dlg.ShowDialog()) == DialogResult.Yes;
            }
        }

        protected void MostrarOk(string msg)
        {
            if (MensajeLabel == null) return;
            MensajeLabel.ForeColor = Tema.Exito;
            EscribirMensaje(msg);
            _ultimoMensaje         = DateTime.Now;
        }

        private static readonly TimeSpan PermanenciaMensaje = TimeSpan.FromSeconds(8);
        private DateTime _ultimoMensaje = DateTime.MinValue;
        private bool HayMensajeReciente => DateTime.Now - _ultimoMensaje < PermanenciaMensaje;

        protected void MostrarCarga(string msg)
        {
            if (MensajeLabel == null || HayMensajeReciente) return;
            MensajeLabel.ForeColor = Tema.Exito;
            EscribirMensaje(msg);
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
        private const int EM_SETCUEBANNER = 0x1501;

        protected static void EstablecerAyuda(TextBox txt, string ayuda)
        {
            if (txt == null) return;
            if (txt.IsHandleCreated) SendMessage(txt.Handle, EM_SETCUEBANNER, IntPtr.Zero, ayuda ?? "");
            else txt.HandleCreated += (s, e) => SendMessage(txt.Handle, EM_SETCUEBANNER, IntPtr.Zero, ayuda ?? "");
        }

        private ToolTip _tipMensaje;
        private void EscribirMensaje(string msg)
        {
            MensajeLabel.AutoEllipsis = true;
            MensajeLabel.Text = msg ?? string.Empty;
            if (_tipMensaje == null)
            {
                _tipMensaje = new ToolTip { AutoPopDelay = 15000 };
                Disposed += (s, e) => _tipMensaje.Dispose();
            }
            _tipMensaje.SetToolTip(MensajeLabel, MensajeLabel.Text);
        }

        protected void LimpiarMensaje()
        {
            if (MensajeLabel == null || HayMensajeReciente) return;
            MensajeLabel.Text = string.Empty;
        }

        protected void MostrarError(string msg)
        {
            if (MensajeLabel == null)
            {
                var t = Traductor.ObtenerTraducciones(GestorIdioma.IdiomaActual);
                string titulo = t.ContainsKey("msg.error.titulo") ? t["msg.error.titulo"].Texto : "Error";
                MessageBox.Show(msg, titulo, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            MensajeLabel.ForeColor = Tema.Error;
            EscribirMensaje(msg);
            _ultimoMensaje         = DateTime.Now;
        }

        protected void MostrarError(Exception ex) => MostrarError(MensajeDeError(ex));

        protected string MensajeDeError(Exception ex)
        {
            if (ex is BE.AppException appEx)
                return Traductor.Resolver(appEx.Clave, ex.Message, appEx.Args, GestorIdioma.IdiomaActual);

            RegistrarExcepcion(ex);
            return Tr("msg.error.inesperado",
                "Ha ocurrido un error inesperado. Por favor, contacte al administrador del sistema.");
        }

        protected void RegistrarExcepcion(Exception ex)
        {
            try
            {
                var bitacora = new BLL.Bitacora();
                string modulo = this.GetType().Name;
                int?   idUsuario = BLL.Sesion.IdUsuario;
                string usuario = BLL.Sesion.Actor ?? "(sin sesión)";
                bitacora.RegistrarSinSesion(
                    modulo,
                    "Excepción: " + ex.GetType().Name,
                    BE.Criticidad.Alta,
                    idUsuario,
                    $"Usuario '{usuario}'; {modulo}: {ex.Message}" +
                    (ex.InnerException != null ? $" | Causa: {ex.InnerException.GetType().Name}: {ex.InnerException.Message}" : ""));
            }
            catch { }

            Servicios.Serializacion.RegistroErrores.Registrar(ex, this.GetType().Name, BLL.Sesion.Actor);
        }
    }
}
