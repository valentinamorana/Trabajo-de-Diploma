using System;
using System.Drawing;
using System.Windows.Forms;

namespace GUI
{
    public partial class InputDialog : FormBase
    {
        public string InputText => txtInput.Text;

        public void EstablecerTexto(string texto)
        {
            txtInput.Text = texto ?? string.Empty;
            txtInput.SelectAll();
        }

        public InputDialog(string titulo, string prompt, bool esPassword)
        {
            InitializeComponent();

            this.Text      = titulo;
            lblPrompt.Text = prompt;
            if (esPassword) txtInput.UseSystemPasswordChar = true;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            btnAceptar.Text  = Tr(btnAceptar.Tag?.ToString()  ?? "btn.aceptar",  "Aceptar");
            btnCancelar.Text = Tr(btnCancelar.Tag?.ToString() ?? "btn.cancelar", "Cancelar");
        }
    }
}
