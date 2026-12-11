using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Servicios.Multiidioma;

namespace GUI
{
    public partial class Planes : FormBase, IIdiomaObserver
    {
        protected override Label MensajeLabel => lblMensaje;

        private readonly BLL.Interfaces.IPlanSuscripcionService planBLL = new BLL.PlanSuscripcion();

        private List<BE.PlanSuscripcion> _planes = new List<BE.PlanSuscripcion>();
        private int _idEnEdicion = 0;

        private Idioma _idioma = GestorIdioma.IdiomaActual;

        public Planes()
        {
            InitializeComponent();
            Estilos.EstiloFormulario.Grilla(dgvPlanes);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Traducir(GestorIdioma.IdiomaActual);
        }

        public void UpdateLanguage(Idioma idioma) => Traducir(idioma);

        private void Traducir(Idioma idioma)
        {
            _idioma = idioma;
            var t = Traductor.ObtenerTraducciones(idioma);
            if (this.Tag != null && t.ContainsKey(this.Tag.ToString()))
                this.Text = t[this.Tag.ToString()].Texto;
            Aplicar(lblFormTitulo,  t);
            Aplicar(lblNombrePlan,  t);
            Aplicar(lblLimite,      t);
            Aplicar(lblPrecio,      t);
            Aplicar(btnGuardar,     t);
            Aplicar(btnNuevo,       t);
            Aplicar(lblAcciones,    t);
            Aplicar(btnDesactivar,  t);
            Aplicar(btnEditar,      t);
            Aplicar(btnActivar,     t);
            Aplicar(lblTituloGrilla,t);
            TraducirHeadersGrilla();
            if (_planes.Count > 0) CargarPlanes();
        }

        private void TraducirHeadersGrilla()
        {
            var t = Traductor.ObtenerTraducciones(_idioma);
            void RH(string col, string key, string fallback)
            {
                if (dgvPlanes.Columns.Contains(col) && t.ContainsKey(key))
                    dgvPlanes.Columns[col].HeaderText = t[key].Texto;
                else if (dgvPlanes.Columns.Contains(col))
                    dgvPlanes.Columns[col].HeaderText = fallback;
            }
            RH("Nombre",  "col.plan.nombre",  "Nombre");
            RH("Prendas", "col.plan.prendas", "Prendas");
            RH("Precio",  "col.plan.precio",  "Precio");
            RH("Estado",  "col.plan.estado",  "Estado");
        }

        private static void Aplicar(Control c, IDictionary<string, Traduccion> t)
        {
            if (c?.Tag != null && t.ContainsKey(c.Tag.ToString()))
                c.Text = t[c.Tag.ToString()].Texto;
        }

        private void Planes_Load(object sender, EventArgs e)
        {
            CargarPlanes();
        }

        private void BtnNuevo_Click(object sender, EventArgs e)
        {
            LimpiarFormulario();
        }

        private void DgvPlanes_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            CargarPlanEnFormulario();
        }

        private void BtnEditar_Click(object sender, EventArgs e) => CargarPlanEnFormulario();

        private void CargarPlanes()
        {
            try
            {
                _planes = planBLL.ObtenerTodos();
                var tabla = new DataTable();
                tabla.Columns.Add("ID",      typeof(int));
                tabla.Columns.Add("Nombre",  typeof(string));
                tabla.Columns.Add("Prendas", typeof(int));
                tabla.Columns.Add("Precio",  typeof(string));
                tabla.Columns.Add("Estado",  typeof(string));

                string lblActivo   = Tr("plan.activo",   "Activo");
                string lblInactivo = Tr("plan.inactivo", "Inactivo");

                foreach (var p in _planes)
                    tabla.Rows.Add(p.IdPlan, p.Nombre, p.LimitePrendas,
                        $"${p.Precio:N2}", p.Estado ? lblActivo : lblInactivo);

                dgvPlanes.DataSource = tabla;
                if (dgvPlanes.Columns.Contains("ID"))
                    dgvPlanes.Columns["ID"].Width = 40;

                TraducirHeadersGrilla();

                int rowIdx = 0;
                foreach (DataGridViewRow fila in dgvPlanes.Rows)
                {
                    if (rowIdx < _planes.Count && !_planes[rowIdx].Estado)
                    {
                        fila.DefaultCellStyle.ForeColor = Color.Gray;
                        fila.DefaultCellStyle.Font = new Font("Segoe UI", 8.5f, FontStyle.Italic);
                    }
                    rowIdx++;
                }

                MostrarCarga(Tr("msg.planes.cargados", "{0} plan(es) cargado(s).", new object[] { _planes.Count }));
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private void DgvPlanes_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvPlanes.SelectedRows.Count == 0)
            {
                btnDesactivar.Enabled = false;
                btnActivar.Enabled    = false;
                btnEditar.Enabled     = false;
                return;
            }

            int id   = Convert.ToInt32(dgvPlanes.SelectedRows[0].Cells["ID"].Value);
            var plan = _planes.Find(p => p.IdPlan == id);
            if (plan == null) return;

            btnDesactivar.Enabled = plan.Estado;
            btnActivar.Enabled    = !plan.Estado;
            btnEditar.Enabled     = true;
        }

