using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace GUI
{
    internal static class ManejadorSeguridad
    {
        private static readonly BLL.ControlMapeado _bll = new BLL.ControlMapeado();

        private static List<BE.ControlMapeado> _cacheMapeos;

        private static readonly HashSet<string> _ocultadosPorNosotros =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private static List<BE.ControlMapeado> Mapeos()
        {
            if (_cacheMapeos == null) _cacheMapeos = _bll.ObtenerTodos();
            return _cacheMapeos;
        }

        public static void AplicarSeguridad(Form form, BE.Usuario usuario)
        {
            if (form == null || usuario == null) return;
            if (string.Equals(form.Name, BLL.ControlMapeado.FormularioMenu, StringComparison.OrdinalIgnoreCase)) return;
            try
            {
                List<BE.ControlMapeado> mapeos = BLL.ControlMapeado.AplicablesA(Mapeos(), form.Name);

                bool esAdmin = usuario.EsAdministrador;

                var patentesUsuario = BLL.ControlMapeado.PatentesDe(usuario);

                var mapeadosAhora = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var m in mapeos)
                {
                    try
                    {
                        object control = EncontrarControl(form, m.NombreControl);
                        if (control == null) continue;

                        string key = form.Name + "." + m.NombreControl;
                        mapeadosAhora.Add(key);

                        bool tieneAcceso = BLL.ControlMapeado.TieneAcceso(m, esAdmin, patentesUsuario);
                        SetVisible(control, tieneAcceso);
                        SetEnabled(control, tieneAcceso);
                        if (tieneAcceso) _ocultadosPorNosotros.Remove(key);
                        else             _ocultadosPorNosotros.Add(key);
                    }
                    catch (Exception exMapeo)
                    {
                        System.Diagnostics.Trace.TraceError(
                            $"[ManejadorSeguridad.AplicarSeguridad] Formulario '{form.Name}', control '{m.NombreControl}': {exMapeo.Message}");
                    }
                }

                string prefijo = form.Name + ".";
                foreach (string key in _ocultadosPorNosotros.ToList())
                {
                    if (!key.StartsWith(prefijo, StringComparison.OrdinalIgnoreCase)) continue;
                    if (mapeadosAhora.Contains(key)) continue;
                    string ctrlName = key.Substring(prefijo.Length);
                    object control = EncontrarControl(form, ctrlName);
                    if (control != null) { SetVisible(control, true); SetEnabled(control, true); }
                    _ocultadosPorNosotros.Remove(key);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError($"[ManejadorSeguridad.AplicarSeguridad] Formulario '{form.Name}': {ex.Message}");
            }
        }

        public static void ActualizarSeguridadFormulariosAbiertos(BE.Usuario usuario)
        {
            if (usuario == null) return;
            foreach (Form f in Application.OpenForms.Cast<Form>().ToList())
                AplicarSeguridad(f, usuario);
        }

        private static void SetVisible(object control, bool visible)
        {
            if (control is Control c)               c.Visible = visible;
            else if (control is ToolStripItem tsi)  tsi.Visible = visible;
        }

        private static void SetEnabled(object control, bool enabled)
        {
            if (control is Control c)               c.Enabled = enabled;
            else if (control is ToolStripItem tsi)  tsi.Enabled = enabled;
        }

        private static object EncontrarControl(Form form, string nombre)
        {
            Control[] m = form.Controls.Find(nombre, true);
            if (m.Length > 0) return m[0];

            foreach (Control c in form.Controls)
                if (c is ToolStrip ts)
                {
                    object found = BuscarEnToolStrip(ts.Items, nombre);
                    if (found != null) return found;
                }
            return null;
        }

        private static object BuscarEnToolStrip(ToolStripItemCollection items, string nombre)
        {
            foreach (ToolStripItem item in items)
            {
                if (string.Equals(item.Name, nombre, StringComparison.OrdinalIgnoreCase)) return item;
                if (item is ToolStripDropDownItem dd)
                {
                    object found = BuscarEnToolStrip(dd.DropDownItems, nombre);
                    if (found != null) return found;
                }
            }
            return null;
        }
    }
}
