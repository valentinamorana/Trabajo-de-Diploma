using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Servicios.Multiidioma;

namespace GUI
{
    public partial class FormIdiomas : FormBase, IIdiomaObserver
    {
        protected override Label MensajeLabel => lblMensaje;

        private readonly BLL.IdiomaService  _bllIdioma  = new BLL.IdiomaService();
        private List<BE.Idioma>      _idiomas     = new List<BE.Idioma>();
        private int                  _idIdiomaSeleccionado = 0;

        public FormIdiomas()
        {
            InitializeComponent();
            Estilos.EstiloFormulario.Grilla(dgvIdiomas);
            Estilos.EstiloFormulario.Grilla(dgvTraducciones);
            Estilos.EstiloFormulario.Grilla(dgvControles);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Traducir(GestorIdioma.IdiomaActual);
            ConfigurarGrillas();
            CargarIdiomas();
            CargarControles();
        }

        private void BtnNuevoIdioma_Click(object sender, EventArgs e)
        {
            string codigo = Pedir(Tr("idiomas.dlg.nuevo.t", "Nuevo idioma"), Tr("idiomas.dlg.nuevo.codigo", "Código (ej: FR, IT, PT), máx. 5:"));
            if (string.IsNullOrWhiteSpace(codigo)) return;
            string nombre = Pedir(Tr("idiomas.dlg.nuevo.t", "Nuevo idioma"), Tr("idiomas.dlg.nuevo.nombre", "Nombre del idioma (ej: Français):"));
            if (string.IsNullOrWhiteSpace(nombre)) return;
            try
            {
                _bllIdioma.CrearIdioma(codigo, nombre);
                CargarIdiomas();
                MostrarOk(string.Format(Tr("idiomas.ok.creado", "Idioma '{0}' creado como inactivo. Actívelo cuando cargue sus traducciones."), nombre.Trim()));
            }
            catch (Exception ex) { MostrarError(ex); }
        }

        private void BtnRenombrarIdioma_Click(object sender, EventArgs e)
        {
            if (_idIdiomaSeleccionado == 0) { MostrarError(Tr("idiomas.msg.selecc", "Seleccione un idioma de la grilla.")); return; }
            string nombre = Pedir(Tr("idiomas.dlg.renombrar.t", "Renombrar idioma"), Tr("idiomas.dlg.renombrar.p", "Nuevo nombre:"));
            if (string.IsNullOrWhiteSpace(nombre)) return;
            try
            {
                _bllIdioma.ModificarIdioma(_idIdiomaSeleccionado, nombre);
                CargarIdiomas();
                MostrarOk(Tr("idiomas.ok.renombrado", "Idioma renombrado."));
            }
            catch (Exception ex) { MostrarError(ex); }
        }

        private void RefrescarIdiomasGlobales()
        {
            try
            {
                var activos = _bllIdioma.ObtenerIdiomasActivosComoIdioma();
                if (activos != null && activos.Count > 0)
                {
                    GestorIdioma.SetIdiomasDisponibles(activos);
                    GestorIdioma.CambiarIdioma(GestorIdioma.IdiomaActual);
                }
            }
            catch { }
        }

        private string Pedir(string titulo, string prompt)
        {
            using (var dlg = new InputDialog(titulo, prompt, esPassword: false))
                return dlg.ShowDialog(this) == DialogResult.OK ? dlg.InputText : null;
        }

        public void UpdateLanguage(Idioma idioma)
        {
            Traducir(idioma);
            CargarControles();
            CargarIdiomas();
        }

        private void Traducir(Idioma idioma)
        {
            this.Text               = Tr("frm.idiomas",            "Gestión de Idiomas");
            lblTituloIdiomas.Text   = Tr("lbl.idiomas.titulo",     "Idiomas del sistema");
            lblTituloTrad.Text      = Tr("lbl.idiomas.trad",       "Traducciones del idioma seleccionado");
            lblTituloControles.Text = Tr("lbl.idiomas.controles",  "Controles traducibles");
            btnActivar.Text         = Tr("btn.idiomas.activar",    "Activar");
            btnDesactivar.Text      = Tr("btn.idiomas.desactivar", "Desactivar");
            btnGuardar.Text         = Tr("btn.idiomas.guardar",    "Guardar cambios");
            btnNuevoIdioma.Text     = Tr("btn.idiomas.nuevo",      "Nuevo idioma");
            btnRenombrarIdioma.Text = Tr("btn.idiomas.renombrar",  "Renombrar");
        }

