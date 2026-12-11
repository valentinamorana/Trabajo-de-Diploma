#if !DEBUG
#error La herramienta de capturas solo se compila en Debug: no va en el instalador ni en la solución de Release.
#endif
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Capturas
{
    internal sealed class Captura
    {
        public string Nombre;
        public string Usuario;
        public Func<Form> Crear;
        public Action Antes;
        public Action<Form>[] Pasos = new Action<Form>[0];
        public Action<Form> AbreDialogo;
        public string Manual;
    }

    internal static class Program
    {
        private static readonly Assembly Gui = Assembly.Load("GUI");
        private static string _carpeta;
        private static readonly List<string> Registro = new List<string>();
        private static readonly List<string> Pendientes = new List<string>();
        private static readonly ConcurrentDictionary<IntPtr, DateTime> Vistas = new ConcurrentDictionary<IntPtr, DateTime>();
        private static readonly ConcurrentDictionary<IntPtr, bool> Permitidas = new ConcurrentDictionary<IntPtr, bool>();
        private static volatile string _actual;
        private static BE.Prenda _prendaCu20;
        private static Size _tamano = new Size(1366, 768);
        private static string _idioma;

        [STAThread]
        private static int Main(string[] args)
        {
            _carpeta = args.Length > 0 ? args[0] : Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                @"..\..\..\..\..\Entrega Final\Capturas 1.6.2"));
            string filtro = args.Length > 1 && args[1] != "*" ? args[1] : null;
            if (args.Length > 2 && args[2] != "*")
            {
                var partes = args[2].Split('x');
                _tamano = new Size(int.Parse(partes[0]), int.Parse(partes[1]));
            }
            if (args.Length > 3) _idioma = args[3].ToUpperInvariant();
            Directory.CreateDirectory(_carpeta);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var culturaNegocio = new System.Globalization.CultureInfo("es-AR", false);
            culturaNegocio.DateTimeFormat.ShortDatePattern = "dd/MM/yyyy";
            System.Globalization.CultureInfo.DefaultThreadCurrentCulture = culturaNegocio;
            Thread.CurrentThread.CurrentCulture = culturaNegocio;
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => Anotar("  excepción en la pantalla: " + e.Exception.Message);

            string errores = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WardrobeFlow", "Errores");
            string copiaErrores = Path.Combine(Path.GetTempPath(), "wf_capturas_errores_" + Guid.NewGuid().ToString("N"));
            Copiar(errores, copiaErrores);
            try
            {
                Inicializar();
            new Thread(Vigilar) { IsBackground = true }.Start();

                var filtros = filtro?.Split('|');
                foreach (var c in Catalogo())
                    if (filtros == null || filtros.Any(x => c.Nombre.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0))
                        Capturar(c);
            }
            finally
            {
                if (Directory.Exists(errores)) Directory.Delete(errores, true);
                Copiar(copiaErrores, errores);
                if (Directory.Exists(copiaErrores)) Directory.Delete(copiaErrores, true);
            }

            var salida = new List<string>(Registro) { "", "== Sin captura automática ==" };
            salida.AddRange(Pendientes);
            File.WriteAllLines(Path.Combine(_carpeta, "_capturas.log"), salida, Encoding.UTF8);
            return 0;
        }

        private static void Anotar(string s) { lock (Registro) Registro.Add(s); }

        private static void Copiar(string origen, string destino)
        {
            if (!Directory.Exists(origen)) return;
            foreach (var d in Directory.GetDirectories(origen, "*", SearchOption.AllDirectories))
                Directory.CreateDirectory(d.Replace(origen, destino));
            Directory.CreateDirectory(destino);
            foreach (var f in Directory.GetFiles(origen, "*", SearchOption.AllDirectories))
                File.Copy(f, f.Replace(origen, destino), true);
        }

        private static void ContextoUi()
        {
            if (!(SynchronizationContext.Current is WindowsFormsSynchronizationContext))
                SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
        }

        private static void Inicializar()
        {
            var svc = new BLL.IdiomaService();
            var def = Servicios.Multiidioma.Traductor.ObtenerIdiomaDefault();
            var activos = svc.ObtenerIdiomasActivosComoIdioma();
            if (_idioma != null && activos != null)
                def = activos.FirstOrDefault(i => string.Equals(i.Id, _idioma, StringComparison.OrdinalIgnoreCase)) ?? def;
            if (def != null)
            {
                var dict = svc.CargarTraducciones(def.Id);
                if (dict != null && dict.Count > 0) Servicios.Multiidioma.GestorIdioma.CambiarIdioma(def, dict);
                if (activos != null && activos.Count > 0) Servicios.Multiidioma.GestorIdioma.SetIdiomasDisponibles(activos);
            }
            bool ok = BLL.Configuracion.VerificarIntegridadDV(out BLL.ResultadoIntegridad _);
            Anotar("Integridad de la base de capturas: " + (ok ? "correcta" : "con problemas"));
            Anotar("Emails cifrados al iniciar: " + BLL.Cliente.CifrarEmailsEnClaro());
        }

        private static void Sesion(string usuario)
        {
            Seguridad.SessionManager.Logout();
            BLL.PermisosAccion.LimpiarCacheVigencia();
            if (usuario == null) return;
            var u = new DAL.Usuario().ObtenerPorUsername(usuario) ?? throw new InvalidOperationException("No existe el usuario " + usuario);
            u.Permisos = new BLL.Familia().ObtenerPermisosEfectivos(u.Rol ?? u.Perfil);
            Seguridad.SessionManager.Login(u);
        }

        private static void Esperar(int ms)
        {
            var fin = DateTime.Now.AddMilliseconds(ms);
            while (DateTime.Now < fin) { ContextoUi(); Application.DoEvents(); ContextoUi(); Thread.Sleep(15); }
        }

        private static void Capturar(Captura c)
        {
            _actual = c.Nombre;
            Anotar("== " + c.Nombre);
            if (c.Manual != null) { Pendientes.Add(c.Nombre + ": " + c.Manual); Anotar("  sin captura: " + c.Manual); return; }
            Form f = null;
            try
            {
                Sesion(c.Usuario);
                c.Antes?.Invoke();
                ContextoUi();
                f = c.Crear();
                var form = f;
                f.HandleCreated += (s, e) => Permitidas[form.Handle] = true;
                f.StartPosition = FormStartPosition.Manual;
                f.Location = new Point(20, 20);
                f.ShowInTaskbar = false;
                if (f.FormBorderStyle == FormBorderStyle.Sizable) f.Size = _tamano;
                f.Show();
                Esperar(2500);
                foreach (var paso in c.Pasos) { ContextoUi(); paso(f); Esperar(1200); }
                if (c.AbreDialogo != null) { CapturarDialogo(c, f); return; }
                Esperar(600);
                Guardar(f, c.Nombre);
            }
            catch (Exception ex)
            {
                Anotar("  ERROR: " + ex.GetBaseException().Message);
                Pendientes.Add(c.Nombre + ": falló la captura automática (" + ex.GetBaseException().Message + ")");
            }
            finally
            {
                foreach (Form abierta in Application.OpenForms.Cast<Form>().ToList())
                    try { abierta.Close(); abierta.Dispose(); } catch { }
                Esperar(300);
                Permitidas.Clear();
                Seguridad.SessionManager.Logout();
            }
        }

        private static void CapturarDialogo(Captura c, Form principal)
        {
            bool hecho = false;
            var t = new System.Windows.Forms.Timer { Interval = 1800 };
            t.Tick += (s, e) =>
            {
                t.Stop();
                var dlg = Application.OpenForms.Cast<Form>().LastOrDefault(x => x != principal && x.Visible);
                if (dlg != null)
                {
                    Guardar(dlg, c.Nombre);
                    hecho = true;
                    dlg.DialogResult = DialogResult.Cancel;
                    dlg.Close();
                }
            };
            t.Start();
            c.AbreDialogo(principal);
            Esperar(2500);
            t.Dispose();
            if (!hecho) throw new InvalidOperationException("no se abrió el diálogo esperado");
        }

        private static void Guardar(Form f, string nombre)
        {
            foreach (var t in Todos(f).OfType<TextBoxBase>()) t.SelectionLength = 0;
            using (var bmp = new Bitmap(f.Width, f.Height))
            {
                if (f.GetType().Name == "Login" || f.GetType().Name == "Menu")
                    using (var g = Graphics.FromImage(bmp)) { IntPtr hdc = g.GetHdc(); PrintWindow(f.Handle, hdc, 2); g.ReleaseHdc(hdc); }
                else
                    f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                bmp.Save(Path.Combine(_carpeta, nombre + ".png"), ImageFormat.Png);
            }
            Anotar("  ok: " + nombre + ".png (" + f.Width + "x" + f.Height + ")");
        }

        [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc cb, IntPtr p);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] private static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
        private delegate bool EnumWindowsProc(IntPtr h, IntPtr p);

        private static void Vigilar()
        {
            uint propio = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
            while (true)
            {
                Thread.Sleep(500);
                EnumWindows((h, p) =>
                {
                    GetWindowThreadProcessId(h, out uint pid);
                    if (pid != propio || !IsWindowVisible(h) || Permitidas.ContainsKey(h)) return true;
                    var clase = new StringBuilder(256); GetClassName(h, clase, 256);
                    string k = clase.ToString();
                    if (!(k == "#32770" || k.StartsWith("WindowsForms10.Window"))) return true;
                    var visto = Vistas.GetOrAdd(h, DateTime.Now);
                    if (DateTime.Now - visto > TimeSpan.FromSeconds(6))
                    {
                        var titulo = new StringBuilder(256); GetWindowText(h, titulo, 256);
                        Anotar("  se cerró una ventana emergente: «" + titulo + "» (" + _actual + ")");
                        PostMessage(h, 0x0010, IntPtr.Zero, IntPtr.Zero);
                        Vistas.TryRemove(h, out _);
                    }
                    return true;
                }, IntPtr.Zero);
            }
        }

        private static Type Tipo(string nombre) =>
            Gui.GetType("GUI." + nombre) ?? throw new InvalidOperationException("No existe GUI." + nombre);

        private static Func<Form> F(string tipo, params object[] args) =>
            () => (Form)Activator.CreateInstance(Tipo(tipo), BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                                                  null, args.Length == 0 ? null : args, null);

        private static IEnumerable<Control> Todos(Control raiz)
        {
            foreach (Control c in raiz.Controls)
            {
                yield return c;
                foreach (var h in Todos(c)) yield return h;
            }
        }

        private static T Control<T>(Form f, string nombre) where T : Control =>
            Todos(f).OfType<T>().FirstOrDefault(c => c.Name == nombre);

        private static Action<Form> Fila(string texto, string grilla = null) => f =>
        {
            foreach (var g in Todos(f).OfType<DataGridView>().Where(g => (grilla == null ? g.Visible : g.Name == grilla)))
                foreach (DataGridViewRow r in g.Rows)
                    if (r.Cells.Cast<DataGridViewCell>().Any(c => (c.FormattedValue?.ToString() ?? "").IndexOf(texto, StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        Elegir(g, r.Index);
                        return;
                    }
            Anotar("  aviso: no se encontró una fila con «" + texto + "»");
        };

        private static Action<Form> FilaIndice(int i, string grilla = null) => f =>
        {
            var g = Todos(f).OfType<DataGridView>().FirstOrDefault(x => grilla == null ? x.Visible && x.Rows.Count > 0 : x.Name == grilla);
            if (g != null && g.Rows.Count > i) Elegir(g, i);
            else Anotar("  aviso: no hay fila " + i + (grilla != null ? " en " + grilla : ""));
        };

        private static void Elegir(DataGridView g, int i)
        {
            var celda = g.Rows[i].Cells.Cast<DataGridViewCell>().FirstOrDefault(c => c.Visible);
            g.ClearSelection();
            if (celda != null) g.CurrentCell = celda;
            g.Rows[i].Selected = true;
            if (i >= g.DisplayedRowCount(false)) g.FirstDisplayedScrollingRowIndex = i;
        }

        private static Action<Form> Escribir(string nombre, string texto) => f =>
        {
            var c = Control<TextBox>(f, nombre);
            if (c != null) c.Text = texto; else Anotar("  aviso: no existe " + nombre);
        };

        private static Action<Form> Clic(string textoONombre) => f =>
        {
            var b = Todos(f).OfType<Button>().FirstOrDefault(x => x.Name == textoONombre)
                 ?? Todos(f).OfType<Button>().FirstOrDefault(x => x.Visible && x.Text.IndexOf(textoONombre, StringComparison.OrdinalIgnoreCase) >= 0);
            if (b == null) { Anotar("  aviso: no hay botón «" + textoONombre + "»"); return; }
            if (!b.Enabled) Anotar("  aviso: el botón «" + b.Text + "» está deshabilitado");
            else b.PerformClick();
        };

        private static Action<Form> Pestana(string texto) => f =>
        {
            foreach (var tc in Todos(f).OfType<TabControl>())
                foreach (TabPage p in tc.TabPages)
                    if (p.Text.IndexOf(texto, StringComparison.OrdinalIgnoreCase) >= 0) { tc.SelectedTab = p; return; }
            Anotar("  aviso: no hay pestaña «" + texto + "»");
        };

        private static Action<Form> Combo(string texto, string nombre = null) => f =>
        {
            foreach (var cb in Todos(f).OfType<ComboBox>().Where(x => nombre == null || x.Name == nombre))
                for (int i = 0; i < cb.Items.Count; i++)
                    if ((cb.GetItemText(cb.Items[i]) ?? "").IndexOf(texto, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        cb.SelectedIndex = i;
                        return;
                    }
            Anotar("  aviso: ningún combo tiene «" + texto + "»");
        };

        private static Action<Form> ComboUltimo(string nombre) => f =>
        {
            var cb = Control<ComboBox>(f, nombre);
            if (cb != null && cb.Items.Count > 0) cb.SelectedIndex = cb.Items.Count - 1;
        };

        private static Action<Form> Opcion(string texto) => f =>
        {
            var r = Todos(f).OfType<RadioButton>().FirstOrDefault(x => x.Text.IndexOf(texto, StringComparison.OrdinalIgnoreCase) >= 0);
            if (r != null) r.Checked = true; else Anotar("  aviso: no hay opción «" + texto + "»");
        };

        private static Action<Form> Menu(string item) => f =>
        {
            var tsi = Todos(f).OfType<MenuStrip>().SelectMany(m => Items(m.Items)).FirstOrDefault(x => x.Name == item);
            if (tsi != null) tsi.PerformClick(); else Anotar("  aviso: no hay ítem " + item);
        };

        private static IEnumerable<ToolStripItem> Items(ToolStripItemCollection items)
        {
            foreach (ToolStripItem i in items)
            {
                yield return i;
                if (i is ToolStripDropDownItem d) foreach (var h in Items(d.DropDownItems)) yield return h;
            }
        }

        private static string Dni(string apellido) =>
            new DAL.Cliente().ObtenerTodos().FirstOrDefault(c => c.Apellido == apellido)?.DNI ?? apellido;

        private static void BloquearPorIntentos(string username)
        {
            var u = new DAL.Usuario().ObtenerPorUsername(username);
            if (u.Bloqueado) return;
            var bll = new BLL.Usuario();
            for (int k = 0; k < 3; k++)
            {
                try { bll.Login("Capturas", username, "clave-incorrecta-" + k); }
                catch (BE.LoginException) { }
            }
            Seguridad.ContadorSesion.GetInstance().Resetear();
            var despues = new DAL.Usuario().ObtenerPorUsername(username);
            Anotar("  " + username + ": bloqueado = " + despues.Bloqueado + ", intentos = " + despues.IntentosFallidos);
        }

        private static void ErroresDeEjemplo()
        {
            string carpeta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WardrobeFlow", "Errores");
            if (Directory.Exists(carpeta)) Directory.Delete(carpeta, true);
            Servicios.Serializacion.RegistroErrores.SembrarEjemplos();
        }

        private static Action<Form> VerificarHabilitado(string texto) => f =>
        {
            var b = Todos(f).OfType<Button>().FirstOrDefault(x => x.Visible && x.Text.IndexOf(texto, StringComparison.OrdinalIgnoreCase) >= 0);
            Anotar("  botón «" + (b?.Text ?? texto) + "»: " + (b == null ? "no está" : b.Enabled ? "habilitado" : "deshabilitado"));
        };

        private static Action<Form> PrimerItem(string nombre) => f =>
        {
            var l = Control<ListView>(f, nombre);
            if (l == null || l.Items.Count == 0) { Anotar("  aviso: la lista " + nombre + " está vacía"); return; }
            l.Focus();
            l.Items[0].Selected = true;
            l.Items[0].Focused = true;
        };

        private static Action<Form> OtroItem(string nombre) => f =>
        {
            var cb = Control<ComboBox>(f, nombre);
            if (cb == null || cb.Items.Count < 2) { Anotar("  aviso: el combo " + nombre + " no tiene otra opción"); return; }
            cb.SelectedIndex = cb.SelectedIndex == 0 ? 1 : 0;
        };

        private static BE.SugerenciaPromocion SugerenciaPrecioPromocional()
        {
            var bll = new BLL.SugerenciaPromocion();
            var s = bll.ObtenerPendientes().FirstOrDefault(x => x.TipoDescuentoSugerido == BE.TipoDescuento.PrecioPromocional && x.AplicaAPlan());
            if (s != null) return s;
            Sesion("gcomercial");
            int id = bll.RegistrarSugerencia("Capturas", BE.OrigenMetrica.Abandono, 2,
                "Retener a los clientes del plan Estándar con un precio promocional durante la temporada baja.",
                BE.TipoDescuento.PrecioPromocional, 120000m, 20m);
            Sesion("admcomercial");
            Anotar("  sugerencia de ejemplo con precio promocional: #" + id);
            return bll.ObtenerPorId(id);
        }

        private static void EscribirEnDialogo(string tipo, string texto)
        {
            var t = new System.Windows.Forms.Timer { Interval = 700 };
            t.Tick += (s, e) =>
            {
                var d = Application.OpenForms.Cast<Form>().LastOrDefault(x => x.Visible && x.GetType().Name == tipo);
                if (d == null) return;
                t.Stop(); t.Dispose();
                var caja = Todos(d).OfType<TextBox>().FirstOrDefault(x => x.Visible && !x.ReadOnly);
                if (caja != null) { caja.Text = texto; caja.SelectionStart = texto.Length; }
            };
            t.Start();
        }

        private static void EventosDeEjemplo()
        {
            var r = new BLL.Backup().HacerBackupAutomatico(BLL.OrigenBackup.Login);
            Anotar("  backup de ejemplo: " + r.Estado);
            try { new BLL.Usuario().Login("Capturas", "auditor", "clave-incorrecta"); } catch (BE.LoginException) { }
            Seguridad.ContadorSesion.GetInstance().Resetear();
            Sesion("admin");
        }

        private static void BackupDeEjemplo()
        {
            if (BLL.Backup.ObtenerBackups().Count > 0) return;
            var r = new BLL.Backup().HacerBackupAutomatico(BLL.OrigenBackup.Login);
            Anotar("  backup de ejemplo: " + r.Estado + " " + (r.Ruta ?? r.Motivo));
        }

        private static int IdUsuario(string username) => new DAL.Usuario().ObtenerPorUsername(username).Id;

        private static object Modo(string valor) => Enum.Parse(Tipo("ModoCambioClave"), valor);

        private static Captura C(string nombre, string usuario, Func<Form> crear, params Action<Form>[] pasos) =>
            new Captura { Nombre = nombre, Usuario = usuario, Crear = crear, Pasos = pasos };

        private static IEnumerable<Captura> Catalogo()
        {
            yield return C("GUI — CU01-VEN Armar Pedido y Enviar a Control de Stock", "vendedor", F("NuevoPedidoForm"),
                f => Escribir("txtIdentificacion", Dni("PedidoFeliz"))(f), Clic("btnBuscar"), Clic("btnSiguiente"), FilaIndice(0, "dgvPrendas"));
            yield return C("GUI — CU02-VEN Consultar Catálogo", "vendedor", F("Prendas"), FilaIndice(0));
            yield return C("GUI — CU03-VEN Consultar Situación del Cliente", "vendedor", F("NuevoPedidoForm"),
                f => Escribir("txtIdentificacion", Dni("SuscripcionVencida"))(f), Clic("btnBuscar"));
            yield return C("GUI — CU04-DEP Controlar Stock del Pedido", "deposito", F("ControlStockForm"), FilaIndice(0, "dgvCola"));
            yield return C("GUI — CU05-VEN Comunicar Faltantes, Ajustar o Desistir", "vendedor", F("PedidosVenta"), Fila("ConFaltantes", "dgvPedidos"));
            yield return C("GUI — CU06-VEN Formalizar Pedido", "vendedor", F("PedidosVenta"), Fila("ListaParaFormalizar", "dgvPedidos"));
            yield return C("GUI — CU01-DEP Despachar Pedido", "logistico", F("PedidosRealizados"), Combo("Todos", "cmbFiltroEstado"), Fila("PedidoActivo", "dgvPedidos"));
            yield return C("GUI — CU02-DEP Registrar Entrega", "logistico", F("PedidosRealizados"), Combo("Todos", "cmbFiltroEstado"), Fila("PedidoDespachado", "dgvPedidos"));
            yield return C("GUI — CU03-DEP Registrar Devolución", "logistico", F("PedidosRealizados"), Combo("Todos", "cmbFiltroEstado"), Fila("DevolucionPendiente", "dgvPedidos"));
            yield return C("GUI — CU04-VEN Cancelar Pedido", "vendedor", F("PedidosVenta"), Fila("PrendasNoDisponibles", "dgvPedidos"));
            yield return C("GUI — CU08-VEN Reactivar Pedido Cancelado", "vendedor", F("PedidosVenta"), Fila("Cancelad", "dgvPedidos"));
            yield return C("GUI — CU01-VTA Gestionar Suscripción", "vendedor", F("NuevaContratacionForm"),
                f => Escribir("txtIdentificacion", Dni("SinPlan"))(f), Clic("btnBuscar"), FilaIndice(1, "dgvPlanes"));
            yield return C("GUI — CU02-VTA Asentar Desistimiento", "vendedor", F("NuevaContratacionForm"),
                f => Escribir("txtIdentificacion", Dni("SinPlan"))(f), Clic("btnBuscar"), FilaIndice(0, "dgvPlanes"));
            yield return C("GUI — CU01-CAJ Gestionar Cobro", "caja", F("ContratacionesPendientesForm"), Fila("PagoPendiente", "dgvContrataciones"), Combo("Efectivo", "cmbMedioPago"));
            yield return C("GUI — CU02-CAJ Emitir Comprobante", "caja", F("ContratacionesPendientesForm"), Combo("Resueltas", "cmbVista"), FilaIndice(0, "dgvContrataciones"));
            yield return C("GUI — CU03-CAJ Registrar Intento y Cancelar Contratación", "caja", F("ContratacionesPendientesForm"), Fila("TercerIntentoFallido", "dgvContrataciones"));
            yield return C("GUI — CU04-CAJ Financiar en Cuotas", "caja", F("ContratacionesPendientesForm"), Fila("PagoPendiente", "dgvContrataciones"),
                Combo("Crédito", "cmbMedioPago"), ComboUltimo("cmbCuotas"));
            yield return new Captura
            {
                Nombre = "GUI — CU05-CAJ Anular Contratación", Usuario = "caja", Crear = F("ContratacionesPendientesForm"),
                Pasos = new[] { FilaIndice(1, "dgvContrataciones") },
                AbreDialogo = f => { EscribirEnDialogo("InputDialog", "El cliente pidió cancelar antes de pagar: no se cobra."); Clic("btnAnular")(f); }
            };
            yield return C("GUI — CU03-VTA Pausar Suscripción", "vendedor", F("RenovacionSuscripcionForm"), Combo("PorVencer"), Opcion("Pausar"));
            yield return C("GUI — CU04-VTA Reanudar Suscripción", "vendedor", F("RenovacionSuscripcionForm"), Combo("SuscripcionPausada"));
            yield return C("GUI — CU05-VTA Dar de Baja Suscripción", "vendedor", F("RenovacionSuscripcionForm"), Combo("PorVencer"), Opcion("baja"));
            yield return C("GUI — CU06-VTA Renovar o Cambiar de Plan sin Cobro", "vendedor", F("RenovacionSuscripcionForm"), Combo("PorVencer"), Opcion("Cambiar"));
            yield return C("GUI — CU06-CAJ Cobrar Renovación", "caja", F("CobroSuscripcionForm"), Combo("SuscripcionVencida"), Opcion("Cobrado"));
            yield return C("GUI — CU07-CAJ Registrar Pago Fallido de Renovación", "caja", F("CobroSuscripcionForm"), Combo("EnGracia"), Opcion("fallido"));
            yield return C("GUI — CU01-GER Sugerir Promoción", "gcomercial", F("SugerirPromocionForm"));
            yield return C("GUI — CU02-GER Consultar Reportes de Decisión", "gcomercial",
                () => (Form)Activator.CreateInstance(Tipo("ReporteNegocioForm"), BLL.MenuVisibilidad.ReporteDelItem("analisisAbandonoToolStripMenuItem").Value), Clic("Generar"));
            yield return new Captura { Nombre = "GUI — CU03-GER Analizar Métricas", Usuario = "gcomercial", Crear = F("SugerirPromocionForm"), AbreDialogo = Clic("btnAnalizar") };
            yield return C("GUI — CU01-ADM Gestionar Promociones", "admcomercial", F("PromocionesAdministracionForm"), FilaIndice(0, "dgvPromociones"));
            yield return C("GUI — CU01-ADM Gestionar Promociones (alta con precio promocional)", "admcomercial",
                () => F("AltaPromocionForm", SugerenciaPrecioPromocional(), null)());
            yield return C("GUI — CU01-CONT Analizar Promoción", "contable", F("PromocionesContabilidadForm"), FilaIndice(0, "dgvPromociones"));
            yield return C("GUI — CU07-VEN Solicitar Baja de Promoción", "vendedor", F("PromocionesVigentesForm"), FilaIndice(0, "dgvPromociones"));
            yield return C("GUI — CU02-ADM Atender Solicitud de Baja", "admcomercial", F("PromocionesAdministracionForm"), FilaIndice(0, "dgvSolicitudes"));
            yield return C("GUI — CU03-ADM Descartar Sugerencia", "admcomercial", F("PromocionesAdministracionForm"), FilaIndice(0, "dgvSugerencias"));
            yield return C("GUI — CU04-ADM Dar de Baja Promoción", "admcomercial", F("PromocionesAdministracionForm"), Fila("Vigente", "dgvPromociones"));
            yield return C("GUI — CU04-GER Analizar el Desempeño Comercial", "gcomercial", F("CentroDecisionesForm"), Clic("btnAnalizar"), Pestana("1. Analizar"));
            yield return C("GUI — CU05-GER Decidir sobre una Recomendación Comercial", "gcomercial", F("CentroDecisionesForm"), Clic("btnAnalizar"), Pestana("2. Recomendaciones"), FilaIndice(0, "dgvRecomendaciones"));
            yield return C("GUI — CU06-GER Consultar el Historial de Decisiones", "gcomercial", F("CentroDecisionesForm"), Clic("btnAnalizar"), Pestana("3. Historial"), FilaIndice(0));
            yield return C("GUI — CU07-GER Simular una Promoción", "gcomercial", F("CentroDecisionesForm"), Clic("btnAnalizar"), Pestana("2. Recomendaciones"),
                Fila("Bajas altas", "dgvRecomendaciones"), FilaIndice(0, "dgvOpciones"), Clic("btnSimularOpcion"), Pestana("4. Simulador"));
            yield return C("GUI — CU08-GER Medir el Resultado de las Promociones", "gcomercial", F("CentroDecisionesForm"), Clic("btnAnalizar"), Pestana("5. Medir"), Clic("btnMedir"));
            yield return C("GUI — CU09-GER Gestionar las Metas Comerciales", "gcomercial", F("CentroDecisionesForm"), Clic("btnAnalizar"), Pestana("Metas"));
            yield return new Captura
            {
                Nombre = "GUI — CU10-GER Configurar los Parámetros del Análisis", Usuario = "gcomercial", Crear = F("CentroDecisionesForm"),
                AbreDialogo = Clic("btnUmbrales")
            };
            yield return C("GUI — CU05-DEP Inspeccionar Devolución", "deposito", F("InspeccionDevolucionForm"), FilaIndice(0, "dgvPrendas"));
            yield return C("GUI — CU06-DEP Reportar Prenda Perdida", "logistico", F("PedidosRealizados"), Combo("Todos", "cmbFiltroEstado"), Fila("CompraTacita", "dgvPedidos"));
            yield return new Captura { Nombre = "T01.2 Solución abierta en Visual Studio", Manual = "la saca Valentina a mano (Visual Studio)." };
            yield return new Captura
            {
                Nombre = "T01.6 Menú principal (rol Administrador)", Usuario = "admin", Crear = F("Menu"),
                Antes = EventosDeEjemplo,
                Pasos = new Action<Form>[] { f => Esperar(4000) }
            };
            yield return C("GUI — CU01-SIS Login", null, F("Login"), f => Escribir("txtUsuario", "vendedor")(f));
            yield return new Captura
            {
                Nombre = "GUI — CU02-SIS Logout", Usuario = "vendedor", Crear = F("Menu"),
                AbreDialogo = Menu("cerrarSesionToolStripMenuItem")
            };
            yield return C("GUI — CU12-SIS Crear usuario", "admin", F("Usuarios"), Pestana("Datos administrativos"));
            yield return C("GUI — CU13-SIS Modificar usuario", "admin", F("Usuarios"), Pestana("Datos administrativos"), Fila("vendedor"));
            yield return new Captura
            {
                Nombre = "GUI — CU13-SIS Modificar usuario (confirmación del rol)", Usuario = "admin", Crear = F("Usuarios"),
                Pasos = new[] { Pestana("Datos administrativos"), Fila("vendedor"), OtroItem("cmbRol") },
                AbreDialogo = Clic("btnGuardar")
            };
            yield return C("GUI — CU14-SIS Dar de baja usuario", "admin", F("Usuarios"), Pestana("Cuentas"), Fila("auditor"));
            yield return C("GUI — CU15-SIS Consultar usuarios", "admin", F("Usuarios"), Pestana("Cuentas"));
            yield return new Captura
            {
                Nombre = "GUI — CU16-SIS Desbloquear usuario", Usuario = "admin", Crear = F("Usuarios"),
                Antes = () => BloquearPorIntentos("ginventario"),
                Pasos = new[] { Pestana("Cuentas"), Fila("ginventario"), VerificarHabilitado("Desbloquear") }
            };
            yield return C("GUI — CU17-SIS Cambiar clave", "vendedor", () => (Form)Activator.CreateInstance(Tipo("CambioClaveObligatorioForm"), Modo("Obligatorio")));
            yield return C("GUI — CU17-SIS Cambiar clave (voluntario)", "vendedor", () => (Form)Activator.CreateInstance(Tipo("CambioClaveObligatorioForm"), Modo("Voluntario")));
            yield return C("GUI — CU03-SIS Crear perfil", "admin", F("GestorPermisos"), Pestana("Gestión"), Opcion("Crear"));
            yield return C("GUI — CU18-SIS Crear familia", "admin", F("GestorPermisos"), Pestana("Vista completa"), Clic("btnExpandir"));
            yield return C("GUI — CU04-SIS Gestión de múltiples idiomas", "admin", F("FormIdiomas"), FilaIndice(0, "dgvIdiomas"));
            yield return C("GUI — CU05-SIS Consulta de bitácora", "auditor", F("Bitacora", (object)null));
            yield return C("GUI — CU06-SIS Control de cambios de usuarios", "admin", () => F("VersionHistorialForm", IdUsuario("vendedor"))(), FilaIndice(0));
            yield return C("GUI — CU08-SIS Generar backup", "admin", F("BackupForm"));
            yield return new Captura
            {
                Nombre = "GUI — CU21-SIS Restaurar backup", Usuario = "admin", Crear = F("BackupForm"),
                Antes = BackupDeEjemplo,
                Pasos = new[] { PrimerItem("lstBackups"), VerificarHabilitado("Restaurar") }
            };
            yield return C("GUI — CU07-SIS Diagnóstico de integridad", "admin", F("DiagnosticoIntegridadForm"));
            yield return new Captura
            {
                Nombre = "GUI — CU09-SIS a CU11-SIS Historial de cambios y errores serializados", Usuario = "admin", Crear = F("ErroresXmlForm"),
                Antes = ErroresDeEjemplo,
                Pasos = new[] { FilaIndice(0, "dgvErrores") }
            };
            yield return C("GUI — CU19-SIS Exportar clientes a XML", "vendedor", F("Clientes"));
            yield return new Captura
            {
                Nombre = "GUI — CU20-SIS Control de cambios de prendas", Usuario = "deposito",
                Antes = () =>
                {
                    var bll = new BLL.Prenda();
                    _prendaCu20 = bll.ObtenerTodos().First(p => p.Estado == BE.EstadoPrenda.Disponible);
                    _prendaCu20.Color = _prendaCu20.Color == "Negro" ? "Gris" : "Negro";
                    bll.Modificar("Capturas", _prendaCu20);
                },
                Crear = () => F("PrendaControlCambiosForm", _prendaCu20)(),
                Pasos = new[] { FilaIndice(1) }
            };
        }
    }
}
