using System;
using System.Windows.Forms;

namespace GUI.Ayuda
{
    public partial class AyudaDialog : Form
    {
        public AyudaDialog()
        {
            InitializeComponent();
        }

        public void Mostrar(string tituloVentana, string titulo, string texto, string textoCerrar)
        {
            Text               = tituloVentana;
            lblEncabezado.Text = titulo;
            txtCuerpo.Text     = (texto ?? string.Empty).Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
            btnCerrar.Text     = textoCerrar;
        }
    }
}
