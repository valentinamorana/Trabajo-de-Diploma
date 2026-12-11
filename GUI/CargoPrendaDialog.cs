using System;
using System.Windows.Forms;
using Servicios.Multiidioma;

namespace GUI
{
    public partial class CargoPrendaDialog : FormBase
    {
        public string Motivo { get; private set; }
        public decimal Monto { get; private set; }

        protected override System.Windows.Forms.Label MensajeLabel => lblMensaje;

        public CargoPrendaDialog(BE.Prenda prenda, decimal? montoSugerido = null)
        {
            InitializeComponent();

            this.Text           = Tr("frm.cargoprenda",       "Cargo por Daño/Pérdida");
            lblMotivo.Text      = Tr("lbl.cargoprenda.motivo", "Motivo (daño o pérdida) *");
            lblMonto.Text       = Tr("lbl.cargoprenda.monto",  "Monto a cobrar *");
            btnConfirmar.Text   = Tr("btn.registrar.cargo",    "Registrar Cargo");
            btnCancelar.Text    = Tr("btn.cancelar",           "Cancelar");

            string fmtInfo = Tr("lbl.cargoprenda.info", "Prenda: {0}\nÚltimo cliente: {1}");
            lblPrendaInfo.Text = string.Format(fmtInfo, prenda.Nombre, prenda.NombreUltimoCliente ?? "-");

            if (montoSugerido.HasValue && montoSugerido.Value > 0)
                numMonto.Value = Math.Min(montoSugerido.Value, numMonto.Maximum);
        }

        private void BtnConfirmar_Click(object sender, EventArgs e)
        {
            try
            {
                new BLL.CargoPrenda().ValidarDatos(txtMotivo.Text, numMonto.Value);
            }
            catch (Exception ex)
            {
                MostrarError(ex);
                return;
            }

            Motivo = txtMotivo.Text.Trim();
            Monto = numMonto.Value;

            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void BtnCancelar_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
