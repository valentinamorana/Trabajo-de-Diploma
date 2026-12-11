using System.Drawing;
using System.Windows.Forms;

namespace GUI.Estilos
{
    public static class EstiloFormulario
    {
        public static readonly Color Rosa         = Tema.RosaPrimario;
        public static readonly Color RosaOscuro   = Tema.RosaOscuro;
        public static readonly Color RosaClara    = Tema.RosaClara;
        public static readonly Color RosaMuyClara = Tema.RosaMuyClara;

        public static void BotonPrimario(Button btn)
        {
            btn.UseVisualStyleBackColor = false;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.EnabledChanged -= PintarPrimario;
            btn.EnabledChanged += PintarPrimario;
            PintarPrimario(btn, System.EventArgs.Empty);
        }

        public static void BotonSecundario(Button btn)
        {
            btn.UseVisualStyleBackColor = false;
            btn.BackColor = Color.White;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 1;
            btn.EnabledChanged -= PintarSecundario;
            btn.EnabledChanged += PintarSecundario;
            PintarSecundario(btn, System.EventArgs.Empty);
        }

        private sealed class Ubicacion { public int Izquierda; public int Ancho; }
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, Ubicacion> _ubicacionOriginal =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Control, Ubicacion>();

        public static void AlinearFilas(params (Label Etiqueta, Control Campo)[] filas)
        {
            int x = 0;
            foreach (var f in filas)
                x = System.Math.Max(x, f.Etiqueta.Left + TextRenderer.MeasureText(f.Etiqueta.Text, f.Etiqueta.Font).Width + 8);
            foreach (var f in filas)
            {
                var original = _ubicacionOriginal.GetValue(f.Campo, c => new Ubicacion { Izquierda = c.Left, Ancho = c.Width });
                f.Campo.Left = System.Math.Max(original.Izquierda, x);
                int ancho = original.Ancho;
                if (f.Campo.Parent != null)
                {
                    int disponible = f.Campo.Parent.ClientSize.Width - 15 - f.Campo.Left;
                    if (disponible >= 80 && ancho > disponible) ancho = disponible;
                }
                f.Campo.Width = ancho;
            }
        }

        public static void BarraDeBotones(params Button[] botones)
        {
            foreach (var b in botones)
            {
                b.AutoSize = true;
                b.AutoSizeMode = AutoSizeMode.GrowAndShrink;
                b.MinimumSize = new Size(0, 30);
                b.Padding = new Padding(10, 0, 10, 0);
                b.Margin = new Padding(0, 0, 6, 0);
            }
        }

        public static void BotonNeutro(params Button[] botones)
        {
            foreach (var btn in botones)
            {
                btn.UseVisualStyleBackColor = false;
                btn.BackColor = Color.White;
                btn.FlatStyle = FlatStyle.Flat;
                btn.FlatAppearance.BorderSize = 1;
                btn.EnabledChanged -= PintarNeutro;
                btn.EnabledChanged += PintarNeutro;
                PintarNeutro(btn, System.EventArgs.Empty);
            }
        }

        public static void BotonPeligro(Button btn)
        {
            btn.UseVisualStyleBackColor = false;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 1;
            btn.EnabledChanged -= PintarPeligro;
            btn.EnabledChanged += PintarPeligro;
            PintarPeligro(btn, System.EventArgs.Empty);
        }

        private static void PintarNeutro(object sender, System.EventArgs e)
        {
            var btn = (Button)sender;
            btn.ForeColor = btn.Enabled ? Tema.Tinta : Tema.TextoMuted;
            btn.FlatAppearance.BorderColor = Color.FromArgb(190, 190, 198);
        }

        private static void PintarPeligro(object sender, System.EventArgs e)
        {
            var btn = (Button)sender;
            btn.BackColor = btn.Enabled ? Tema.FondoError : Color.White;
            btn.ForeColor = btn.Enabled ? Tema.Error : Tema.TextoMuted;
            btn.FlatAppearance.BorderColor = btn.Enabled ? Color.FromArgb(230, 170, 170) : Tema.Borde;
        }

        private static void PintarPrimario(object sender, System.EventArgs e)
        {
            var btn = (Button)sender;
            btn.BackColor = btn.Enabled ? Rosa : Tema.Borde;
            btn.ForeColor = btn.Enabled ? Color.White : Tema.TextoMuted;
        }

        private static void PintarSecundario(object sender, System.EventArgs e)
        {
            var btn = (Button)sender;
            btn.ForeColor = btn.Enabled ? RosaOscuro : Tema.TextoMuted;
            btn.FlatAppearance.BorderColor = btn.Enabled ? Rosa : Tema.Borde;
        }

        public static void Grilla(DataGridView dgv)
        {
            dgv.EnableHeadersVisualStyles = false;
            dgv.BorderStyle = BorderStyle.None;
            dgv.RowHeadersVisible = false;
            dgv.BackgroundColor = Color.White;
            dgv.GridColor = Tema.Borde;

            dgv.ColumnHeadersDefaultCellStyle.BackColor = RosaClara;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = RosaOscuro;
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font(dgv.Font, FontStyle.Bold);
            dgv.ColumnHeadersDefaultCellStyle.SelectionBackColor = RosaClara;
            dgv.ColumnHeadersDefaultCellStyle.SelectionForeColor = RosaOscuro;
            dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgv.ColumnHeadersHeight = 32;

            dgv.AlternatingRowsDefaultCellStyle.BackColor = RosaMuyClara;
            dgv.DefaultCellStyle.SelectionBackColor = Rosa;
            dgv.DefaultCellStyle.SelectionForeColor = Color.White;
        }
    }
}
