using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Servicios.Multiidioma;

namespace GUI
{
    public partial class Clientes : FormBase, IIdiomaObserver
    {
        protected override Label MensajeLabel => lblMensaje;

        private readonly BLL.Interfaces.IClienteService clienteBLL = new BLL.Cliente();

        private List<BE.Cliente> _clientes = new List<BE.Cliente>();

        private Idioma _idioma = GestorIdioma.IdiomaActual;

        public Clientes()
        {
            InitializeComponent();
            Estilos.EstiloFormulario.Grilla(dgvClientes);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Traducir(GestorIdioma.IdiomaActual);
        }

        public void UpdateLanguage(Idioma idioma)
        {
            Traducir(idioma);
            if (_clientes.Count > 0 || dgvClientes.Rows.Count > 0)
                AplicarFiltro();
        }

        private void Traducir(Idioma idioma)
        {
            _idioma = idioma;
            var t = Traductor.ObtenerTraducciones(idioma);
            if (this.Tag != null && t.ContainsKey(this.Tag.ToString()))
                this.Text = t[this.Tag.ToString()].Texto;
            Aplicar(lblFiltro,  t);
            Aplicar(btnNuevo,   t);
            Aplicar(btnEditar,  t);
            Aplicar(btnBaja,    t);
            Aplicar(btnExportar, t);
            TraducirHeadersGrilla();
        }

        private void TraducirHeadersGrilla()
        {
            var t = Traductor.ObtenerTraducciones(_idioma);
            void RH(string col, string clave, string fallback)
            {
                if (dgvClientes.Columns.Contains(col) && t.ContainsKey(clave))
                    dgvClientes.Columns[col].HeaderText = t[clave].Texto;
                else if (dgvClientes.Columns.Contains(col))
                    dgvClientes.Columns[col].HeaderText = fallback;
            }
            RH("Nombre",     "col.cli.nombre",     "Nombre");
            RH("Apellido",   "col.cli.apellido",   "Apellido");
            RH("DNI",        "col.cli.dni",        "DNI");
            RH("Email",      "col.cli.email",      "Email");
            RH("Plan",       "col.cli.plan",       "Plan");
            RH("Prendas",    "col.cli.prendas",    "Uso / Plan");
            RH("MetodoPago", "col.cli.metodopago", "Método de Pago");
            RH("Alta",        "col.cli.alta",        "Alta");
            RH("Vencimiento", "col.cli.vencimiento", "Vencimiento");
        }

        private static void Aplicar(Control c, IDictionary<string, Traduccion> t)
        {
            if (c?.Tag != null && t.ContainsKey(c.Tag.ToString()))
                c.Text = t[c.Tag.ToString()].Texto;
        }

        private void Clientes_Load(object sender, EventArgs e)
        {
            CargarClientes();
        }

        private void TxtFiltro_TextChanged(object sender, EventArgs e)
        {
            AplicarFiltro();
        }

        private void BtnRefrescar_Click(object sender, EventArgs e)
        {
            CargarClientes();
        }

        private void DgvClientes_SelectionChanged(object sender, EventArgs e)
        {
            bool hay = dgvClientes.SelectedRows.Count > 0;
            btnEditar.Enabled = hay;
            btnBaja.Enabled   = hay;
        }

        private void DgvClientes_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            BtnEditar_Click(sender, e);
        }