        private void ConfigurarGrillas()
        {
            dgvIdiomas.SelectionMode           = DataGridViewSelectionMode.FullRowSelect;
            dgvIdiomas.MultiSelect             = false;
            dgvIdiomas.ReadOnly                = true;
            dgvIdiomas.AllowUserToAddRows      = false;
            dgvIdiomas.AllowUserToDeleteRows   = false;
            dgvIdiomas.AutoSizeColumnsMode     = DataGridViewAutoSizeColumnsMode.Fill;
            dgvIdiomas.RowHeadersVisible       = false;

            dgvTraducciones.SelectionMode          = DataGridViewSelectionMode.FullRowSelect;
            dgvTraducciones.MultiSelect            = false;
            dgvTraducciones.AllowUserToAddRows     = false;
            dgvTraducciones.AllowUserToDeleteRows  = false;
            dgvTraducciones.AutoSizeColumnsMode    = DataGridViewAutoSizeColumnsMode.Fill;
            dgvTraducciones.RowHeadersVisible      = false;
            dgvTraducciones.CellEndEdit           -= DgvTraducciones_CellEndEdit;
            dgvTraducciones.CellEndEdit           += DgvTraducciones_CellEndEdit;

            dgvControles.SelectionMode          = DataGridViewSelectionMode.FullRowSelect;
            dgvControles.MultiSelect            = false;
            dgvControles.ReadOnly               = true;
            dgvControles.AllowUserToAddRows     = false;
            dgvControles.AllowUserToDeleteRows  = false;
            dgvControles.AutoSizeColumnsMode    = DataGridViewAutoSizeColumnsMode.Fill;
            dgvControles.RowHeadersVisible      = false;
        }

