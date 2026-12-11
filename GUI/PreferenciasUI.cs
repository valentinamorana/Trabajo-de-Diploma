using System;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace GUI
{
    internal static class PreferenciasUI
    {
        public static BE.Preferencia Actual { get; private set; } = new BE.Preferencia();

        private const float TamanoBase = 9f;

        private static readonly ConditionalWeakTable<Control, Font> _fuenteOriginal =
            new ConditionalWeakTable<Control, Font>();

        public static void Cargar(int idUsuario)
        {
            try { Actual = new BLL.Preferencia().Obtener(idUsuario) ?? new BE.Preferencia(); }
            catch { Actual = new BE.Preferencia(); }
            AplicarFormatoFecha();
        }

        public static void Set(BE.Preferencia p)
        {
            if (p == null) return;
            Actual = p;
            AplicarFormatoFecha();
        }

        private static void AplicarFormatoFecha()
        {
            string fmt = string.IsNullOrEmpty(Actual.FormatoFecha) ? "dd/MM/yyyy" : Actual.FormatoFecha;
            try
            {
                var cultura = (System.Globalization.CultureInfo)System.Threading.Thread.CurrentThread.CurrentCulture.Clone();
                cultura.DateTimeFormat.ShortDatePattern = fmt;
                System.Threading.Thread.CurrentThread.CurrentCulture = cultura;
                System.Globalization.CultureInfo.DefaultThreadCurrentCulture = cultura;
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("[PreferenciasUI] Formato de fecha inválido: " + ex.Message); }
        }

        public static void Aplicar(Control root)
        {
            if (root == null) return;
            string familia = string.IsNullOrEmpty(Actual.FuenteFamilia) ? "Segoe UI" : Actual.FuenteFamilia;
            float  tam     = Actual.TamanoEnPuntos();
            bool   oscuro  = Actual.EsOscuro;
            AplicarRec(root, familia, tam, oscuro, esRaiz: true);
        }

        private static void AplicarRec(Control c, string familia, float tam, bool oscuro, bool esRaiz)
        {
            Font original = _fuenteOriginal.GetValue(c, ctrl => ctrl.Font);
            float factor  = tam / TamanoBase;
            try { c.Font = new Font(familia, original.Size * factor, original.Style); } catch { }

            if (oscuro)
            {
                if (esRaiz || c is Form || c is Panel || c is GroupBox || c is TabPage)
                    c.BackColor = Tema.OscuroFondo;
                if (c is Label || c is CheckBox || c is RadioButton || c is LinkLabel)
                    c.ForeColor = Color.Gainsboro;
                if (c is TextBox || c is ComboBox || c is ListBox || c is ListView)
                {
                    c.BackColor = Tema.OscuroControl;
                    c.ForeColor = Color.Gainsboro;
                }
                if (c is DataGridView grid)
                {
                    grid.BackgroundColor = Tema.OscuroGrilla;
                    grid.DefaultCellStyle.BackColor = Tema.OscuroControl;
                    grid.DefaultCellStyle.ForeColor = Color.Gainsboro;
                    grid.AlternatingRowsDefaultCellStyle.BackColor = Tema.OscuroGrilla;
                    grid.AlternatingRowsDefaultCellStyle.ForeColor = Color.Gainsboro;
                    grid.EnableHeadersVisualStyles = false;
                    grid.ColumnHeadersDefaultCellStyle.BackColor = Tema.OscuroEncabezado;
                    grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.Gainsboro;
                }
            }

            foreach (Control hijo in c.Controls)
                AplicarRec(hijo, familia, tam, oscuro, esRaiz: false);
        }

        public static void ReaplicarTodo()
        {
            foreach (Form f in Application.OpenForms)
                Aplicar(f);
        }
    }
}
