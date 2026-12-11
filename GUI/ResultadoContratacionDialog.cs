using System;
using System.Windows.Forms;

namespace GUI
{
    public partial class ResultadoContratacionDialog : Form
    {
        public event EventHandler Imprimir;

        public ResultadoContratacionDialog()
        {
            InitializeComponent();
        }

        public void Configurar(string titulo, string mensaje, string textoImprimir, string textoCerrar)
        {
            Text             = titulo;
            lblMensaje.Text  = mensaje;
            btnImprimir.Text = textoImprimir;
            btnCerrar.Text   = textoCerrar;
        }

        private void BtnImprimir_Click(object sender, EventArgs e) => Imprimir?.Invoke(this, EventArgs.Empty);
    }
}
