using System;
using System.Windows.Forms;
using Servicios.Multiidioma;

namespace GUI
{
    public enum ModoCambioClave
    {
        Obligatorio,
        Voluntario
    }

    public partial class CambioClaveObligatorioForm : FormBase
    {
        private readonly BLL.Usuario _usuarioBLL = new BLL.Usuario();
        private readonly ModoCambioClave _modo;

        private Label   lblActual;
        private TextBox txtActual;

        public CambioClaveObligatorioForm() : this(ModoCambioClave.Obligatorio) { }

        public CambioClaveObligatorioForm(ModoCambioClave modo)
        {
            InitializeComponent();
            _modo = modo;

            this.Text        = Tr("frm.cambioclave.titulo",   this.Text);
            lblInfo.Text      = Tr("lbl.cambioclave.info",     lblInfo.Text);
            lblNueva.Text     = Tr("lbl.cambioclave.nueva",    lblNueva.Text);
            lblRepetir.Text   = Tr("lbl.cambioclave.repetir",  lblRepetir.Text);
            lblReglas.Text    = Tr("lbl.cambioclave.reglas",   lblReglas.Text);
            btnCambiar.Text   = Tr("btn.cambioclave.cambiar",  btnCambiar.Text);
            btnCancelar.Text  = Tr("btn.cambioclave.cancelar", btnCancelar.Text);

            if (_modo == ModoCambioClave.Voluntario) ArmarModoVoluntario();
        }

        private void ArmarModoVoluntario()
        {
            const int alto = 52;
            this.Tag     = "frm.cambioclave.voluntario.titulo";
            this.Text    = Tr("frm.cambioclave.voluntario.titulo", "Cambiar contraseña");
            lblInfo.Text = Tr("lbl.cambioclave.voluntario.info", "Ingrese su contraseña actual y la nueva.");
            lblInfo.Tag  = "lbl.cambioclave.voluntario.info";

            foreach (Control c in Controls)
                if (c != lblInfo) c.Top += alto;
            ClientSize = new System.Drawing.Size(ClientSize.Width, ClientSize.Height + alto);

            lblActual = new Label
            {
                Name     = "lblActual",
                Location = new System.Drawing.Point(16, 58),
                Size     = new System.Drawing.Size(398, 18),
                Tag      = "lbl.cambioclave.actual",
                Text     = Tr("lbl.cambioclave.actual", "Contraseña actual:")
            };
            txtActual = new TextBox
            {
                Name     = "txtActual",
                Location = new System.Drawing.Point(18, 78),
                Size     = new System.Drawing.Size(394, 24),
                UseSystemPasswordChar = true
            };
            Controls.Add(lblActual);
            Controls.Add(txtActual);
            txtActual.TabIndex = 0;
            txtNueva.TabIndex  = 1;
            txtRepetir.TabIndex = 2;
            btnCambiar.TabIndex = 3;
            btnCancelar.TabIndex = 4;
            this.Shown += (s, e) => txtActual.Focus();
        }

        private void BtnCambiar_Click(object sender, EventArgs e) => Confirmar();

        private void Confirmar()
        {
            lblError.Text = string.Empty;

            if (_modo == ModoCambioClave.Voluntario && string.IsNullOrEmpty(txtActual.Text))
            {
                lblError.Text = Tr("err.cambioclave.actualvacia", "Ingrese su contraseña actual.");
                txtActual.Focus();
                return;
            }

            if (string.IsNullOrEmpty(txtNueva.Text))
            {
                lblError.Text = Tr("err.cambioclave.vacia", "Ingrese una contraseña nueva.");
                txtNueva.Focus();
                return;
            }

            var (valida, claveErr, mensajeErr) = _usuarioBLL.ValidarContrasena(txtNueva.Text);
            if (!valida)
            {
                lblError.Text = Traductor.Resolver(claveErr, mensajeErr, null, GestorIdioma.IdiomaActual);
                txtNueva.Focus();
                return;
            }

            if (txtNueva.Text != txtRepetir.Text)
            {
                lblError.Text = Tr("err.cambioclave.nocoincide", "Las contraseñas no coinciden.");
                txtRepetir.Clear();
                txtRepetir.Focus();
                return;
            }

            try
            {
                if (_modo == ModoCambioClave.Voluntario)
                    _usuarioBLL.CambiarClavePropia(this.Text, txtActual.Text, txtNueva.Text);
                else
                    _usuarioBLL.CambiarClavePropia(this.Text, txtNueva.Text);
                MessageBox.Show(
                    _modo == ModoCambioClave.Voluntario
                        ? Tr("msg.cambioclave.voluntario.exito", "Contraseña actualizada. Úsela la próxima vez que ingrese.")
                        : Tr("msg.cambioclave.exito", "Contraseña actualizada. Ya puede usar el sistema."),
                    Tr("rpt.dlg.exito.titulo", "Éxito"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (BE.AppException ex)
            {
                lblError.Text = Traductor.Resolver(ex.Clave, ex.Message, ex.Args, GestorIdioma.IdiomaActual);
                if (_modo == ModoCambioClave.Voluntario && ex.Clave == "err.bll.usuario.clave_actual_incorrecta")
                {
                    txtActual.Clear();
                    txtActual.Focus();
                }
            }
            catch (Exception)
            {
                lblError.Text = Tr("msg.error.inesperado",
                    "Ha ocurrido un error inesperado. Por favor, contacte al administrador del sistema.");
            }
        }
    }
}
