using System;
using System.Windows.Forms;

namespace GUI
{
    public partial class RecordatorioBackupDialog : Form
    {
        public RecordatorioBackupDialog()
        {
            InitializeComponent();
        }

        public int Dias
        {
            get => (int)numDias.Value;
            set => numDias.Value = Math.Max(numDias.Minimum, Math.Min(numDias.Maximum, value));
        }

        public void Traducir(string titulo, string cada, string dias, string guardar, string cancelar)
        {
            Text             = titulo;
            lblCada.Text     = cada;
            lblDias.Text     = dias;
            btnGuardar.Text  = guardar;
            btnCancelar.Text = cancelar;
        }
    }
}