        private void CargarControles()
        {
            try
            {
                dgvControles.Rows.Clear();
                dgvControles.Columns.Clear();
                dgvControles.Columns.Add("colCtrlId",   Tr("col.idiomas.id",         "ID"));
                dgvControles.Columns.Add("colCtrlClave",Tr("col.idiomas.clave",      "Clave"));
                dgvControles.Columns.Add("colCtrlForm", Tr("col.idiomas.formulario", "Formulario"));
                dgvControles.Columns["colCtrlId"].Width = 40;

                foreach (var c in _bllIdioma.ObtenerControles())
                    dgvControles.Rows.Add(c.IdControl, c.Clave, c.Formulario);
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private void CargarIdiomas()
        {
            try
            {
                int prevSeleccionado = _idIdiomaSeleccionado;

                _idiomas = _bllIdioma.ObtenerTodosLosIdiomas();

                dgvIdiomas.SelectionChanged -= DgvIdiomas_SelectionChanged;
                dgvIdiomas.Rows.Clear();
                dgvIdiomas.Columns.Clear();

                dgvIdiomas.Columns.Add("colId",     Tr("col.idiomas.id",      "ID"));
                dgvIdiomas.Columns.Add("colCodigo", Tr("col.idiomas.codigo",  "Código"));
                dgvIdiomas.Columns.Add("colNombre", Tr("col.idiomas.nombre",  "Nombre"));
                dgvIdiomas.Columns.Add("colActivo", Tr("col.idiomas.activo",  "Activo"));
                dgvIdiomas.Columns.Add("colDefault",Tr("col.idiomas.default", "Default"));

                dgvIdiomas.Columns["colId"].Width      = 40;
                dgvIdiomas.Columns["colCodigo"].Width  = 60;
                dgvIdiomas.Columns["colActivo"].Width  = 60;
                dgvIdiomas.Columns["colDefault"].Width = 65;

                string si = Tr("lbl.idiomas.si", "Sí"), no = Tr("lbl.idiomas.no", "No");
                foreach (var idm in _idiomas)
                    dgvIdiomas.Rows.Add(
                        idm.IdIdioma,
                        idm.Codigo,
                        idm.Nombre,
                        idm.Activo   ? si : no,
                        idm.EsDefault? si : no);

                dgvIdiomas.SelectionChanged += DgvIdiomas_SelectionChanged;

                bool restaurado = false;
                if (prevSeleccionado != 0)
                {
                    foreach (DataGridViewRow row in dgvIdiomas.Rows)
                    {
                        if (Convert.ToInt32(row.Cells["colId"].Value) == prevSeleccionado)
                        {
                            row.Selected = true;
                            _idIdiomaSeleccionado = prevSeleccionado;
                            restaurado = true;
                            break;
                        }
                    }
                }
                if (!restaurado && dgvIdiomas.Rows.Count > 0)
                    dgvIdiomas.Rows[0].Selected = true;

                ActualizarBotonesIdioma();
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private void CargarTraducciones(int idIdioma)
        {
            try
            {
                var filas = _bllIdioma.ObtenerTraduccionesPorIdioma(idIdioma);

                dgvTraducciones.Rows.Clear();
                dgvTraducciones.Columns.Clear();

                var colIdControl = new DataGridViewTextBoxColumn { Name = "colIdControl", HeaderText = Tr("col.idiomas.id", "ID"), Width = 40, ReadOnly = true };
                var colClave     = new DataGridViewTextBoxColumn { Name = "colClave",     HeaderText = Tr("col.idiomas.clave", "Clave"),      ReadOnly = true };
                var colFormulario= new DataGridViewTextBoxColumn { Name = "colFormulario",HeaderText = Tr("col.idiomas.formulario", "Formulario"), ReadOnly = true, Width = 120 };
                var colReferencia= new DataGridViewTextBoxColumn { Name = "colReferencia",HeaderText = Tr("col.idiomas.referencia", "Referencia (por defecto)"), ReadOnly = true };
                colReferencia.DefaultCellStyle.ForeColor = Tema.TextoSecundario;
                var colTexto     = new DataGridViewTextBoxColumn { Name = "colTexto",     HeaderText = Tr("col.idiomas.texto", "Texto / Traducción"), ReadOnly = false };

                dgvTraducciones.Columns.AddRange(colIdControl, colClave, colFormulario, colReferencia, colTexto);

                var refDict = Traductor.ObtenerTraduccionesHardcode(Traductor.ObtenerIdiomaDefault());

                foreach (var f in filas)
                {
                    string referencia = refDict != null && refDict.ContainsKey(f.Clave) ? refDict[f.Clave].Texto : "";
                    dgvTraducciones.Rows.Add(f.IdControl, f.Clave, f.Formulario, referencia, f.Texto);
                }

                var tOk = Traductor.ObtenerTraducciones(GestorIdioma.IdiomaActual);
                string fmtOk = tOk.ContainsKey("msg.idiomas.cargadas") ? tOk["msg.idiomas.cargadas"].Texto : "{0} traducción(es) cargadas.";
                MostrarOk(string.Format(fmtOk, filas.Count));
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private void DgvIdiomas_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvIdiomas.SelectedRows.Count == 0) return;

            var row = dgvIdiomas.SelectedRows[0];
            _idIdiomaSeleccionado = Convert.ToInt32(row.Cells["colId"].Value);

            ActualizarBotonesIdioma();
            CargarTraducciones(_idIdiomaSeleccionado);
        }

        private void ActualizarBotonesIdioma()
        {
            if (dgvIdiomas.SelectedRows.Count == 0 || _idiomas.Count == 0)
            {
                btnActivar.Enabled   = false;
                btnDesactivar.Enabled = false;
                return;
            }

            var row   = dgvIdiomas.SelectedRows[0];
            int id    = Convert.ToInt32(row.Cells["colId"].Value);
            var idm   = _idiomas.Find(i => i.IdIdioma == id);
            if (idm == null) return;

            btnActivar.Enabled    = !idm.Activo;
            btnDesactivar.Enabled =  idm.Activo && !idm.EsDefault;
        }

        private void BtnActivar_Click(object sender, EventArgs e)
        {
            if (_idIdiomaSeleccionado == 0) return;
            try
            {
                int faltantes = _bllIdioma.ContarTraduccionesFaltantes(_idIdiomaSeleccionado);
                if (faltantes > 0)
                {
                    var confirm = (FormBase.MostrarConfirmacionSiNo(this,
                        string.Format(Tr("idiomas.conf.incompleto",
                            "Este idioma tiene {0} control(es) sin traducir.\nSi lo activa, esos textos se mostrarán en el idioma por defecto.\n\n¿Activar de todos modos?"), faltantes),
                        Tr("idiomas.conf.incompleto.t", "Traducciones incompletas"), porDefectoNo: true) ? DialogResult.Yes : DialogResult.No);
                    if (confirm != DialogResult.Yes) return;
                }

                _bllIdioma.ActivarIdioma(_idIdiomaSeleccionado);
                var t = Traductor.ObtenerTraducciones(GestorIdioma.IdiomaActual);
                MostrarOk(t.ContainsKey("msg.idiomas.activado") ? t["msg.idiomas.activado"].Texto : "Idioma activado.");
                CargarIdiomas();
                RefrescarIdiomasGlobales();
            }
            catch (Exception ex) { MostrarError(ex); }
        }

        private void BtnDesactivar_Click(object sender, EventArgs e)
        {
            if (_idIdiomaSeleccionado == 0) return;

            var confirm = (FormBase.MostrarConfirmacionSiNo(this,
                Tr("conf.idiomas.desactivar", "¿Desactivar este idioma? Los usuarios no podrán seleccionarlo."),
                Tr("conf.idiomas.titulo", "Confirmar"), porDefectoNo: true) ? DialogResult.Yes : DialogResult.No);
            if (confirm != DialogResult.Yes) return;
            try
            {
                _bllIdioma.DesactivarIdioma(_idIdiomaSeleccionado);
                var t2 = Traductor.ObtenerTraducciones(GestorIdioma.IdiomaActual);
                MostrarOk(t2.ContainsKey("msg.idiomas.desactivado") ? t2["msg.idiomas.desactivado"].Texto : "Idioma desactivado.");
                CargarIdiomas();
                RefrescarIdiomasGlobales();
            }
            catch (Exception ex) { MostrarError(ex); }
        }

        private void DgvTraducciones_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (_idIdiomaSeleccionado == 0 || e.RowIndex < 0) return;
            if (!dgvTraducciones.Columns.Contains("colTexto")) return;
            if (dgvTraducciones.Columns[e.ColumnIndex].Name != "colTexto") return;

            var row = dgvTraducciones.Rows[e.RowIndex];
            if (row.Cells["colIdControl"].Value == null) return;

            int    idControl = Convert.ToInt32(row.Cells["colIdControl"].Value);
            string texto     = row.Cells["colTexto"].Value?.ToString() ?? string.Empty;

            try
            {
                _bllIdioma.GuardarTraduccion(idControl, _idIdiomaSeleccionado, texto);
                MostrarOk(Tr("msg.idiomas.guardada.una", "Traducción guardada."));
                RefrescarTraduccionesEnVivoSiActivo();
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private void RefrescarTraduccionesEnVivoSiActivo()
        {
            var idiomaActual  = GestorIdioma.IdiomaActual;
            var idiomaEditado = _idiomas.Find(i => i.IdIdioma == _idIdiomaSeleccionado);
            if (idiomaActual != null && idiomaEditado != null
                && idiomaEditado.Codigo == idiomaActual.Id)
            {
                var dictActualizado = _bllIdioma.CargarTraducciones(idiomaActual.Id);
                GestorIdioma.CambiarIdioma(idiomaActual, dictActualizado);
            }
        }

        private void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (_idIdiomaSeleccionado == 0)
            {
                var tSel = Traductor.ObtenerTraducciones(GestorIdioma.IdiomaActual);
                MostrarError(tSel.ContainsKey("msg.idiomas.seleccionar") ? tSel["msg.idiomas.seleccionar"].Texto : "Seleccione un idioma primero.");
                return;
            }

            dgvTraducciones.EndEdit();

            int guardadas = 0;
            int errores   = 0;

            foreach (DataGridViewRow row in dgvTraducciones.Rows)
            {
                if (row.IsNewRow) continue;
                if (row.Cells["colTexto"].Value == null) continue;

                int    idControl = Convert.ToInt32(row.Cells["colIdControl"].Value);
                string texto     = row.Cells["colTexto"].Value?.ToString() ?? string.Empty;

                try
                {
                    _bllIdioma.GuardarTraduccion(idControl, _idIdiomaSeleccionado, texto);
                    guardadas++;
                }
                catch
                {
                    errores++;
                }
            }

            if (errores == 0)
            {
                var tG = Traductor.ObtenerTraducciones(GestorIdioma.IdiomaActual);
                string fmtG = tG.ContainsKey("msg.idiomas.guardadas") ? tG["msg.idiomas.guardadas"].Texto : "{0} traducción(es) guardadas correctamente.";
                MostrarOk(string.Format(fmtG, guardadas));

                RefrescarTraduccionesEnVivoSiActivo();
            }
            else
            {
                var tGE = Traductor.ObtenerTraducciones(GestorIdioma.IdiomaActual);
                string fmtGE = tGE.ContainsKey("msg.idiomas.guardadas.error") ? tGE["msg.idiomas.guardadas.error"].Texto : "Se guardaron {0} y fallaron {1}.";
                MostrarError(string.Format(fmtGE, guardadas, errores));
            }
        }
    }
}
