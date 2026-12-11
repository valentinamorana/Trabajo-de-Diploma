using BLL;
using Servicios.Multiidioma;
using System;
using System.Windows.Forms;

namespace GUI
{
    public partial class ConfirmarAdminForm : FormBase
    {
        private readonly Usuario _usuarioBLL = new Usuario();
        private readonly RecuperacionAdmin _recuperacionBLL = new RecuperacionAdmin();

        private const int MaxIntentos = 3;
        private int _intentosFallidos = 0;

        public bool Autorizado { get; private set; }

        public ConfirmarAdminForm()
        {
            InitializeComponent();
            Autorizado = false;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Traducir(GestorIdioma.IdiomaActual);
        }

        private void Traducir(Servicios.Multiidioma.Idioma idioma)
        {
            var t = Traductor.ObtenerTraducciones(idioma);
            void Apl(Control c)
            {
                if (c?.Tag != null && t.ContainsKey(c.Tag.ToString()))
                    c.Text = t[c.Tag.ToString()].Texto;
            }
            if (this.Tag != null && t.ContainsKey(this.Tag.ToString()))
                this.Text = t[this.Tag.ToString()].Texto;
            Apl(lblTitulo); Apl(lblSubtitulo);
            Apl(lblUsuario); Apl(lblClave);
            Apl(btnConfirmar); Apl(btnCancelar);
        }

        private void btnConfirmar_Click(object sender, EventArgs e)
        {
            lblError.Text = string.Empty;

            if (string.IsNullOrWhiteSpace(txtClave.Text))
            {
                lblError.Text = Tr("msg.confirmar.vacio", "Ingrese usuario y contraseña.");
                return;
            }

            try
            {
                if (_recuperacionBLL.ValidarClaveMaestra(txtClave.Text))
                {
                    Autorizado = true;
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtUsuario.Text))
                {
                    lblError.Text = Tr("msg.confirmar.vacio", "Ingrese usuario y contraseña.");
                    return;
                }
                if (!_usuarioBLL.ValidarCredencialesAdmin(txtUsuario.Text.Trim(), txtClave.Text))
                {
                    _intentosFallidos++;
                    if (_intentosFallidos >= MaxIntentos)
                    {
                        MessageBox.Show(
                            Tr("msg.confirmar.limiteintentos", "Demasiados intentos fallidos. Cierre esta ventana e intente de nuevo más tarde."),
                            Tr("msg.error.titulo", "Error"),
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        this.DialogResult = DialogResult.Cancel;
                        this.Close();
                        return;
                    }
                    lblError.Text = Tr("msg.confirmar.invalido", "Usuario o contraseña incorrectos, o el usuario no es Administrador.");
                    txtClave.Clear();
                    txtClave.Focus();
                    return;
                }

                Autorizado = true;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                lblError.Text = MensajeDeError(ex);
            }
        }

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
