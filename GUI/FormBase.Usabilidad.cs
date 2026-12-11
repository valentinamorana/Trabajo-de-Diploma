using System;
using System.Reflection;
using System.Windows.Forms;
using Servicios.Multiidioma;

namespace GUI
{
    public partial class FormBase
    {
        private ToolTip _tipControles;
        private ObservadorTooltips _observadorTooltips;

        private void IniciarUsabilidad()
        {
            try { AplicarTooltips(); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning($"[FormBase] Tooltips de {GetType().Name}: {ex.Message}"); }

            try
            {
                if (_observadorTooltips == null)
                {
                    _observadorTooltips = new ObservadorTooltips(this);
                    GestorIdioma.SuscribirObservador(_observadorTooltips);
                }
                if (!IsMdiChild && Owner is Menu menu) menu.InformarDialogo(this, abierto: true);
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning($"[FormBase] Usabilidad de {GetType().Name}: {ex.Message}"); }
        }

        private void FinalizarUsabilidad()
        {
            try
            {
                if (_observadorTooltips != null)
                {
                    GestorIdioma.DesuscribirObservador(_observadorTooltips);
                    _observadorTooltips = null;
                }
                if (!IsMdiChild && Owner is Menu menu) menu.InformarDialogo(this, abierto: false);
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning($"[FormBase] Usabilidad de {GetType().Name}: {ex.Message}"); }
        }

        protected void AplicarTooltips()
        {
            var t = Traductor.ObtenerTraducciones(GestorIdioma.IdiomaActual);
            string formulario = GetType().Name;
            const BindingFlags campos = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

            for (Type tipo = GetType(); tipo != null && tipo != typeof(FormBase); tipo = tipo.BaseType)
            {
                foreach (FieldInfo campo in tipo.GetFields(campos))
                {
                    if (!typeof(Control).IsAssignableFrom(campo.FieldType) &&
                        !typeof(ToolStripItem).IsAssignableFrom(campo.FieldType)) continue;

                    string clave = BLL.MapaNavegacion.ClaveTooltip(formulario, campo.Name);
                    if (!t.TryGetValue(clave, out Traduccion tr) || string.IsNullOrWhiteSpace(tr?.Texto)) continue;

                    switch (campo.GetValue(this))
                    {
                        case ToolStripItem item:
                            item.ToolTipText = tr.Texto;
                            if (item.Owner != null) item.Owner.ShowItemToolTips = true;
                            break;
                        case Control control:
                            if (_tipControles == null)
                            {
                                _tipControles = new ToolTip { AutoPopDelay = 15000, InitialDelay = 400, ReshowDelay = 200, ShowAlways = true };
                                Disposed += (s, e) => _tipControles.Dispose();
                            }
                            _tipControles.SetToolTip(control, tr.Texto);
                            break;
                    }
                }
            }
        }

        private sealed class ObservadorTooltips : IIdiomaObserver
        {
            private readonly WeakReference<FormBase> _formulario;
            public ObservadorTooltips(FormBase formulario) { _formulario = new WeakReference<FormBase>(formulario); }

            public void UpdateLanguage(Idioma idioma)
            {
                if (!_formulario.TryGetTarget(out FormBase f) || f.IsDisposed)
                {
                    GestorIdioma.DesuscribirObservador(this);
                    return;
                }
                if (f.InvokeRequired) f.InvocarSeguro(f.AplicarTooltips);
                else f.AplicarTooltips();
            }
        }
    }
}
