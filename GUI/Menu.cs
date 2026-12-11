using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;
using Servicios.Multiidioma;

namespace GUI
{
    public partial class Menu : Form, IIdiomaObserver
    {
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F1)
            {
                Ayuda.AyudaEnLinea.Mostrar(this, ActiveMdiChild?.GetType().Name ?? "General", (ActiveMdiChild as FormBase)?.TextoAyudaAdicional);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private System.Windows.Forms.Timer _timerIntegridad;

        private bool _suprimirIdiomaMenu = false;
        private int _alertasCount = -1;

        private static string Tx(string key, string fallback)
        {
            var t = Traductor.ObtenerTraducciones(GestorIdioma.IdiomaActual);
            return t.ContainsKey(key) ? t[key].Texto : fallback;
        }
        private BE.Usuario _usuarioActivo;

        public Menu()
        {
            InitializeComponent();
            InicializarUsabilidad();
            InicializarPestanias();
            AplicarEstiloMenu();

            ReconstruirComboIdioma(Traductor.ObtenerIdiomas());

            _usuarioActivo = new BLL.Usuario().ObtenerUsuarioActivo();

            if (_usuarioActivo != null)
            {
                ActualizarTitulo();

                PreferenciasUI.Cargar(_usuarioActivo.Id);
                PreferenciasUI.Aplicar(this);
            }

            if (_usuarioActivo != null)
                try { new BLL.Cliente().AplicarCambiosDePlanProgramados(DateTime.Today); }
                catch (Exception ex) { System.Diagnostics.Trace.TraceError("[Menu] Cambios de plan programados: " + ex.Message); }

            RefrescarTextoAlertas();

            AplicarPermisos(_usuarioActivo?.Permisos);
        }

        private void AyudaItem_Click(object sender, EventArgs e)
            => Ayuda.AyudaEnLinea.Mostrar(this, ActiveMdiChild?.GetType().Name ?? "General", (ActiveMdiChild as FormBase)?.TextoAyudaAdicional);

        private void AlertasItem_Click(object sender, EventArgs e)
        {
            AbrirUnico(() => new AlertasForm());
            ActualizarBadgeAlertas();
        }

        internal T AbrirUnico<T>(Func<T> crear, Action<T> alReactivar = null) where T : Form
        {
            foreach (Form hijo in this.MdiChildren)
            {
                if (hijo is T existente)
                {
                    alReactivar?.Invoke(existente);
                    existente.BringToFront();
                    return existente;
                }
            }
            var nuevo = crear();
            nuevo.MdiParent = this;
            nuevo.Show();
            return nuevo;
        }

        private void ActualizarTitulo()
        {
            if (_usuarioActivo == null) return;
            string rol = _usuarioActivo.Perfil;
            if (!string.IsNullOrEmpty(rol))
            {
                string clave = "perm.rol." + rol.ToLowerInvariant().Replace(" ", "").Replace("(", "").Replace(")", "");
                rol = Tx(clave, rol);
            }
            this.Text = "WardrobeFlow: " + _usuarioActivo.Username +
                        (!string.IsNullOrEmpty(rol) ? "  [" + rol + "]" : "");
        }

        private void RefrescarTextoAlertas()
        {
            string baseTxt = Tx("mnu.alertas", "Alertas");
            alertasItem.Text      = _alertasCount > 0 ? $"{baseTxt} ({_alertasCount})" : baseTxt;
            alertasItem.ForeColor = _alertasCount > 0 ? Tema.Dorado : Color.White;
        }

        internal void ActualizarBadgeAlertas()
        {
            System.Threading.Tasks.Task.Run(() =>
            {
                int n;
                try { n = new BLL.PanelAlertas().ContarNoLeidas(_usuarioActivo); } catch { n = 0; }
                try
                {
                    if (!IsHandleCreated || IsDisposed) return;
                    this.BeginInvoke(new Action(() =>
                    {
                        if (IsDisposed) return;
                        _alertasCount = n;
                        RefrescarTextoAlertas();
                    }));
                }
                catch { }
            });
        }

        private void MiPerfil_Click(object sender, EventArgs e)
        {
            using (var f = new MiPerfilForm(_usuarioActivo))
                f.ShowDialog(this);
        }

        private static Bitmap GenerarTileWF()
        {
            const int TW = 80, TH = 74;
            var bmp = new Bitmap(TW * 2, TH * 2);

            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Tema.RosaPalido);
                g.SmoothingMode     = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAlias;

                var tinta = Color.FromArgb(40, 180, 70, 100);

                using (var fontW = new Font("Georgia", 22, FontStyle.Bold, GraphicsUnit.Point))
                using (var fontF = new Font("Georgia", 18, FontStyle.Bold, GraphicsUnit.Point))
                using (var br    = new SolidBrush(tinta))
                {
                    g.DrawString("W", fontW, br, 0,      0);
                    g.DrawString("F", fontF, br, 24,     20);
                    g.DrawString("W", fontW, br, TW,     0);
                    g.DrawString("F", fontF, br, TW + 24, 20);

                    g.DrawString("W", fontW, br, TW / 2f,       TH);
                    g.DrawString("F", fontF, br, TW / 2f + 24,  TH + 20);
                    g.DrawString("W", fontW, br, TW / 2f + TW,  TH);
                    g.DrawString("F", fontF, br, TW / 2f + TW + 24, TH + 20);
                }
            }

