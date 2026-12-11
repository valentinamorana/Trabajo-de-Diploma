using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Servicios.Multiidioma;

namespace GUI
{
    public partial class Menu
    {
        private readonly List<Form> _dialogosAbiertos = new List<Form>();
        private readonly HashSet<Form> _hijosObservados = new HashSet<Form>();
        private Timer _timerGuia;

        private BLL.SecuenciaDespuesDeLaGuia _secuenciaGuia;

        private BLL.ColaHastaVentanaLibre _colaVentanaLibre;
        private Timer _timerVentanaLibre;

        [DllImport("user32.dll")]
        private static extern bool IsWindowEnabled(IntPtr hWnd);

        private void InicializarUsabilidad()
        {
            _colaVentanaLibre = new BLL.ColaHastaVentanaLibre(VentanaLibre);
            _secuenciaGuia = new BLL.SecuenciaDespuesDeLaGuia(CuandoLaVentanaEsteLibre);

            MdiChildActivate += (s, e) =>
            {
                try
                {
                    var hijo = ActiveMdiChild;
                    if (hijo != null && _hijosObservados.Add(hijo))
                        hijo.FormClosed += (s2, e2) =>
                        {
                            _hijosObservados.Remove(hijo);
                            ActualizarBarraUbicacionDiferida();
                        };
                }
                catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("[Menu] Barra de ubicación: " + ex.Message); }
                ActualizarBarraUbicacion();
            };
        }

        private void LblAyudaBarra_Click(object sender, EventArgs e)
            => Ayuda.AyudaEnLinea.Mostrar(this, ActiveMdiChild?.GetType().Name ?? "General", (ActiveMdiChild as FormBase)?.TextoAyudaAdicional);

        private void GuiaItem_Click(object sender, EventArgs e) => MostrarGuia(new BLL.GuiaPrimerUso());

        private void AcercaDeItem_Click(object sender, EventArgs e) => MostrarAcercaDe();

        private void CambiarClaveItem_Click(object sender, EventArgs e)
        {
            using (var dlg = new CambioClaveObligatorioForm(ModoCambioClave.Voluntario))
                dlg.ShowDialog(this);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            ActualizarBarraUbicacion();
            ProgramarGuiaDePrimerUso();
        }

        internal void DespuesDeLaGuia(Action accion) => _secuenciaGuia?.Agregar(accion);

