using System;
using System.Drawing;
using System.Windows.Forms;

namespace GUI
{
    public partial class ConfirmacionDialog : Form
    {
        public ConfirmacionDialog()
        {
            InitializeComponent();
        }

        public void Configurar(string texto, string titulo, string textoSi, string textoNo, bool porDefectoNo)
        {
            Text          = titulo;
            lblTexto.Text = texto;
            btnSi.Text    = textoSi;
            btnNo.Text    = textoNo;

            int anchoTexto = lblTexto.Width;
            Size medida = TextRenderer.MeasureText(texto ?? string.Empty, lblTexto.Font,
                new Size(anchoTexto, int.MaxValue), TextFormatFlags.WordBreak);
            int altoTexto = Math.Max(44, Math.Min(medida.Height + 8, 420));
            lblTexto.Height = altoTexto;
            int topBotones = lblTexto.Top + altoTexto + 14;
            btnSi.Top = btnNo.Top = topBotones;
            ClientSize = new Size(ClientSize.Width, topBotones + btnSi.Height + 18);

            AcceptButton  = porDefectoNo ? btnNo : btnSi;
            ActiveControl = porDefectoNo ? btnNo : btnSi;
        }
    }
}