        private void CargarClientes()
        {
            try
            {
                _clientes = clienteBLL.ObtenerTodos();
                AplicarFiltro();

                var t = Traductor.ObtenerTraducciones(_idioma);
                string fmt = t.ContainsKey("msg.cli.cargados")
                    ? t["msg.cli.cargados"].Texto
                    : "{0} cliente(s) registrado(s).";
                MostrarOk(string.Format(fmt, _clientes.Count));
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private void AplicarFiltro()
        {
            var lista = clienteBLL.Filtrar(_clientes, txtFiltro.Text);

            var t = Traductor.ObtenerTraducciones(_idioma);
            string sinPlan = t.ContainsKey("lbl.sinplan") ? t["lbl.sinplan"].Texto : "Sin plan";

            string sinVenc = t.ContainsKey("msg.cli.sinvenc") ? t["msg.cli.sinvenc"].Texto : "-";
            string vencido = t.ContainsKey("msg.cli.vencido") ? t["msg.cli.vencido"].Texto : "Vencido";

            string proxVencer = t.ContainsKey("msg.cli.proxvencer") ? t["msg.cli.proxvencer"].Texto : "Vence pronto";

            var tabla = new DataTable();
            tabla.Columns.Add("ID",          typeof(int));
            tabla.Columns.Add("Nombre",      typeof(string));
            tabla.Columns.Add("Apellido",    typeof(string));
            tabla.Columns.Add("DNI",         typeof(string));
            tabla.Columns.Add("Email",       typeof(string));
            tabla.Columns.Add("Plan",        typeof(string));
            tabla.Columns.Add("Prendas",     typeof(string));
            tabla.Columns.Add("MetodoPago",  typeof(string));
            tabla.Columns.Add("Alta",        typeof(string));
            tabla.Columns.Add("Vencimiento", typeof(string));
            tabla.Columns.Add("_Vencido",    typeof(bool));
            tabla.Columns.Add("_ProxVencer", typeof(bool));

            foreach (var c in lista)
            {
                var estadoVenc   = c.ObtenerEstadoVencimiento();
                bool expirado    = estadoVenc == BE.EstadoVencimiento.Vencida;
                bool proxAVencer = estadoVenc == BE.EstadoVencimiento.ProximaAVencer;

                string vencStr = c.FechaVencimiento.HasValue
                    ? (expirado
                        ? $"{c.FechaVencimiento.Value:d} ({vencido})"
                        : proxAVencer
                            ? $"{c.FechaVencimiento.Value:d} ({proxVencer})"
                            : c.FechaVencimiento.Value.ToString("d"))
                    : sinVenc;

                string capacidad = c.TieneLimiteDePrendas
                    ? $"{c.StockUtilizado} / {c.LimitePrendas}"
                    : c.StockUtilizado.ToString();

                tabla.Rows.Add(
                    c.IdCliente,
                    c.Nombre,
                    c.Apellido,
                    c.DNI,
                    MostrarEmail(c.Email),
                    c.NombrePlan ?? sinPlan,
                    capacidad,
                    c.MetodoPago != null ? Tr(c.ClaveTraduccionMedioPago, c.MetodoPago) : "-",
                    c.FechaAlta.ToString("d"),
                    vencStr,
                    expirado,
                    proxAVencer);
            }

            dgvClientes.DataSource = tabla;

            if (dgvClientes.Columns.Contains("_Vencido"))
                dgvClientes.Columns["_Vencido"].Visible = false;
            if (dgvClientes.Columns.Contains("_ProxVencer"))
                dgvClientes.Columns["_ProxVencer"].Visible = false;

            foreach (DataGridViewRow row in dgvClientes.Rows)
            {
                if (row.Cells["_Vencido"].Value is bool exp && exp)
                    row.DefaultCellStyle.ForeColor = Color.DarkRed;
                else if (row.Cells["_ProxVencer"].Value is bool prox && prox)
                    row.DefaultCellStyle.ForeColor = Tema.Alerta;
            }

            if (dgvClientes.Columns.Contains("ID"))
                dgvClientes.Columns["ID"].Width = 40;

            TraducirHeadersGrilla();

            string fmtConteo = t.ContainsKey("msg.cli.conteo")
                ? t["msg.cli.conteo"].Texto
                : "Mostrando {0} de {1}";
            lblConteo.Text = string.Format(fmtConteo, lista.Count, _clientes.Count);
        }

        private void BtnNuevo_Click(object sender, EventArgs e)
        {
            using (var form = new ClienteForm())
            {
                form.Guardar = c => clienteBLL.Alta(this.Text, c);
                if (form.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var t = Traductor.ObtenerTraducciones(_idioma);
                    string fmt = t.ContainsKey("msg.cli.registrado") ? t["msg.cli.registrado"].Texto : "Cliente '{0}' registrado correctamente.";
                    MostrarOk(string.Format(fmt, form.ClienteEditado.NombreCompleto));
                    CargarClientes();

                    if (ConfirmarSiNo(Tr("conf.cli.contratar", "¿Continuar con la contratación de un plan para este cliente?"), this.Text))
                        using (var contratacion = new NuevaContratacionForm(form.ClienteEditado.DNI))
                            if (contratacion.ShowDialog(this) == DialogResult.OK)
                                contratacion.MostrarResultado(this);
                }
                catch (Exception ex)
                {
                    MostrarError(ex);
                }
            }
        }

        private void BtnEditar_Click(object sender, EventArgs e)
        {
            var cliente = ObtenerClienteSeleccionado();
            if (cliente == null) return;

            using (var form = new ClienteForm(cliente))
            {
                form.Guardar = c =>
                {
                    c.StockUtilizado = cliente.StockUtilizado;
                    clienteBLL.Modificar(this.Text, c);
                };
                if (form.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var t = Traductor.ObtenerTraducciones(_idioma);
                    string fmt = t.ContainsKey("msg.cli.actualizado") ? t["msg.cli.actualizado"].Texto : "Cliente '{0}' actualizado.";
                    MostrarOk(string.Format(fmt, form.ClienteEditado.NombreCompleto));
                    CargarClientes();
                }
                catch (Exception ex)
                {
                    MostrarError(ex);
                }
            }
        }

        private void BtnBaja_Click(object sender, EventArgs e)
        {
            var cliente = ObtenerClienteSeleccionado();
            if (cliente == null) return;

            var confirmacion = (FormBase.MostrarConfirmacionSiNo(this,
                Tr("conf.baja.cli.msg", "¿Dar de baja a {0} (DNI {1})?\n\nEsta acción no se puede deshacer.",
                    new object[] { cliente.NombreCompleto, cliente.DNI }),
                Tr("conf.baja.cli.titulo", "Confirmar Baja"), porDefectoNo: true) ? DialogResult.Yes : DialogResult.No);

            if (confirmacion != DialogResult.Yes) return;

            try
            {
                clienteBLL.Baja(this.Text, cliente);
                MostrarOk(Tr("msg.cli.eliminado", "Cliente '{0}' dado de baja.", new object[] { cliente.NombreCompleto }));
                CargarClientes();
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private void BtnExportar_Click(object sender, EventArgs e)
        {
            var visibles = clienteBLL.Filtrar(_clientes, txtFiltro.Text);
            if (visibles.Count == 0)
            {
                MostrarError(Tr("err.bll.cliente.exportar.sin_datos", "No hay clientes para exportar."));
                return;
            }
            string carpeta = null;
            try { carpeta = BLL.Cliente.PrepararCarpetaClientes(); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceError($"[Clientes.Exportar] carpeta: {ex.Message}"); }

            using (var dlg = new SaveFileDialog
            {
                Filter = Tr("dlg.filtro.serial.guardar", "Archivos XML (*.xml)|*.xml|Archivos JSON (*.json)|*.json"),
                DefaultExt = "xml",
                AddExtension = true,
                InitialDirectory = carpeta,
                FileName = $"clientes_{DateTime.Now:yyyyMMdd}.xml"
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string formato = clienteBLL.Exportar(this.Text, visibles, dlg.FileName);
                    MostrarOk(Tr("msg.cli.exportado", "Se exportaron {0} cliente(s) a {1}: {2}",
                        new object[] { visibles.Count, formato, System.IO.Path.GetFileName(dlg.FileName) }));
                }
                catch (Exception ex) { MostrarError(ex); }
            }
        }

        private BE.Cliente ObtenerClienteSeleccionado()
        {
            if (dgvClientes.SelectedRows.Count == 0) return null;
            int id = Convert.ToInt32(dgvClientes.SelectedRows[0].Cells["ID"].Value);
            return _clientes.Find(c => c.IdCliente == id);
        }
    }
}
