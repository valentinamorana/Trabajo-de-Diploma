using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Servicios.Multiidioma;

namespace GUI
{
    public partial class OlvideContrasenaForm : FormBase, IIdiomaObserver
    {
        protected override Label MensajeLabel => lblMensaje;

        public OlvideContrasenaForm()
        {
            InitializeComponent();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Traducir(GestorIdioma.IdiomaActual);
        }

        public void UpdateLanguage(Idioma idioma) => Traducir(idioma);

        private void Traducir(Idioma idioma)
        {
            var t = Traductor.ObtenerTraducciones(idioma);
            if (this.Tag != null && t.ContainsKey(this.Tag.ToString()))
                this.Text = t[this.Tag.ToString()].Texto;
            Aplicar(lblTitulo, t);
            Aplicar(lblDesc,   t);
            Aplicar(lblUser,   t);
            Aplicar(btnEnviar, t);
            Aplicar(btnCerrar, t);
        }

        private static void Aplicar(Control c, IDictionary<string, Traduccion> t)
        {
            if (c?.Tag != null && t.ContainsKey(c.Tag.ToString()))
                c.Text = t[c.Tag.ToString()].Texto;
        }

        private void BtnCerrar_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void BtnEnviar_Click(object sender, EventArgs e)
        {
            string username = txtUsername.Text.Trim();

            if (string.IsNullOrWhiteSpace(username))
            {
                MostrarError(Tr("err.recup.nousername", "Ingrese su nombre de usuario."));
                return;
            }

            try
            {
                new BLL.Usuario().SolicitarRecuperacionClave(username);

                lblMensaje.ForeColor = Tema.Exito;
                lblMensaje.Text = Tr("msg.recup.exito",
                    "Si el usuario existe, contacte al administrador para que resetee\nsu contraseña desde Administrar -> Usuarios.");

                btnEnviar.Enabled = false;
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }
    }
}
