using BLL;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Servicios.Multiidioma;

namespace GUI
{
    public partial class Login : Form, IIdiomaObserver
    {
        private readonly Usuario usuarioBLL = new Usuario();
        private bool suprimirIdiomaChange = false;

        public Login()
        {
            InitializeComponent();

            pnlCard.Region = new Region(BuildRoundedRect(new Rectangle(0, 0, pnlCard.Width, pnlCard.Height), Tema.RadioCard));
            pnlCard.BringToFront();

            btnIngresar.Region = new Region(BuildRoundedRect(new Rectangle(0, 0, btnIngresar.Width, btnIngresar.Height), Tema.RadioBotonGrande));
            btnSalir.Region    = new Region(BuildRoundedRect(new Rectangle(0, 0, btnSalir.Width, btnSalir.Height), Tema.RadioBotonGrande));

            ConstruirComboIdioma(Traductor.ObtenerIdiomas());
        }

        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern int SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);
        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HT_CAPTION = 0x2;

        private void PnlHeader_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            ReleaseCapture();
            SendMessage(this.Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0);
        }

        private void PnlLeft_Paint(object sender, System.Windows.Forms.PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (var b = new SolidBrush(Color.FromArgb(40, Tema.RosaPrimario.R, Tema.RosaPrimario.G, Tema.RosaPrimario.B)))
                g.FillEllipse(b, 210, -50, 300, 300);

            using (var b = new SolidBrush(Color.FromArgb(35, Tema.RosaPrimario.R, Tema.RosaPrimario.G, Tema.RosaPrimario.B)))
                g.FillEllipse(b, -90, 460, 340, 340);

            using (var pen = new Pen(Color.FromArgb(70, Tema.RosaOscuro.R, Tema.RosaOscuro.G, Tema.RosaOscuro.B), 1f))
                g.DrawEllipse(pen, 240, 320, 150, 150);
        }

        private void PnlCardShadow_Paint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int offsetX = pnlCard.Left - pnlCardShadow.Left;
            int offsetY = pnlCard.Top  - pnlCardShadow.Top;
            var cardRect = new Rectangle(offsetX, offsetY, pnlCard.Width, pnlCard.Height);

            const int capas = 6;
            for (int i = capas; i >= 1; i--)
            {
                int crecimiento = i * 3;
                int alpha = 4 + (capas - i) * 2;
                var rect = Rectangle.Inflate(cardRect, crecimiento, crecimiento);
                rect.Offset(0, 3);
                using (var path = BuildRoundedRect(rect, Tema.RadioCard + 10))
                using (var br = new SolidBrush(Color.FromArgb(alpha, Tema.Tinta.R, Tema.Tinta.G, Tema.Tinta.B)))
                    g.FillPath(br, path);
            }
        }

        private void LblDivider_Paint(object sender, System.Windows.Forms.PaintEventArgs e)
        {
            var lbl = (Label)sender;
            int midY = lbl.Height / 2;
            using (var pen = new Pen(Tema.Borde, 0.8f))
            {
                var sz = e.Graphics.MeasureString(lbl.Text, lbl.Font);
                float cx = lbl.Width / 2f;
                float hw = sz.Width / 2f + 10;
                e.Graphics.DrawLine(pen, 0, midY, cx - hw, midY);
                e.Graphics.DrawLine(pen, cx + hw, midY, lbl.Width, midY);
            }
        }

        private void DibujarBordeCampo(object sender, PaintEventArgs e)
        {
            var panel = (Panel)sender;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, panel.Width - 1, panel.Height - 1);
            using (var path = BuildRoundedRect(rect, Tema.RadioCampo))
            using (var pen = new Pen(Tema.Borde, 1f))
                e.Graphics.DrawPath(pen, path);
        }

        private void btnMostrarClave_Click(object sender, EventArgs e)
        {
            if (txtContraseña.PasswordChar == '\0')
            {
                txtContraseña.PasswordChar = '●';
                btnMostrarClave.Font = new Font("Segoe UI Emoji", 9f);
            }
            else
            {
                txtContraseña.PasswordChar = '\0';
                btnMostrarClave.Font = new Font("Segoe UI Emoji", 9f, FontStyle.Strikeout);
            }
        }

        private static GraphicsPath BuildRoundedRect(Rectangle rect, int r)
        {
            var path = new GraphicsPath();
            path.AddArc(rect.Left,            rect.Top,             r * 2, r * 2, 180, 90);
            path.AddArc(rect.Right - r * 2,   rect.Top,             r * 2, r * 2, 270, 90);
            path.AddArc(rect.Right - r * 2,   rect.Bottom - r * 2, r * 2, r * 2, 0,   90);
            path.AddArc(rect.Left,            rect.Bottom - r * 2, r * 2, r * 2, 90,  90);
            path.CloseFigure();
            return path;
        }

        private void ConstruirComboIdioma(IList<Idioma> idiomas)
        {
            suprimirIdiomaChange = true;
            cmbIdioma.DataSource    = null;
            cmbIdioma.DisplayMember = "Nombre";
            cmbIdioma.ValueMember   = "Id";
            cmbIdioma.DataSource    = new List<Idioma>(idiomas);

            string cod = GestorIdioma.IdiomaActual?.Id ?? "ES";
            for (int i = 0; i < idiomas.Count; i++)
                if (string.Equals(idiomas[i].Id, cod, StringComparison.OrdinalIgnoreCase))
                {
                    cmbIdioma.SelectedIndex = i;
                    break;
                }
            suprimirIdiomaChange = false;
        }

        private void CmbIdioma_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (suprimirIdiomaChange) return;
            var idioma = cmbIdioma.SelectedItem as Idioma;
            if (idioma == null) return;
            try
            {
                var dict = new BLL.IdiomaService().CargarTraducciones(idioma.Id);
                GestorIdioma.CambiarIdioma(idioma, dict);
            }
            catch { GestorIdioma.CambiarIdioma(idioma); }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            GestorIdioma.SuscribirObservador(this);

            try
            {
                var idiomas = new BLL.IdiomaService().ObtenerIdiomasActivosComoIdioma();
                if (idiomas.Count > 0)
                {
                    GestorIdioma.SetIdiomasDisponibles(idiomas);
                    ConstruirComboIdioma(idiomas);
                }
            }
            catch { }

            Traducir(GestorIdioma.IdiomaActual);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            GestorIdioma.DesuscribirObservador(this);
            base.OnFormClosing(e);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F1)
            {
                Ayuda.AyudaEnLinea.Mostrar(this, nameof(Login));
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        public void UpdateLanguage(Idioma idioma)
        {
            Traducir(idioma);
        }

        private void Traducir(Idioma idioma)
        {
            var t = Traductor.ObtenerTraducciones(idioma);
            string Tx(string tag) => (tag != null && t.ContainsKey(tag)) ? t[tag].Texto : null;

            var tituloForm = Tx(this.Tag?.ToString());
            if (tituloForm != null) this.Text = tituloForm;

            var sub = Tx(lblSubtitulo.Tag?.ToString());
            if (sub != null) lblSubtitulo.Text = sub;

            var tagline = Tx(lblTagline.Tag?.ToString());
            if (tagline != null) lblTagline.Text = tagline;

            var desc = Tx(lblBrandDesc.Tag?.ToString());
            if (desc != null) lblBrandDesc.Text = desc;

            var bienvenido = Tx(lblAccent.Tag?.ToString());
            if (bienvenido != null) lblAccent.Text = bienvenido;

            var cred = Tx(lblLoginSub.Tag?.ToString());
            if (cred != null) lblLoginSub.Text = cred;

            var usr = Tx(lblUsuario.Tag?.ToString());
            if (usr != null) lblUsuario.Text = usr;

            var pwd = Tx(lblContraseña.Tag?.ToString());
            if (pwd != null) lblContraseña.Text = pwd;

            var ingresar = Tx(btnIngresar.Tag?.ToString());
            if (ingresar != null) btnIngresar.Text = ingresar;

            var salir = Tx(btnSalir.Tag?.ToString());
            if (salir != null) btnSalir.Text = salir;

            var olvide = Tx(lnkOlvidaste.Tag?.ToString());
            if (olvide != null) lnkOlvidaste.Text = olvide;

            var emg = Tx(lnkEmergencia.Tag?.ToString());
            if (emg != null) lnkEmergencia.Text = emg;

            var divider = Tx(lblDivider.Tag?.ToString());
            if (divider != null) lblDivider.Text = divider;
        }

        private void btnIngresar_Click(object sender, EventArgs e)
        {
            lblError.Text = string.Empty;
            var t = Traductor.ObtenerTraducciones(GestorIdioma.IdiomaActual);
            string Tx(string key, string fallback) => t.ContainsKey(key) ? t[key].Texto : fallback;

            try
            {
                if (usuarioBLL.Login(this.Text, txtUsuario.Text, txtContraseña.Text))
                {
                    var u = usuarioBLL.ObtenerUsuarioActivo();
                    if (u != null && u.RequiereCambioClave)
                    {
                        using (var dlg = new CambioClaveObligatorioForm())
                        {
                            if (dlg.ShowDialog(this) != DialogResult.OK)
                            {
                                usuarioBLL.Logout(this.Text);
                                MostrarErrorLogin(
                                    Tx("err.login.debecambiarclave",
                                       "Debe cambiar su contraseña temporal para ingresar."),
                                    bloqueado: false);
                                return;
                            }
                        }
                    }

                    BackupAlIniciarSesion();

                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
            }
            catch (BE.LoginException ex) when (ex.Tipo == BE.LoginException.TipoError.LimiteAlcanzado)
            {
                string titulo = Tx("dlg.login.sesion.titulo", "Sesión terminada");
                string cuerpo = Tx("err.login.limitesesion",  "Demasiados intentos fallidos en esta sesión.");
                string cierre = Tx("dlg.login.sesion.cierre", "La aplicación se cerrará.");
                MessageBox.Show(cuerpo + "\n\n" + cierre, titulo, MessageBoxButtons.OK, MessageBoxIcon.Stop);
                Application.Exit();
            }
            catch (BE.LoginException ex) when (ex.Tipo == BE.LoginException.TipoError.CuentaBloqueada)
            {
                MostrarErrorLogin(Tx("err.login.bloqueada", ex.Message), bloqueado: true);
            }
            catch (BE.LoginException ex) when (ex.Tipo == BE.LoginException.TipoError.CredencialesInvalidas)
            {
                string msg = ex.IntentosRestantes.HasValue
                    ? string.Format(Tx("err.login.intentos", "Usuario o contraseña incorrectos.\nIntentos restantes: {0}."), ex.IntentosRestantes.Value)
                    : Tx("err.login.credenciales", "Usuario o contraseña incorrectos.");
                MostrarErrorLogin(msg, bloqueado: false);
            }
            catch (BE.LoginException ex) when (ex.Tipo == BE.LoginException.TipoError.CamposVacios)
            {
                MostrarErrorLogin(Tx("err.login.camposvacio", ex.Message), bloqueado: false);
            }
            catch (BE.LoginException ex)
            {
                MostrarErrorLogin(ex.Message, bloqueado: false);
            }
        }

        private void BackupAlIniciarSesion()
        {
            this.Cursor = Cursors.WaitCursor;
            try
            {
                var bll = new BLL.Backup();
                var r = bll.HacerBackupAlIniciarSesion();
                if (r.Estado == BLL.EstadoBackupAutomatico.Fallido)
                    bll.RegistrarFalloAutomatico(BLL.OrigenBackup.Login, r);
                BLL.Backup.GuardarAvisoLogin(r);
            }
            catch (Exception ex)
            {
                BLL.Backup.GuardarAvisoLogin(BLL.ResultadoBackupAutomatico.Fallido(BLL.Backup.CarpetaBackups, ex.Message));
            }
            finally
            {
                this.Cursor = Cursors.Default;
            }
        }

        private void MostrarErrorLogin(string mensaje, bool bloqueado)
        {
            lblError.ForeColor = bloqueado
                ? ControlPaint.Dark(Tema.Error, 0.3f)
                : Tema.Error;
            lblError.Text = mensaje;
            lblError.Refresh();

            if (bloqueado)
            {
                txtUsuario.Enabled    = false;
                txtContraseña.Enabled = false;
                btnIngresar.Enabled   = false;
                this.AcceptButton     = null;
            }
            else
            {
                txtContraseña.Clear();
                txtContraseña.Focus();
            }
        }

        private void btnSalir_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void btnMinimizar_Click(object sender, EventArgs e)
        {
            this.WindowState = FormWindowState.Minimized;
        }

        private void btnCerrarVentana_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void lnkOlvidaste_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            using (var form = new OlvideContrasenaForm())
                form.ShowDialog(this);
        }

        private void LnkEmergencia_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            using (var form = new DesbloqueoEmergenciaForm(txtUsuario.Text))
            {
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    txtUsuario.Enabled    = true;
                    txtContraseña.Enabled = true;
                    btnIngresar.Enabled   = true;
                    this.AcceptButton     = btnIngresar;
                    lblError.Text         = string.Empty;
                    txtContraseña.Focus();
                }
            }
        }
    }
}