            return bmp;
        }

        private void AplicarEstiloMenu()
        {
            menuStrip1.Renderer = new Estilos.MenuRenderer();

            var textoOscuro = Tema.Tinta;
            var margenChip = new Padding(3, 3, 3, 3);

            void Estilizar(ToolStripMenuItem item, Color? foreColor = null)
            {
                item.Margin = margenChip;
                if (foreColor.HasValue) item.ForeColor = foreColor.Value;
            }

            Estilizar(panelControlToolStripMenuItem, textoOscuro);
            Estilizar(ventanaToolStripMenuItem, textoOscuro);
            Estilizar(suscriptoresToolStripMenuItem, textoOscuro);
            Estilizar(inventarioToolStripMenuItem, textoOscuro);
            Estilizar(ventasToolStripMenuItem, textoOscuro);
            Estilizar(auditoriaToolStripMenuItem, textoOscuro);
            Estilizar(gestionToolStripMenuItem, textoOscuro);
            Estilizar(usuarioToolStripMenuItem);
            Estilizar(alertasItem);
        }

        private void AplicarPermisos(List<BE.Permiso> permisos)
        {
            bool esAdmin = _usuarioActivo?.EsAdministrador == true;
            var nombresMenu = (permisos ?? new List<BE.Permiso>())
                .Where(p => !string.IsNullOrEmpty(p.NombreMenu))
                .Select(p => p.NombreMenu);

            var visibilidad = BLL.MenuVisibilidad.Resolver(nombresMenu, esAdmin);

            var items = new ToolStripMenuItem[]
            {
                panelControlToolStripMenuItem, inventarioToolStripMenuItem,
                prendasToolStripMenuItem, controlStockToolStripMenuItem, inspeccionDevolucionToolStripMenuItem,
                listaEsperaToolStripMenuItem,
                clientesToolStripMenuItem, planesToolStripMenuItem,
                renovacionSuscripcionToolStripMenuItem, cobroSuscripcionToolStripMenuItem,
                pedidosVentaToolStripMenuItem, pedidosRealizadosToolStripMenuItem,
                nuevaContratacionToolStripMenuItem, contratacionesPendientesToolStripMenuItem,
                centroDecisionesToolStripMenuItem,
                gestionPromocionesToolStripMenuItem,
                revisionContablePromocionesToolStripMenuItem, promocionesVigentesToolStripMenuItem,
                usuariosToolStripMenuItem, perfilesToolStripMenuItem, idiomasToolStripMenuItem,
                historialUsuariosToolStripMenuItem, backupToolStripMenuItem, integridadToolStripMenuItem,
                bitSistemaToolStripMenuItem, bitNegocioToolStripMenuItem, reporteJornadaToolStripMenuItem,
                suscriptoresToolStripMenuItem, ventasToolStripMenuItem, cajaToolStripMenuItem,
                promocionesToolStripMenuItem,
                auditoriaToolStripMenuItem,
                analisisAbandonoToolStripMenuItem, ventasVendedorToolStripMenuItem, analisisRotacionToolStripMenuItem,
                analisisMantenimientoToolStripMenuItem, analisisEscasezToolStripMenuItem, recomendacionPrendasToolStripMenuItem,
                grpUsuarios, grpSistema, gestionToolStripMenuItem
            };
            foreach (var item in items)
                if (item != null)
                    item.Visible = visibilidad.TryGetValue(item.Name, out bool v) && v;
        }

        public void RefrescarSeguridad()
        {
            if (!BLL.Sesion.Activa) return;
            try
            {
                var permisos = BLL.Sesion.RefrescarPermisos();
                if (permisos == null) return;
                var usuario  = BLL.Sesion.Usuario;
                AplicarPermisos(permisos);
                ManejadorSeguridad.ActualizarSeguridadFormulariosAbiertos(usuario);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("[Menu.RefrescarSeguridad] " + ex.Message);
            }
        }

        public static void RefrescarSeguridadAbierta()
        {
            foreach (Form f in Application.OpenForms.Cast<Form>().ToList())
            {
                if (f is Menu m) { m.RefrescarSeguridad(); return; }
            }
        }

        private void cerrarSesionToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var t = Traductor.ObtenerTraducciones(GestorIdioma.IdiomaActual);
            string T(string key, string fallback) => t.ContainsKey(key) ? t[key].Texto : fallback;

            if (FormBase.MostrarConfirmacionSiNo(this,
                    T("dlg.cerrarsesion.msg", "¿Está seguro que desea cerrar la sesión?"),
                    T("dlg.cerrarsesion.titulo", "Cerrar Sesión")))
            {
                new BLL.Usuario().Logout(nameof(Menu));
                Application.Restart();
            }
        }

        private void panelControlToolStripMenuItem_Click(object sender, EventArgs e)
        {
            foreach (Form hijo in this.MdiChildren)
            {
                if (hijo is DashboardForm || hijo is DashboardVendedor ||
                    hijo is DashboardDeposito || hijo is DashboardLogistica)
                { hijo.BringToFront(); return; }
            }
            CrearDashboardDelRol().Show();
        }

        private static readonly Dictionary<string, Func<Form>> _dashboardFactory =
            new Dictionary<string, Func<Form>>(StringComparer.OrdinalIgnoreCase)
            {
                { "Vendedor",             () => new DashboardVendedor()     },
                { "Deposito",             () => new DashboardDeposito()     },
                { "OperadorLogistico",    () => new DashboardLogistica()     },
            };

        private Form CrearDashboardDelRol()
        {
            string perfil   = _usuarioActivo?.Perfil ?? "";
            var    permisos = _usuarioActivo?.Permisos;
            Form dash = _dashboardFactory.TryGetValue(perfil, out Func<Form> factory)
                ? factory()
                : new DashboardForm(permisos);
            dash.MdiParent = this;
            return dash;
        }

        private void bitSistemaToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirUnico(() => new Bitacora("sistema"), b => b.SeleccionarTab("sistema"));
        }

        private void bitNegocioToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirUnico(() => new Bitacora("negocio"), b => b.SeleccionarTab("negocio"));
        }

        private void reporteJornadaToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirUnico(() => new ReporteJornadaForm(_usuarioActivo?.Permisos));
        }

        private void ReporteNegocio_Click(object sender, EventArgs e)
        {
            var reporte = BLL.MenuVisibilidad.ReporteDelItem((sender as ToolStripItem)?.Name);
            if (reporte == null) return;
            var abierto = MdiChildren.OfType<ReporteNegocioForm>().FirstOrDefault(f => f.Reporte == reporte.Value);
            if (abierto != null) { abierto.Activate(); return; }
            new ReporteNegocioForm(reporte.Value) { MdiParent = this }.Show();
        }

        private void usuariosToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirUnico(() => new Usuarios());
        }

        private void perfilesToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirUnico(() => new GestorPermisos());
        }

        private void idiomasToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirUnico(() => new FormIdiomas());
        }

        private void historialUsuariosToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirUnico(() => new VersionHistorialForm());
        }

        private void backupToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (var form = new BackupForm())
                form.ShowDialog(this);
        }

        private void prendasToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirUnico(() => new Prendas());
        }

        private void controlStockToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirUnico(() => new ControlStockForm());
        }

        private void inspeccionDevolucionToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirUnico(() => new InspeccionDevolucionForm());
        }

        private void clientesToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirUnico(() => new Clientes());
        }

        private void planesToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirUnico(() => new Planes());
        }

        private void renovacionSuscripcionToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirUnico(() => new RenovacionSuscripcionForm());
        }

        private void cobroSuscripcionToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirUnico(() => new CobroSuscripcionForm());
        }

        private void listaEsperaToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirUnico(() => new ListaEsperaForm());
        }

        private void nuevaContratacionToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (var form = new NuevaContratacionForm())
            {
                if (form.ShowDialog(this) != DialogResult.OK) return;
                form.MostrarResultado(this);
            }
        }

        private void contratacionesPendientesToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirUnico(() => new ContratacionesPendientesForm());
        }

        private void centroDecisionesToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirUnico(() => new CentroDecisionesForm());
        }

        private void gestionPromocionesToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirUnico(() => new PromocionesAdministracionForm());
        }

        private void revisionContablePromocionesToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirUnico(() => new PromocionesContabilidadForm());
        }

        private void promocionesVigentesToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirUnico(() => new PromocionesVigentesForm());
        }

        private void pedidosVentaToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirUnico(() => new PedidosVenta());
        }

        private void pedidosRealizadosToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirUnico(() => new PedidosRealizados());
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            foreach (Control c in Controls)
            {
                if (c.GetType().Name == "MdiClient")
                {
                    c.BackColor             = Tema.RosaPalido;
                    c.BackgroundImage       = GenerarTileWF();
                    c.BackgroundImageLayout = ImageLayout.Tile;
                    break;
                }
            }

            GestorIdioma.SuscribirObservador(this);
            if (BLL.PanelAlertas.PuedeVerIntegridad(_usuarioActivo))
            {
                _timerIntegridad = new System.Windows.Forms.Timer { Interval = 30 * 60 * 1000 };
                _timerIntegridad.Tick += TimerIntegridad_Tick;
                _timerIntegridad.Start();
            }

            var dash = CrearDashboardDelRol();
            dash.Show();
            try { PreferenciasUI.Aplicar(dash); } catch { }

            ActualizarBadgeAlertas();

            BLL.BackupProgramado.Iniciar();
            BeginInvoke(new Action(MostrarAvisoBackupLogin));
            DespuesDeLaGuia(Inteligencia.AvisosInicioSesion.Preparar(this));

            string codigoPref = _usuarioActivo?.IdIdioma ?? GestorIdioma.IdiomaActual?.Id ?? "ES";
            System.Threading.Tasks.Task.Run(() =>
            {
                try
                {
                    var svc      = new BLL.IdiomaService();
                    var dictTrad = svc.CargarTraducciones(codigoPref);
                    var idiomas  = svc.ObtenerIdiomasActivosComoIdioma();

                    if (!IsHandleCreated || IsDisposed) return;
                    this.BeginInvoke(new Action(() =>
                    {
                        if (IsDisposed) return;
                        if (idiomas.Count > 0)
                        {
                            GestorIdioma.SetIdiomasDisponibles(idiomas);
                            ReconstruirComboIdioma(idiomas);
                        }
                        foreach (var idm in Traductor.ObtenerIdiomas())
                        {
                            if (idm.Id != codigoPref) continue;
                            GestorIdioma.CambiarIdioma(idm, dictTrad);
                            SeleccionarIdiomaEnCombo(codigoPref);
                            break;
                        }
                    }));
                }
                catch
                {
                    try
                    {
                        if (IsHandleCreated && !IsDisposed)
                            this.BeginInvoke(new Action(() =>
                            {
                                if (!IsDisposed) Traducir(GestorIdioma.IdiomaActual);
                            }));
                    }
                    catch (InvalidOperationException) { }
                }
            });
        }

        private void cerrarTodasLasVentanasToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (this.MdiChildren.Length == 0) return;

            var t = Traductor.ObtenerTraducciones(GestorIdioma.IdiomaActual);
            string T(string key, string fallback) => t.ContainsKey(key) ? t[key].Texto : fallback;

            if (!FormBase.MostrarConfirmacionSiNo(this,
                    T("dlg.cerrartodas.msg", "¿Cerrar todas las ventanas abiertas?"),
                    T("dlg.cerrartodas.titulo", "Cerrar Todas las Ventanas")))
                return;

            foreach (Form hijo in this.MdiChildren)
                hijo.Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _timerIntegridad?.Stop();
            _timerIntegridad?.Dispose();
            BLL.BackupProgramado.Detener();
            GestorIdioma.DesuscribirObservador(this);
            base.OnFormClosing(e);
        }

        private void MostrarAvisoBackupLogin()
        {
            var r = BLL.Backup.TomarAvisoLogin();
            if (r == null) return;

            var t = Traductor.ObtenerTraducciones(GestorIdioma.IdiomaActual);
            string T(string k, string fb) => t.ContainsKey(k) ? t[k].Texto : fb;

            string msg = _usuarioActivo != null && _usuarioActivo.EsAdministrador
                ? string.Format(T("msg.backup.auto.fallo.admin",
                      "No se pudo hacer el backup automático al iniciar sesión.\n\nRuta: {0}\nError: {1}"),
                      r.Ruta, r.Error)
                : T("msg.backup.auto.fallo",
                      "No se pudo hacer el backup automático al iniciar sesión. Avise al Administrador.");
            MessageBox.Show(this, msg, T("msg.backup.auto.titulo", "Backup automático"),
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void TimerIntegridad_Tick(object sender, EventArgs e)
        {
            if (!BLL.PanelAlertas.PuedeVerIntegridad(_usuarioActivo)) return;

            try
            {
                var diag = BLL.Configuracion.ObtenerDiagnostico();

                BLL.Configuracion.RegistrarVerificacionPeriodica(diag);

                if (!diag.Integro)
                {
                    var t = Traductor.ObtenerTraducciones(GestorIdioma.IdiomaActual);
                    string T(string k, string fb) => t.ContainsKey(k) ? t[k].Texto : fb;

                    MessageBox.Show(
                        string.Format(
                            T("alerta.integridad.msg",
                              "ALERTA: Se detectaron problemas de integridad en la tabla Usuario.\n\n" +
                              "Filas con DVH inválido: {0}\n" +
                              "DVV almacenado: {1}  |  DVV calculado: {2}\n\n" +
                              "Vaya a Administrar → Diagnóstico de Integridad para reparar."),
                            diag.FilasRotas.Count,
                            diag.DVVAlmacenado?.ToString() ?? "-",
                            diag.DVVCalculado),
                        T("alerta.integridad.titulo", "Alerta de Integridad"),
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError($"[Menu.TimerIntegridad] Error: {ex.Message}");
            }
        }

        private void integridadToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirUnico(() => new DiagnosticoIntegridadForm());
        }

        public void UpdateLanguage(Idioma idioma)
        {
            if (GestorIdioma.IdiomasDisponibles != null && GestorIdioma.IdiomasDisponibles.Count > 0)
                ReconstruirComboIdioma(GestorIdioma.IdiomasDisponibles);
            Traducir(idioma);
            SeleccionarIdiomaEnCombo(idioma.Id);
        }

        private void Traducir(Idioma idioma)
        {
            var t = Traductor.ObtenerTraducciones(idioma);

            if (t.ContainsKey("lbl.idioma"))
                lblIdioma.Text = t["lbl.idioma"].Texto;

            Aplicar(usuarioToolStripMenuItem,           t);
            Aplicar(miPerfilItem,                       t);
            Aplicar(ayudaItem,                          t);
            Aplicar(panelControlToolStripMenuItem,      t);
            Aplicar(inventarioToolStripMenuItem,        t);
            Aplicar(prendasToolStripMenuItem,           t);
            Aplicar(inspeccionDevolucionToolStripMenuItem, t);
            Aplicar(controlStockToolStripMenuItem,      t);
            Aplicar(listaEsperaToolStripMenuItem,       t);
            Aplicar(suscriptoresToolStripMenuItem,      t);
            Aplicar(ventasToolStripMenuItem,            t);
            Aplicar(clientesToolStripMenuItem,          t);
            Aplicar(planesToolStripMenuItem,            t);
            Aplicar(renovacionSuscripcionToolStripMenuItem, t);
            Aplicar(cobroSuscripcionToolStripMenuItem,  t);
            Aplicar(pedidosVentaToolStripMenuItem,      t);
            Aplicar(pedidosRealizadosToolStripMenuItem, t);
            Aplicar(nuevaContratacionToolStripMenuItem,          t);
            Aplicar(cajaToolStripMenuItem,                       t);
            Aplicar(contratacionesPendientesToolStripMenuItem,   t);
            Aplicar(promocionesToolStripMenuItem,                t);
            Aplicar(centroDecisionesToolStripMenuItem,           t);
            Aplicar(gestionPromocionesToolStripMenuItem,         t);
            Aplicar(revisionContablePromocionesToolStripMenuItem, t);
            Aplicar(promocionesVigentesToolStripMenuItem,        t);
            Aplicar(gestionToolStripMenuItem,           t);
            Aplicar(grpUsuarios,                        t);
            Aplicar(grpSistema,                         t);
            Aplicar(usuariosToolStripMenuItem,          t);
            Aplicar(perfilesToolStripMenuItem,          t);
            Aplicar(idiomasToolStripMenuItem,           t);
            Aplicar(historialUsuariosToolStripMenuItem, t);
            Aplicar(backupToolStripMenuItem,            t);
            Aplicar(integridadToolStripMenuItem,        t);
            Aplicar(auditoriaToolStripMenuItem,         t);
            Aplicar(analisisAbandonoToolStripMenuItem, t);
            Aplicar(ventasVendedorToolStripMenuItem, t);
            Aplicar(analisisRotacionToolStripMenuItem, t);
            Aplicar(analisisMantenimientoToolStripMenuItem, t);
            Aplicar(analisisEscasezToolStripMenuItem, t);
            Aplicar(recomendacionPrendasToolStripMenuItem, t);
            Aplicar(bitSistemaToolStripMenuItem,        t);
            Aplicar(bitNegocioToolStripMenuItem,        t);
            Aplicar(reporteJornadaToolStripMenuItem,    t);
            Aplicar(cerrarSesionToolStripMenuItem,      t);
            Aplicar(ventanaToolStripMenuItem,           t);
            Aplicar(cerrarTodasLasVentanasToolStripMenuItem, t);
            Aplicar(dividirPantallaToolStripMenuItem,   t);
            Aplicar(quitarDivisionToolStripMenuItem,    t);

            ActualizarTitulo();

            RefrescarTextoAlertas();

            Aplicar(guiaItem, t);
            Aplicar(cambiarClaveItem, t);
            Aplicar(acercaDeItem, t);
            ActualizarBarraUbicacionDiferida();
        }

        private static void Aplicar(ToolStripMenuItem item,
            IDictionary<string, Traduccion> t)
        {
            if (item != null && item.Tag != null && t.ContainsKey(item.Tag.ToString()))
                item.Text = t[item.Tag.ToString()].Texto;
        }

        private void ReconstruirComboIdioma(IList<Idioma> idiomas)
        {
            _suprimirIdiomaMenu = true;
            cmbIdiomaMenu.ComboBox.DataSource    = null;
            cmbIdiomaMenu.ComboBox.DisplayMember = "Nombre";
            cmbIdiomaMenu.ComboBox.ValueMember   = "Id";
            cmbIdiomaMenu.ComboBox.DataSource    = new List<Idioma>(idiomas);
            _suprimirIdiomaMenu = false;
            SeleccionarIdiomaEnCombo(GestorIdioma.IdiomaActual?.Id ?? "ES");
        }

        private void SeleccionarIdiomaEnCombo(string codigo)
        {
            if (cmbIdiomaMenu.ComboBox?.Items == null) return;
            for (int i = 0; i < cmbIdiomaMenu.ComboBox.Items.Count; i++)
                if (cmbIdiomaMenu.ComboBox.Items[i] is Idioma idm &&
                    string.Equals(idm.Id, codigo, StringComparison.OrdinalIgnoreCase))
                {
                    if (cmbIdiomaMenu.SelectedIndex != i)
                    {
                        bool prev = _suprimirIdiomaMenu;
                        _suprimirIdiomaMenu = true;
                        cmbIdiomaMenu.SelectedIndex = i;
                        _suprimirIdiomaMenu = prev;
                    }
                    break;
                }
        }

        private void CmbIdiomaMenu_Changed(object sender, EventArgs e)
        {
            if (_suprimirIdiomaMenu) return;
            var idioma = cmbIdiomaMenu.SelectedItem as Idioma;
            if (idioma == null) return;

            try
            {
                var dictTrad = new BLL.IdiomaService().CargarTraducciones(idioma.Id);
                GestorIdioma.CambiarIdioma(idioma, dictTrad);
            }
            catch { GestorIdioma.CambiarIdioma(idioma); }

            try
            {
                if (_usuarioActivo != null)
                    new BLL.Usuario().GuardarPreferenciaIdioma(_usuarioActivo.Id, idioma.Id);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError($"[Menu] Error al guardar preferencia de idioma: {ex.Message}");
            }
        }
    }
}
