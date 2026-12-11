using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Servicios.Multiidioma;

namespace GUI
{
    public partial class PedidosRealizados : FormBase, IIdiomaObserver
    {
        protected override Label MensajeLabel => lblMensaje;

        private readonly BLL.Interfaces.IPedidoService pedidoBLL = new BLL.Pedido();
        private readonly BLL.Comandos.InvocadorPedido _invocador = new BLL.Comandos.InvocadorPedido();
        private readonly BLL.InspeccionDevolucion inspeccionBLL = new BLL.InspeccionDevolucion();

        private List<BE.Pedido> _pedidos = new List<BE.Pedido>();

        private List<BE.Prenda> _prendasDetalleActual = new List<BE.Prenda>();
        private BE.Pedido _pedidoDetalleActual;

        private Idioma _idioma = GestorIdioma.IdiomaActual;

        public PedidosRealizados()
        {
            InitializeComponent();
            Estilos.EstiloFormulario.Grilla(dgvPedidos);
            Estilos.EstiloFormulario.Grilla(dgvDetalle);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Traducir(GestorIdioma.IdiomaActual);
            AplicarFiltro();
        }

        public void UpdateLanguage(Idioma idioma)
        {
            Traducir(idioma);
            AplicarFiltro();
        }

        private void Traducir(Idioma idioma)
        {
            _idioma = idioma;
            var t = Traductor.ObtenerTraducciones(idioma);
            btnRefrescar.Text = Tr("tip.actualizar", "Actualizar");
            if (this.Tag != null && t.ContainsKey(this.Tag.ToString()))
                this.Text = t[this.Tag.ToString()].Texto;
            Aplicar(lblEstado,          t);
            Aplicar(lblUltimos,         t);
            Aplicar(lblDias,            t);
            Aplicar(btnDespachar,       t);
            Aplicar(btnEntregado,       t);
            Aplicar(btnVerNotificacion, t);
            Aplicar(btnDevolucion,      t);
            Aplicar(lblDetalleTitulo,   t);
            Aplicar(btnHistorial,       t);
            Aplicar(btnReportarPerdida, t);
            RellenarComboEstado();
        }

        private void RellenarComboEstado()
        {
            int idx = cmbFiltroEstado.SelectedIndex;
            cmbFiltroEstado.SelectedIndexChanged -= CmbFiltroEstado_SelectedIndexChanged;
            cmbFiltroEstado.Items.Clear();
            cmbFiltroEstado.Items.Add(Tr("combo.prenda.todos", "Todos"));
            cmbFiltroEstado.Items.Add(EstadosPedido.Etiqueta(BE.EstadoPedido.Pendiente));
            cmbFiltroEstado.Items.Add(EstadosPedido.Etiqueta(BE.EstadoPedido.Despachado));
            cmbFiltroEstado.Items.Add(EstadosPedido.Etiqueta(BE.EstadoPedido.Entregado));
            cmbFiltroEstado.Items.Add(EstadosPedido.Etiqueta(BE.EstadoPedido.Cancelado));
            cmbFiltroEstado.Items.Add(Tr("combo.ped.atrasados", "Atrasados (30+ días sin devolver)"));
            cmbFiltroEstado.SelectedIndex = idx >= 0 && idx < cmbFiltroEstado.Items.Count ? idx : 0;
            cmbFiltroEstado.SelectedIndexChanged += CmbFiltroEstado_SelectedIndexChanged;
        }

        private static void Aplicar(Control c, IDictionary<string, Traduccion> t)
        {
            if (c?.Tag != null && t.ContainsKey(c.Tag.ToString()))
                c.Text = t[c.Tag.ToString()].Texto;
        }

        private void PedidosRealizados_Load(object sender, EventArgs e)
        {
            btnReportarPerdida.Visible = BLL.PermisosAccion.Puede(BE.Patentes.StockEditar);
            CargarPedidos();
        }

        private void CmbFiltroEstado_SelectedIndexChanged(object sender, EventArgs e)
        {
            AplicarFiltro();
        }

        private void NudDiasFiltro_ValueChanged(object sender, EventArgs e)
        {
            AplicarFiltro();
        }

        private void BtnRefrescar_Click(object sender, EventArgs e)
        {
            CargarPedidos();
        }