        private void CargarPlanEnFormulario()
        {
            if (dgvPlanes.SelectedRows.Count == 0) return;
            int id   = Convert.ToInt32(dgvPlanes.SelectedRows[0].Cells["ID"].Value);
            var plan = _planes.Find(p => p.IdPlan == id);
            if (plan == null) return;

            _idEnEdicion       = plan.IdPlan;
            lblFormTitulo.Text = Tr("lbl.editplan", "Editar Plan");
            txtNombre.Text     = plan.Nombre;
            nudLimite.Value    = plan.LimitePrendas;
            nudPrecio.Value    = plan.Precio;
        }

        private void LimpiarFormulario()
        {
            _idEnEdicion       = 0;
            lblFormTitulo.Text = Tr("lbl.nuevopla", "Nuevo Plan");
            txtNombre.Clear();
            nudLimite.Value    = 3;
            nudPrecio.Value    = 0;
            LimpiarMensaje();
            dgvPlanes.ClearSelection();
        }

        private void BtnGuardar_Click(object sender, EventArgs e)
        {
            lblMensaje.Text = string.Empty;
            try
            {
                var plan = new BE.PlanSuscripcion
                {
                    IdPlan        = _idEnEdicion,
                    Nombre        = txtNombre.Text.Trim(),
                    LimitePrendas = (int)nudLimite.Value,
                    Precio        = nudPrecio.Value
                };

                if (_idEnEdicion == 0)
                {
                    planBLL.Alta(plan);
                    MostrarOk(Tr("msg.planes.creado", "Plan '{0}' creado.", new object[] { plan.Nombre }));
                }
                else
                {
                    planBLL.Modificar(plan);
                    MostrarOk(Tr("msg.planes.actualizado", "Plan '{0}' actualizado.", new object[] { plan.Nombre }));
                }

                LimpiarFormulario();
                CargarPlanes();
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private void BtnDesactivar_Click(object sender, EventArgs e)
        {
            if (dgvPlanes.SelectedRows.Count == 0) return;
            int id   = Convert.ToInt32(dgvPlanes.SelectedRows[0].Cells["ID"].Value);
            var plan = _planes.Find(p => p.IdPlan == id);
            if (plan == null) return;

            var confirm = (FormBase.MostrarConfirmacionSiNo(this,
                Tr("conf.planes.desat.msg", "¿Desactivar el plan '{0}'?\n\nLos clientes con este plan no serán afectados.", new object[] { plan.Nombre }),
                Tr("conf.planes.desat.tit", "Confirmar Desactivación"), porDefectoNo: true) ? DialogResult.Yes : DialogResult.No);

            if (confirm != DialogResult.Yes) return;

            try
            {
                planBLL.Desactivar(id);
                MostrarOk(Tr("msg.planes.desactivado", "Plan '{0}' desactivado.", new object[] { plan.Nombre }));
                LimpiarFormulario();
                CargarPlanes();
            }
            catch (Exception ex) { MostrarError(ex); }
        }

        private void BtnActivar_Click(object sender, EventArgs e)
        {
            if (dgvPlanes.SelectedRows.Count == 0) return;
            int id   = Convert.ToInt32(dgvPlanes.SelectedRows[0].Cells["ID"].Value);
            var plan = _planes.Find(p => p.IdPlan == id);
            if (plan == null) return;

            var confirm = (FormBase.MostrarConfirmacionSiNo(this,
                Tr("conf.planes.act.msg", "¿Reactivar el plan '{0}'?\n\nEl plan volverá a estar disponible para nuevas suscripciones.", new object[] { plan.Nombre }),
                Tr("conf.planes.act.tit", "Confirmar Activación"), porDefectoNo: false) ? DialogResult.Yes : DialogResult.No);

            if (confirm != DialogResult.Yes) return;

            try
            {
                planBLL.Activar(id);
                MostrarOk(Tr("msg.planes.reactivado", "Plan '{0}' reactivado.", new object[] { plan.Nombre }));
                LimpiarFormulario();
                CargarPlanes();
            }
            catch (Exception ex) { MostrarError(ex); }
        }
    }
}