        internal void CuandoLaVentanaEsteLibre(Action accion)
        {
            if (accion == null || IsDisposed) return;
            try
            {
                if (IsHandleCreated) BeginInvoke(new Action(() => EncolarHastaVentanaLibre(accion)));
                else EncolarHastaVentanaLibre(accion);
            }
            catch (InvalidOperationException) { }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("[Menu] Acción tras los avisos: " + ex.Message); }
        }

        private void EncolarHastaVentanaLibre(Action accion)
        {
            if (IsDisposed) return;
            _colaVentanaLibre.Agregar(accion);
            if (_colaVentanaLibre.Procesar() || _timerVentanaLibre != null) return;
            _timerVentanaLibre = new Timer { Interval = 400 };
            _timerVentanaLibre.Tick += (s, e) =>
            {
                if (!IsDisposed && !_colaVentanaLibre.Procesar()) return;
                _timerVentanaLibre?.Stop();
                _timerVentanaLibre?.Dispose();
                _timerVentanaLibre = null;
            };
            _timerVentanaLibre.Start();
        }

        private bool VentanaLibre() =>
            IsHandleCreated && IsWindowEnabled(Handle) && !OwnedForms.Any(f => f.Visible && f.Modal);

        internal void InformarDialogo(Form dialogo, bool abierto)
        {
            try
            {
                if (dialogo == null || !BLL.MapaNavegacion.EsDialogoDelMenu(dialogo.GetType().Name)) return;
                _dialogosAbiertos.Remove(dialogo);
                if (abierto) _dialogosAbiertos.Add(dialogo);
                ActualizarBarraUbicacion();
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("[Menu] Barra de ubicación: " + ex.Message); }
        }

        private void ActualizarBarraUbicacionDiferida()
        {
            try
            {
                if (IsHandleCreated && !IsDisposed) BeginInvoke(new Action(ActualizarBarraUbicacion));
                else ActualizarBarraUbicacion();
            }
            catch (InvalidOperationException) { }
        }

        internal void ActualizarBarraUbicacion()
        {
            try { ActualizarBarraUbicacionSinProteger(); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("[Menu] No se pudo actualizar la barra de ubicación: " + ex.Message);
            }
        }

        private void ActualizarBarraUbicacionSinProteger()
        {
            if (barraUbicacion == null || IsDisposed) return;

            _dialogosAbiertos.RemoveAll(d => d == null || d.IsDisposed);
            Form activa = _dialogosAbiertos.Count > 0 ? _dialogosAbiertos[_dialogosAbiertos.Count - 1] : ActiveMdiChild;
            string formulario = activa?.GetType().Name;

            var t = Traductor.ObtenerTraducciones(GestorIdioma.IdiomaActual);
            string T(string clave, string fallback) => Traductor.Resolver(clave, fallback, null, t);

            string ruta;
            if (activa == null)
                ruta = T("ux.barra.inicio", "Inicio");
            else
            {
                var entradas = BLL.MapaNavegacion.EntradasDe(formulario);
                if (activa is ReporteNegocioForm reporte)
                    entradas = entradas.Where(p => p.ItemMenu == BLL.MenuVisibilidad.ItemDelReporte(reporte.Reporte)).ToList();
                var recorridos = entradas
                    .Select(p => RecorridoDelItem(p.ItemMenu, t))
                    .Where(r => r != null)
                    .ToList();
                ruta = BLL.MapaNavegacion.ArmarRuta(recorridos, activa.Text);
            }

            var propia = (activa as FormBase)?.PistaPropia;
            string pista = propia.HasValue
                ? T(propia.Value.Clave, propia.Value.TextoEs)
                : T(BLL.MapaNavegacion.ClavePista(formulario), BLL.MapaNavegacion.PistaEs(formulario));

            const string UbicacionDeFabrica = "Usted está en: {0}", UsuarioDeFabrica = "{0} · {1}";
            lblUbicacion.Text        = BLL.MapaNavegacion.FormatoSeguro(T("ux.barra.ubicacion", UbicacionDeFabrica), UbicacionDeFabrica, ruta);
            lblUbicacion.ToolTipText = lblUbicacion.Text;
            lblPista.Text            = pista;
            lblPista.ToolTipText     = pista;

            if (_usuarioActivo != null)
            {
                string rol = RolTraducido(_usuarioActivo);
                lblUsuarioBarra.Text = string.IsNullOrEmpty(rol)
                    ? _usuarioActivo.Username
                    : BLL.MapaNavegacion.FormatoSeguro(T("ux.barra.usuario", UsuarioDeFabrica), UsuarioDeFabrica, _usuarioActivo.Username, rol);
            }
            else lblUsuarioBarra.Text = string.Empty;

            lblAyudaBarra.Text        = T("ux.barra.f1", "F1: Ayuda");
            lblAyudaBarra.ToolTipText = T("ux.barra.f1.tip", "Abre la ayuda de la pantalla activa.");
        }

        private IList<string> RecorridoDelItem(string nombreItem, IDictionary<string, Traduccion> t)
        {
            ToolStripItem encontrado = BuscarItem(menuStrip1.Items, nombreItem);
            if (encontrado == null) return null;

            var niveles = new List<string>();
            for (ToolStripItem it = encontrado; it != null; it = it.OwnerItem)
            {
                string tag   = it.Tag as string;
                string texto = !string.IsNullOrEmpty(tag) ? Traductor.Resolver(tag, it.Text, null, t) : it.Text;
                niveles.Insert(0, (texto ?? string.Empty).Replace("&&", "\u0001").Replace("&", "").Replace("\u0001", "&"));
            }
            return niveles;
        }

        private ToolStripItem BuscarItem(ToolStripItemCollection items, string nombre)
        {
            if (string.IsNullOrEmpty(nombre)) return null;
            var campo = typeof(Menu).GetField(nombre,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (campo?.GetValue(this) is ToolStripItem item && string.Equals(item.Name, nombre, StringComparison.Ordinal))
                return item;
            ToolStripItem[] encontrados = items.Find(nombre, true);
            return encontrados.Length > 0 ? encontrados[0] : null;
        }

        internal static string RolTraducido(BE.Usuario usuario)
        {
            string rol = usuario?.Perfil;
            if (string.IsNullOrEmpty(rol)) return string.Empty;
            string clave = "perm.rol." + rol.ToLowerInvariant().Replace(" ", "").Replace("(", "").Replace(")", "");
            return Tx(clave, rol);
        }

        private void ProgramarGuiaDePrimerUso()
        {
            bool programada = false;
            try
            {
                if (_usuarioActivo == null || !Environment.UserInteractive) return;
                if (BLL.GuiaPrimerUso.SuprimidaPorEntorno(Environment.GetCommandLineArgs().Skip(1),
                        Environment.GetEnvironmentVariable("WARDROBEFLOW_SIN_GUIA"))) return;

                var preferencia = new BLL.GuiaPrimerUso();
                if (!preferencia.DebeMostrarse(_usuarioActivo.Username)) return;

                _timerGuia = new Timer { Interval = 400 };
                _timerGuia.Tick += (s, e) =>
                {
                    if (IsDisposed) { _timerGuia.Stop(); return; }
                    if (!VentanaLibre()) return;
                    _timerGuia.Stop();
                    _timerGuia.Dispose();
                    _timerGuia = null;
                    try { MostrarGuia(preferencia); }
                    finally { _secuenciaGuia.Resolver(); }
                };
                _timerGuia.Start();
                programada = true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("[Menu] Guía de primer uso: " + ex.Message);
            }
            finally
            {
                if (!programada) _secuenciaGuia.Resolver();
            }
        }

        private void MostrarGuia(BLL.GuiaPrimerUso preferencia)
        {
            if (_usuarioActivo == null) return;
            try
            {
                using (var guia = new GuiaPrimerUsoForm(_usuarioActivo, preferencia))
                    guia.ShowDialog(this);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("[Menu] Guía de primer uso: " + ex.Message);
            }
        }

        private void MostrarAcercaDe()
        {
            try
            {
                using (var acercaDe = new AcercaDeForm())
                    acercaDe.ShowDialog(this);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("[Menu] Acerca de WardrobeFlow: " + ex.Message);
            }
        }
    }
}