        private void CargarPedidos()
        {
            try
            {
                _pedidos = pedidoBLL.ObtenerTodos().FindAll(p => p.EsDelCicloLogistico());
                AplicarFiltro();
                MostrarOk(Tr("msg.ped.ensistema", "{0} pedido(s) en el sistema.", new object[] { _pedidos.Count }));
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private void AplicarFiltro()
        {
            int estadoIdx = cmbFiltroEstado.SelectedIndex;
            int dias      = (int)nudDiasFiltro.Value;
            DateTime? corte = dias > 0 ? (DateTime?)DateTime.Now.AddDays(-dias) : null;

            var lista = _pedidos.FindAll(p =>
            {
                bool pasaEstado =
                    estadoIdx == 0 ||
                    (estadoIdx == 1 && p.Estado == BE.EstadoPedido.Pendiente)  ||
                    (estadoIdx == 2 && p.Estado == BE.EstadoPedido.Despachado) ||
                    (estadoIdx == 3 && p.Estado == BE.EstadoPedido.Entregado)  ||
                    (estadoIdx == 4 && p.Estado == BE.EstadoPedido.Cancelado)  ||
                    (estadoIdx == 5 && BLL.Politicas.PoliticaCompraTacita.EstaAtrasado(p, DateTime.Today));

                bool pasaDias = corte == null || p.FechaPedido >= corte;

                return pasaEstado && pasaDias;
            });

            var tabla = new DataTable();
            tabla.Columns.Add("ID",         typeof(int));
            tabla.Columns.Add("Urgencia",   typeof(string));
            tabla.Columns.Add("Fecha",      typeof(string));
            tabla.Columns.Add("Cliente",    typeof(string));
            tabla.Columns.Add("Vendedor",   typeof(string));
            tabla.Columns.Add("Prendas",    typeof(int));
            tabla.Columns.Add("Estado",     typeof(string));
            tabla.Columns.Add("Despacho",   typeof(string));
            tabla.Columns.Add("Entrega",    typeof(string));
            tabla.Columns.Add("_EstadoKey", typeof(int));
            tabla.Columns.Add("_UrgenciaKey", typeof(int));
            tabla.Columns.Add("_Atrasado",    typeof(bool));

            foreach (var p in lista)
            {
                tabla.Rows.Add(
                    p.IdPedido,
                    ComputarUrgencia(p),
                    p.FechaPedido.ToString("g"),
                    p.NombreCliente,
                    p.NombreEmpleado,
                    p.CantidadPrendas,
                    EstadoTexto(p),
                    p.FechaDespacho?.ToString("d") ?? "-",
                    p.FechaEntrega?.ToString("d")  ?? "-",
                    (int)p.Estado,
                    (int)pedidoBLL.CalcularNivelUrgencia(p),
                    BLL.Politicas.PoliticaCompraTacita.EstaAtrasado(p, DateTime.Today));
            }

            dgvPedidos.DataSource = tabla;
            ColorearFilas();

            if (dgvPedidos.Columns.Contains("ID"))
                dgvPedidos.Columns["ID"].Width = 44;
            if (dgvPedidos.Columns.Contains("Urgencia"))
                dgvPedidos.Columns["Urgencia"].Width = 90;

            var t = Traductor.ObtenerTraducciones(_idioma);
            TraducirHeadersGrilla(t);

            string urgLabel = t.ContainsKey("urg.urgente") ? t["urg.urgente"].Texto : "Urgentes";
            string norLabel = t.ContainsKey("urg.normal")  ? t["urg.normal"].Texto  : "Normales";
            string fmtMostr = t.ContainsKey("msg.ped.mostrando") ? t["msg.ped.mostrando"].Texto : "Mostrando {0} de {1}";
            int nUrgentes = lista.Count(p => pedidoBLL.CalcularNivelUrgencia(p) == BE.NivelUrgencia.Urgente);
            int nNormales = lista.Count(p => pedidoBLL.CalcularNivelUrgencia(p) == BE.NivelUrgencia.Normal);
            lblConteo.Text = string.Format(fmtMostr, lista.Count, _pedidos.Count) +
                             $"  |  {urgLabel}: {nUrgentes}  {norLabel}: {nNormales}";
            LimpiarDetalle();
        }

        private string ComputarUrgencia(BE.Pedido p)
        {
            var nivel = pedidoBLL.CalcularNivelUrgencia(p);
            if (nivel == BE.NivelUrgencia.NoAplica) return "-";

            var t      = Traductor.ObtenerTraducciones(_idioma);
            string urg = t.ContainsKey("urg.urgente")  ? t["urg.urgente"].Texto  : "Urgente";
            string nor = t.ContainsKey("urg.normal")   ? t["urg.normal"].Texto   : "Normal";
            string rec = t.ContainsKey("urg.reciente") ? t["urg.reciente"].Texto : "Reciente";

            switch (nivel)
            {
                case BE.NivelUrgencia.Urgente:  return urg;
                case BE.NivelUrgencia.Normal:   return nor;
                case BE.NivelUrgencia.Reciente: return rec;
                default:                        return "-";
            }
        }

        private void TraducirHeadersGrilla(IDictionary<string, Traduccion> t)
        {
            void RH(string col, string clave)
            {
                if (dgvPedidos.Columns.Contains(col) && t.ContainsKey(clave))
                    dgvPedidos.Columns[col].HeaderText = t[clave].Texto;
            }

            RH("Urgencia", "col.ped.urgencia");
            RH("Fecha",    "col.ped.fecha");
            RH("Cliente",  "col.ped.cliente");
            RH("Vendedor", "col.ped.vendedor");
            RH("Prendas",  "col.ped.prendas");
            RH("Estado",   "col.ped.estado");
            RH("Despacho", "col.ped.despacho");
            RH("Entrega",  "col.ped.entrega");

            if (dgvPedidos.Columns.Contains("_EstadoKey"))
                dgvPedidos.Columns["_EstadoKey"].Visible = false;
            if (dgvPedidos.Columns.Contains("_UrgenciaKey"))
                dgvPedidos.Columns["_UrgenciaKey"].Visible = false;
            if (dgvPedidos.Columns.Contains("_Atrasado"))
                dgvPedidos.Columns["_Atrasado"].Visible = false;
        }

        private void ColorearFilas()
        {
            foreach (DataGridViewRow row in dgvPedidos.Rows)
            {
                int.TryParse(row.Cells["_UrgenciaKey"].Value?.ToString(), out int urgenciaKey);
                if (urgenciaKey == (int)BE.NivelUrgencia.Urgente)
                    row.DefaultCellStyle.BackColor = Tema.FondoError;
                else if (urgenciaKey == (int)BE.NivelUrgencia.Normal)
                    row.DefaultCellStyle.BackColor = Tema.FondoAlerta;
                if (dgvPedidos.Columns.Contains("_Atrasado") && row.Cells["_Atrasado"].Value is bool atrasado && atrasado)
                    row.DefaultCellStyle.BackColor = Tema.FondoError;

                if (!dgvPedidos.Columns.Contains("_EstadoKey")) continue;
                if (!int.TryParse(row.Cells["_EstadoKey"].Value?.ToString(), out int estadoKey)) continue;
                row.DefaultCellStyle.ForeColor = EstadosPedido.Color((BE.EstadoPedido)estadoKey);
            }
        }

        private void DgvPedidos_SelectionChanged(object sender, EventArgs e)
        {
            LimpiarDetalle();
            if (dgvPedidos.SelectedRows.Count == 0)
            {
                DeshabilitarBotones();
                return;
            }

            var pedido = ObtenerPedidoSeleccionado();
            if (pedido == null) { DeshabilitarBotones(); return; }

            btnDespachar.Enabled        = pedido.PuedeDespachar();
            btnEntregado.Enabled        = pedido.PuedeEntregarse();
            btnDevolucion.Enabled       = pedido.PuedeDevolverse();
            btnVerNotificacion.Enabled  = pedido.TieneNotificacionEnvio();
            btnHistorial.Enabled       = true;

            CargarDetallePrendas(pedido);
        }

        private void CargarDetallePrendas(BE.Pedido pedidoResumen)
        {
            try
            {
                var pedido = pedidoBLL.ObtenerPorId(pedidoResumen.IdPedido);
                if (pedido == null) return;

                _prendasDetalleActual = pedido.Prendas;
                _pedidoDetalleActual  = pedido;

                string prendasLbl = Tr("col.ped.prendas", "prenda(s)");
                lblDetalleTitulo.Text = Tr("lbl.ped.detalletitulo", "Pedido #{0}  ·  {1}  ·  {2}  ·  {3} {4}",
                    new object[] { pedido.IdPedido, pedido.NombreCliente,
                                    EstadoTexto(pedido), pedido.CantidadPrendas, prendasLbl });

                var tabla = new DataTable();
                tabla.Columns.Add("IdPrenda",  typeof(int));
                tabla.Columns.Add("Prenda",    typeof(string));
                tabla.Columns.Add("Categoría", typeof(string));
                tabla.Columns.Add("Talle",     typeof(string));
                tabla.Columns.Add("Color",     typeof(string));
                tabla.Columns.Add("Estado",    typeof(string));

                foreach (var p in pedido.Prendas)
                    tabla.Rows.Add(
                        p.IdPrenda,
                        p.Nombre,
                        p.Categoria ?? "-",
                        p.Talle     ?? "-",
                        p.Color     ?? "-",
                        EstadoPrendaLabel(p.Estado));

                dgvDetalle.DataSource = tabla;
                if (dgvDetalle.Columns.Contains("IdPrenda"))
                    dgvDetalle.Columns["IdPrenda"].Visible = false;
                TraducirHeadersDetalle();
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private void TraducirHeadersDetalle()
        {
            var t = Traductor.ObtenerTraducciones(_idioma);
            void RH(string col, string clave, string fallback)
            {
                if (dgvDetalle.Columns.Contains(col) && t.ContainsKey(clave))
                    dgvDetalle.Columns[col].HeaderText = t[clave].Texto;
                else if (dgvDetalle.Columns.Contains(col))
                    dgvDetalle.Columns[col].HeaderText = fallback;
            }
            RH("Prenda",    "col.det.prenda",      "Prenda");
            RH("Categoría", "col.prenda.categoria", "Categoría");
            RH("Talle",     "col.prenda.talle",     "Talle");
            RH("Color",     "col.prenda.color",     "Color");
            RH("Estado",    "col.prenda.estado",    "Estado");
        }

        private void DgvDetalle_SelectionChanged(object sender, EventArgs e)
        {
            var prenda = ObtenerPrendaDetalleSeleccionada();
            btnReportarPerdida.Enabled = inspeccionBLL.PuedeReportarPerdida(prenda, _pedidoDetalleActual);
        }

        private BE.Prenda ObtenerPrendaDetalleSeleccionada()
        {
            if (dgvDetalle.SelectedRows.Count == 0) return null;
            int id = Convert.ToInt32(dgvDetalle.SelectedRows[0].Cells["IdPrenda"].Value);
            return _prendasDetalleActual.Find(p => p.IdPrenda == id);
        }

        private void BtnDespachar_Click(object sender, EventArgs e)
        {
            var seleccionado = ObtenerPedidoSeleccionado();
            if (seleccionado == null) return;

            BE.Pedido pedido;
            try { pedido = pedidoBLL.ObtenerPorId(seleccionado.IdPedido); }
            catch (Exception ex) { MostrarError(ex); return; }
            if (pedido == null)
            {
                MostrarError(Tr("msg.ped.yanoexiste", "Este pedido ya no existe. Actualice la grilla."));
                CargarPedidos();
                return;
            }

            string bodyDesp = string.Format(
                Tr("conf.despachar.body", "¿Despachar el Pedido #{0}?\n\nCliente: {1}\nPrendas: {2}\n\nEl pedido pasará a estado Despachado."),
                pedido.IdPedido, pedido.NombreCliente, pedido.CantidadPrendas);

            var confirmar = (FormBase.MostrarConfirmacionSiNo(this,
                bodyDesp,
                Tr("conf.despachar.titulo", "Confirmar Despacho"), porDefectoNo: false) ? DialogResult.Yes : DialogResult.No);

            if (confirmar != DialogResult.Yes) return;

            try
            {
                _invocador.TomarOrden(new BLL.Comandos.DespachoCommand(pedidoBLL, pedido, this.Text));
                _invocador.ProcesarOrdenes();
                MostrarOk(string.Format(Tr("msg.ped.despachado", "Pedido #{0} despachado correctamente."), pedido.IdPedido));
                CargarPedidos();
            }
            catch (Exception ex) { MostrarError(ex); }
        }

        private void BtnEntregado_Click(object sender, EventArgs e)
        {
            var seleccionado = ObtenerPedidoSeleccionado();
            if (seleccionado == null) return;

            BE.Pedido pedido;
            try { pedido = pedidoBLL.ObtenerPorId(seleccionado.IdPedido); }
            catch (Exception ex) { MostrarError(ex); return; }
            if (pedido == null)
            {
                MostrarError(Tr("msg.ped.yanoexiste", "Este pedido ya no existe. Actualice la grilla."));
                CargarPedidos();
                return;
            }

            string bodyEntr = string.Format(
                Tr("conf.entrega.body", "¿Confirmar entrega del Pedido #{0} a {1}?"),
                pedido.IdPedido, pedido.NombreCliente);

            var confirmar = (FormBase.MostrarConfirmacionSiNo(this,
                bodyEntr,
                Tr("conf.entrega.titulo", "Confirmar Entrega"), porDefectoNo: false) ? DialogResult.Yes : DialogResult.No);

            if (confirmar != DialogResult.Yes) return;

            try
            {
                _invocador.TomarOrden(new BLL.Comandos.EntregaCommand(pedidoBLL, pedido, this.Text));
                _invocador.ProcesarOrdenes();
                MostrarOk(string.Format(Tr("msg.ped.entregado", "Pedido #{0} marcado como Entregado."), pedido.IdPedido));
                CargarPedidos();
            }
            catch (Exception ex) { MostrarError(ex); }
        }

        private void BtnDevolucion_Click(object sender, EventArgs e)
        {
            var pedido = ObtenerPedidoSeleccionado();
            if (pedido == null) return;

            BE.Pedido pedidoCompleto;
            try { pedidoCompleto = pedidoBLL.ObtenerPorId(pedido.IdPedido); }
            catch (Exception ex) { MostrarError(ex); return; }
            if (pedidoCompleto == null) return;

            string bodyDev = string.Format(
                Tr("conf.devolucion.body", "¿Registrar devolución del Pedido #{0}?\n\nCliente: {1}\nPrendas: {2}\n\nLas prendas pasarán a estado En limpieza."),
                pedidoCompleto.IdPedido, pedidoCompleto.NombreCliente, pedidoCompleto.CantidadPrendas);

            var confirmar = (FormBase.MostrarConfirmacionSiNo(this,
                bodyDev,
                Tr("conf.devolucion.titulo", "Confirmar Devolución"), porDefectoNo: false) ? DialogResult.Yes : DialogResult.No);

            if (confirmar != DialogResult.Yes) return;

            try
            {
                var devolucion = new BLL.Comandos.DevolucionCommand(pedidoBLL, pedidoCompleto, this.Text);
                _invocador.TomarOrden(devolucion);
                _invocador.ProcesarOrdenes();

                MostrarOk(string.Format(Tr("msg.ped.devolucion", "Devolución registrada: {0} prenda(s) pasan a En limpieza."), devolucion.PrendasDevueltas));
                CargarPedidos();
            }
            catch (Exception ex) { MostrarError(ex); }
        }

        private void BtnReportarPerdida_Click(object sender, EventArgs e)
        {
            var prenda = ObtenerPrendaDetalleSeleccionada();
            if (!inspeccionBLL.PuedeReportarPerdida(prenda, _pedidoDetalleActual)) return;

            using (var dlg = new CargoPrendaDialog(prenda, prenda.PrecioReposicion))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    inspeccionBLL.ReportarPerdida(this.Text, prenda, dlg.Motivo, dlg.Monto);
                    var tPerd = Traductor.ObtenerTraducciones(_idioma);
                    MostrarOk(string.Format(
                        tPerd.ContainsKey("msg.ped.perdida_ok") ? tPerd["msg.ped.perdida_ok"].Texto : "'{0}' reportada como perdida. Se registró un cargo de {1:C2}.",
                        prenda.Nombre, dlg.Monto));
                    var pedidoSel = ObtenerPedidoSeleccionado();
                    if (pedidoSel != null) CargarDetallePrendas(pedidoSel);
                }
                catch (Exception ex) { MostrarError(ex); }
            }
        }

        private void BtnVerNotificacion_Click(object sender, EventArgs e)
        {
            var pedido = ObtenerPedidoSeleccionado();
            if (pedido == null) return;

            BE.Pedido completo;
            try { completo = pedidoBLL.ObtenerPorId(pedido.IdPedido); }
            catch (Exception ex) { MostrarError(ex); return; }
            if (completo == null) return;

            string notifTitulo   = Tr("notif.titulo",   "NOTIFICACIÓN DE PEDIDO");
            string notifNumero   = Tr("notif.numero",   "Pedido #:");
            string notifCliente  = Tr("col.ped.cliente","Cliente")  + ":";
            string notifEstado   = Tr("col.ped.estado", "Estado")   + ":";
            string notifFecha    = Tr("col.ped.fecha",  "Fecha")    + ":";
            string notifDespacho = Tr("col.ped.despacho","Despacho")+ ":";
            string notifEntrega  = Tr("col.ped.entrega","Entrega")  + ":";
            string notifPrendas  = Tr("col.ped.prendas","Prendas")  + ":";

            string texto =
                $"=== {notifTitulo} ===\n\n" +
                $"{notifNumero,-12}{completo.IdPedido}\n" +
                $"{notifCliente,-12}{completo.NombreCliente}\n" +
                $"{notifEstado,-12}{EstadoLabel(completo.Estado)}\n" +
                $"{notifFecha,-12}{completo.FechaPedido:g}\n" +
                $"{notifDespacho,-12}{(completo.FechaDespacho.HasValue ? completo.FechaDespacho.Value.ToString("d") : "-")}\n" +
                $"{notifEntrega,-12}{(completo.FechaEntrega.HasValue  ? completo.FechaEntrega.Value.ToString("d")  : "-")}\n" +
                $"{notifPrendas,-12}{completo.CantidadPrendas}\n";

            string tituloMsgBox = string.Format(Tr("notif.msgbox.titulo", "Notificación: Pedido #{0}"), completo.IdPedido);
            MessageBox.Show(texto, tituloMsgBox,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void DeshabilitarBotones()
        {
            btnDespachar.Enabled       = false;
            btnEntregado.Enabled       = false;
            btnDevolucion.Enabled      = false;
            btnVerNotificacion.Enabled = false;
            btnHistorial.Enabled      = false;
            btnReportarPerdida.Enabled = false;
        }

        private void LimpiarDetalle()
        {
            dgvDetalle.DataSource = null;
            lblDetalleTitulo.Text = "";
        }

        private BE.Pedido ObtenerPedidoSeleccionado()
        {
            if (dgvPedidos.SelectedRows.Count == 0) return null;
            int id = Convert.ToInt32(dgvPedidos.SelectedRows[0].Cells["ID"].Value);
            return _pedidos.Find(p => p.IdPedido == id);
        }

        private string EstadoLabel(BE.EstadoPedido estado) => EstadosPedido.Etiqueta(estado);

        private string EstadoTexto(BE.Pedido p)
        {
            if (p.Estado == BE.EstadoPedido.Entregado)
            {
                if (p.FechaDevolucion.HasValue && p.CerradoPorPerdida)
                    return Tr("est.entregado.cerrado", "Entregado (cerrado por pérdida el {0:dd/MM})",
                              new object[] { p.FechaDevolucion.Value });
                if (p.FechaDevolucion.HasValue)
                    return Tr("est.entregado.devuelto", "Entregado (devuelto el {0:dd/MM})",
                              new object[] { p.FechaDevolucion.Value });
                int? dias = p.DiasEnPoderDelCliente(DateTime.Today);
                if (dias.HasValue)
                    return Tr("est.entregado.enpoder", "Entregado, en poder del cliente ({0} días)",
                              new object[] { dias.Value });
            }
            return EstadoLabel(p.Estado);
        }

        private string EstadoPrendaLabel(BE.EstadoPrenda estado)
        {
            var t = Traductor.ObtenerTraducciones(_idioma);
            switch (estado)
            {
                case BE.EstadoPrenda.Disponible:  return t.ContainsKey("prenda.disponible")  ? t["prenda.disponible"].Texto  : "Disponible";
                case BE.EstadoPrenda.EnUso:       return t.ContainsKey("prenda.enuso")       ? t["prenda.enuso"].Texto       : "En Uso";
                case BE.EstadoPrenda.EnLimpieza:  return t.ContainsKey("prenda.enlimpieza")  ? t["prenda.enlimpieza"].Texto  : "En Limpieza";
                case BE.EstadoPrenda.Baja:        return t.ContainsKey("prenda.baja")        ? t["prenda.baja"].Texto        : "Baja";
                default: return estado.ToString();
            }
        }

        private void BtnHistorial_Click(object sender, EventArgs e)
        {
            var pedido = ObtenerPedidoSeleccionado();
            if (pedido == null) return;

            using (var frm = new PedidoHistorialForm(pedido.IdPedido))
                frm.ShowDialog(this);
        }
    }
}
