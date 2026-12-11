using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using Servicios.Multiidioma;

namespace GUI
{
    public partial class Usuarios : FormBase, IIdiomaObserver
    {
        protected override Label MensajeLabel => lblMensaje;

        private readonly BLL.Usuario usuarioBLL  = new BLL.Usuario();
        private readonly BLL.Familia _familiaBLL = new BLL.Familia();

        private Idioma _idioma = GestorIdioma.IdiomaActual;

        private bool _viendoArchivados = false;

        private List<BE.Usuario> _usuarios = new List<BE.Usuario>();
        private int  _idSeleccionado = 0;
        private bool _modoAlta = false;

        public Usuarios()
        {
            InitializeComponent();
            Estilos.EstiloFormulario.Grilla(dgvUsuarios);
            Estilos.EstiloFormulario.Grilla(dgvDatos);
            HabilitarEdicion(false);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Traducir(GestorIdioma.IdiomaActual);
            CargarRoles();
            CargarDatos();
            CargarUsuarios();
        }

        public void UpdateLanguage(Idioma idioma)
        {
            Traducir(idioma);
            if (!HayEdicionEnCurso()) CargarDatos(txtBuscar.Text);
            CargarUsuarios();
        }

        private void Traducir(Idioma idioma)
        {
            _idioma = idioma;
            var t = Traductor.ObtenerTraducciones(idioma);
            if (this.Tag != null && t.ContainsKey(this.Tag.ToString()))
                this.Text = t[this.Tag.ToString()].Texto;
            lblTitulo.Text  = Tr("lbl.adminusr.titulo", "Administración de Usuarios");
            tabCuentas.Text = Tr("usr.tab.cuentas",     "Cuentas");
            tabDatos.Text   = Tr("usr.tab.datos",       "Datos administrativos");

            Aplicar(btnRefrescar,         t);
            Aplicar(lblResetTitulo,       t);
            Aplicar(lblResetInfo,         t);
            Aplicar(btnResetearClave,     t);
            Aplicar(lblDesbloquearTitulo, t);
            Aplicar(lblDesbloquearInfo,   t);
            Aplicar(btnDesbloquear,       t);
            Aplicar(lblListaTitulo,       t);
            Aplicar(btnArchivar,          t);
            Aplicar(btnVerArchivados,     t);
            Aplicar(btnPurgar,            t);
            if (_viendoArchivados) btnVerArchivados.Text = Tr("btn.usr.veractivos", "Ver activos");
            TraducirHeadersGrilla();

            lblBuscar.Text     = Tr("lbl.adminusr.buscar",    "Buscar (nombre, apellido o email):");
            btnBuscar.Text     = Tr("btn.adminusr.buscar",    "Buscar");
            btnVerTodos.Text   = Tr("btn.adminusr.refrescar", "Ver todos");
            btnNuevo.Text      = Tr("btn.adminusr.nuevo",     "Nuevo usuario");
            lblDatos.Text      = Tr("lbl.adminusr.datos",     "Datos del usuario seleccionado");
            lblNombre.Text     = Tr("lbl.adminusr.nombre",    "Nombre:");
            lblApellido.Text   = Tr("lbl.adminusr.apellido",  "Apellido:");
            lblUsername.Text   = Tr("lbl.adminusr.username",  "Nombre de usuario:");
            lblEmail.Text      = Tr("lbl.adminusr.email",     "Email:");
            lblNacimiento.Text = Tr("lbl.adminusr.nacimiento","Fecha de nacimiento:");
            lblRol.Text        = Tr("lbl.adminusr.rol",       "Rol:");
            btnGuardar.Text    = _modoAlta ? Tr("btn.adminusr.crear", "Crear usuario")
                                           : Tr("btn.adminusr.guardar", "Guardar cambios");
            btnCambiarRol.Text = Tr("btn.adminusr.cambiarrol","Cambiar rol");
            btnHistorial.Text  = Tr("btn.adminusr.historial", "Ver historial de cambios");
            TraducirHeadersDatos();
        }

        private static void Aplicar(Control c, IDictionary<string, Traduccion> t)
        {
            if (c?.Tag != null && t.ContainsKey(c.Tag.ToString()))
                c.Text = t[c.Tag.ToString()].Texto;
        }

        private void Tabs_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (tabs.SelectedTab == tabDatos) { if (!HayEdicionEnCurso()) CargarDatos(txtBuscar.Text); }
            else CargarUsuarios();
        }

        private bool HayEdicionEnCurso() =>
            _modoAlta || (_idSeleccionado != 0 && FotoEdicion() != _fotoAlSeleccionar);

        private string _fotoAlSeleccionar;
        private string FotoEdicion() => string.Join("\u001f",
            txtNombre.Text, txtApellido.Text, txtUsername.Text, txtEmail.Text,
            dtpNacimiento.Checked ? dtpNacimiento.Value.Date.ToString("yyyyMMdd") : "",
            (cmbRol.SelectedItem as RolItem)?.Value ?? "");

        private void TraducirHeadersGrilla()
        {
            var t = Traductor.ObtenerTraducciones(_idioma);
            void RH(string col, string clave, string fallback)
            {
                if (dgvUsuarios.Columns.Contains(col) && t.ContainsKey(clave))
                    dgvUsuarios.Columns[col].HeaderText = t[clave].Texto;
                else if (dgvUsuarios.Columns.Contains(col))
                    dgvUsuarios.Columns[col].HeaderText = fallback;
            }
            RH("Username", "col.usr.username", "Usuario");
            RH("Perfil",   "col.usr.perfil",   "Perfil");
            RH("Estado",   "col.usr.estado",   "Estado");

            if (dgvUsuarios.Columns.Contains("_BloqueadoKey"))
                dgvUsuarios.Columns["_BloqueadoKey"].Visible = false;
        }

        private void BtnRefrescar_Click(object sender, EventArgs e)
        {
            CargarUsuarios();
        }

        private void DgvUsuarios_SelectionChanged(object sender, EventArgs e)
        {
            bool haySeleccion = dgvUsuarios.SelectedRows.Count > 0;

            if (_viendoArchivados)
            {
                btnResetearClave.Enabled = false;
                btnDesbloquear.Enabled   = false;
                btnArchivar.Enabled      = false;
                return;
            }

            btnResetearClave.Enabled = haySeleccion;
            btnArchivar.Enabled      = haySeleccion;

            if (haySeleccion && dgvUsuarios.Columns.Contains("_BloqueadoKey"))
            {
                var bloqCell = dgvUsuarios.SelectedRows[0].Cells["_BloqueadoKey"];
                btnDesbloquear.Enabled = bloqCell?.Value?.ToString() == "1";
            }
            else
            {
                btnDesbloquear.Enabled = false;
            }
        }

        private void CargarUsuarios()
        {
            try
            {
                List<BE.Usuario> usuarios = _viendoArchivados
                    ? usuarioBLL.ObtenerArchivados()
                    : usuarioBLL.ObtenerTodos();

                string lblActivo    = Tr("usr.activo",    "Activo");
                string lblBloqueada = Tr("usr.bloqueada", "Bloqueada");
                string lblArchivado = Tr("usr.archivado", "Archivado");

                var tabla = new DataTable();
                tabla.Columns.Add("ID",           typeof(int));
                tabla.Columns.Add("Username",     typeof(string));
                tabla.Columns.Add("Perfil",       typeof(string));
                tabla.Columns.Add("Estado",       typeof(string));
                tabla.Columns.Add("_BloqueadoKey", typeof(int));

                foreach (var u in usuarios)
                {
                    string estado = _viendoArchivados
                        ? (u.FechaBaja.HasValue ? $"{lblArchivado} ({u.FechaBaja.Value:d})" : lblArchivado)
                        : (u.Bloqueado ? lblBloqueada : lblActivo);
                    tabla.Rows.Add(
                        u.Id,
                        u.Username,
                        TraductorPerfil.Nombre(u.Perfil),
                        estado,
                        (_viendoArchivados || u.Bloqueado) ? 1 : 0);
                }

                dgvUsuarios.DataSource = tabla;
                TraducirHeadersGrilla();

                foreach (DataGridViewRow fila in dgvUsuarios.Rows)
                {
                    if (fila.Cells["_BloqueadoKey"].Value?.ToString() == "1")
                    {
                        fila.DefaultCellStyle.BackColor = _viendoArchivados ? Tema.PanelClaro : Tema.FondoError;
                        fila.DefaultCellStyle.ForeColor = _viendoArchivados ? Color.DimGray : Color.DarkRed;
                    }
                }

                string fmt = _viendoArchivados
                    ? Tr("msg.usr.archivados", "{0} usuario(s) archivado(s).")
                    : Tr("msg.usr.cargados",   "{0} usuario(s) registrado(s).");
                MostrarCarga(string.Format(fmt, usuarios.Count));

                DgvUsuarios_SelectionChanged(dgvUsuarios, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private void BtnResetearClave_Click(object sender, EventArgs e)
        {
            if (dgvUsuarios.SelectedRows.Count == 0)
            {
                MostrarError(Tr("err.usr.selecciona", "Seleccione un usuario de la lista."));
                return;
            }

            int    idUsuario = Convert.ToInt32(dgvUsuarios.SelectedRows[0].Cells["ID"].Value);
            string username  = dgvUsuarios.SelectedRows[0].Cells["Username"].Value?.ToString() ?? "";

            if (!ConfirmarSiNo(Tr("conf.usr.resetclave",
                    "¿Generar una contraseña nueva para '{0}'?\n\nLa actual deja de funcionar y la nueva se exporta a un archivo.",
                    new object[] { username }),
                    Tr("conf.usr.resetclave.titulo", "Resetear contraseña"), porDefectoNo: true))
                return;

            try
            {
                string rutaArchivo = usuarioBLL.ResetearClave(this.Text, idUsuario, username);
                MostrarOk(string.Format(Tr("msg.usr.clave.regenerada",
                    "Contraseña de '{0}' regenerada. Credenciales en: {1}"), username, rutaArchivo));
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private void BtnDesbloquear_Click(object sender, EventArgs e)
        {
            if (dgvUsuarios.SelectedRows.Count == 0)
            {
                MostrarError(Tr("err.usr.sel.bloqueado", "Seleccione un usuario bloqueado de la lista."));
                return;
            }

            int    idUsuario = Convert.ToInt32(dgvUsuarios.SelectedRows[0].Cells["ID"].Value);
            string username  = dgvUsuarios.SelectedRows[0].Cells["Username"].Value?.ToString() ?? "";

            if (!ConfirmarSiNo(
                    string.Format(Tr("conf.desbloquear.body", "¿Desbloquear la cuenta de '{0}'?"), username),
                    Tr("conf.desbloquear.titulo", "Confirmar Desbloqueo"), porDefectoNo: true))
                return;

            try
            {
                usuarioBLL.Desbloquear(this.Text, idUsuario, username);
                CargarUsuarios();
                MostrarOk(string.Format(Tr("msg.usr.desbloqueada", "Cuenta '{0}' desbloqueada correctamente."), username));
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private void BtnArchivar_Click(object sender, EventArgs e)
        {
            if (_viendoArchivados || dgvUsuarios.SelectedRows.Count == 0) return;

            int    idUsuario = Convert.ToInt32(dgvUsuarios.SelectedRows[0].Cells["ID"].Value);
            string username  = dgvUsuarios.SelectedRows[0].Cells["Username"].Value?.ToString() ?? "";

            if (!ConfirmarSiNo(
                    string.Format(Tr("conf.usr.archivar.body",
                        "¿Archivar al usuario '{0}'?\n\nNo podrá iniciar sesión y saldrá de la lista, pero se conserva su historial.\nPodrá eliminarse definitivamente tras 1 año."), username),
                    Tr("conf.usr.archivar.titulo", "Confirmar Archivado"), porDefectoNo: true))
                return;

            try
            {
                usuarioBLL.Eliminar(this.Text, idUsuario, username);
                CargarUsuarios();
                MostrarOk(string.Format(Tr("msg.usr.archivado", "Usuario '{0}' archivado correctamente."), username));
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private void BtnVerArchivados_Click(object sender, EventArgs e)
        {
            _viendoArchivados = !_viendoArchivados;
            btnVerArchivados.Text = _viendoArchivados
                ? Tr("btn.usr.veractivos",    "Ver activos")
                : Tr("btn.usr.verarchivados", "Ver archivados");
            CargarUsuarios();
        }

        private void BtnPurgar_Click(object sender, EventArgs e)
        {
            int elegibles;
            try { elegibles = usuarioBLL.ObtenerArchivadosParaPurga().Count; }
            catch (Exception ex) { MostrarError(ex); return; }

            if (elegibles == 0)
            {
                MostrarOk(Tr("msg.usr.purga.ninguno", "No hay usuarios archivados con más de 1 año para purgar."));
                return;
            }

            if (!ConfirmarSiNo(
                    string.Format(Tr("conf.usr.purgar.body",
                        "Se eliminarán DEFINITIVAMENTE {0} usuario(s) archivado(s) hace más de 1 año.\nEsta acción no se puede deshacer.\n\n¿Continuar?"), elegibles),
                    Tr("conf.usr.purgar.titulo", "Confirmar Purga"), porDefectoNo: true))
                return;

            try
            {
                int eliminados = usuarioBLL.PurgarArchivados(this.Text);
                CargarUsuarios();
                MostrarOk(string.Format(Tr("msg.usr.purga.ok", "{0} usuario(s) eliminado(s) definitivamente."), eliminados));
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private void TraducirHeadersDatos()
        {
            if (dgvDatos.Columns.Count == 0) return;
            void RH(string col, string clave, string fb)
            {
                if (dgvDatos.Columns.Contains(col)) dgvDatos.Columns[col].HeaderText = Tr(clave, fb);
            }
            RH("Username", "col.usr.username",      "Usuario");
            RH("Nombre",   "col.adminusr.nombre",   "Nombre");
            RH("Apellido", "col.adminusr.apellido", "Apellido");
            RH("Email",    "col.adminusr.email",    "Email");
            RH("Perfil",   "col.usr.perfil",        "Rol");
        }

        private void CargarRoles()
        {
            try
            {
                var items = new List<RolItem>();
                foreach (var r in _familiaBLL.ObtenerRoles()) items.Add(new RolItem(r, TraductorPerfil.Nombre(r)));
                cmbRol.DataSource    = items;
                cmbRol.DisplayMember = "Label";
                cmbRol.ValueMember   = "Value";
                cmbRol.SelectedIndex = -1;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("[Usuarios.CargarRoles] " + ex.Message);
            }
        }

        private void CargarDatos(string filtro = null, Predicate<BE.Usuario> seleccionar = null)
        {
            try
            {
                _usuarios = string.IsNullOrWhiteSpace(filtro)
                    ? usuarioBLL.ObtenerTodos()
                    : usuarioBLL.Buscar(filtro);

                var tabla = new DataTable();
                tabla.Columns.Add("ID",       typeof(int));
                tabla.Columns.Add("Username", typeof(string));
                tabla.Columns.Add("Nombre",   typeof(string));
                tabla.Columns.Add("Apellido", typeof(string));
                tabla.Columns.Add("Email",    typeof(string));
                tabla.Columns.Add("Perfil",   typeof(string));
                foreach (var u in _usuarios)
                    tabla.Rows.Add(u.Id, u.Username, u.Nombre, u.Apellido, u.Email,
                                   TraductorPerfil.Nombre(u.Perfil));

                dgvDatos.DataSource = tabla;
                if (dgvDatos.Columns.Contains("ID")) dgvDatos.Columns["ID"].Visible = false;
                if (dgvDatos.Columns.Contains("Email")) dgvDatos.Columns["Email"].FillWeight = 170;
                TraducirHeadersDatos();

                MostrarCarga(string.Format(Tr("msg.adminusr.cargados", "{0} usuario(s)."), _usuarios.Count));
                SeleccionarFilaDatos(seleccionar);
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private void SeleccionarFilaDatos(Predicate<BE.Usuario> seleccionar)
        {
            if (dgvDatos.Rows.Count == 0)
            {
                dgvDatos.ClearSelection();
                LimpiarEdicion();
                return;
            }
            int? idBuscado = seleccionar == null ? (int?)null : _usuarios.Find(seleccionar)?.Id;
            DataGridViewRow fila = dgvDatos.Rows[0];
            if (idBuscado.HasValue)
                foreach (DataGridViewRow r in dgvDatos.Rows)
                    if (Convert.ToInt32(r.Cells["ID"].Value) == idBuscado.Value) { fila = r; break; }

            var celda = fila.Cells.Cast<DataGridViewCell>().FirstOrDefault(c => c.Visible);
            if (celda != null) dgvDatos.CurrentCell = celda;
            dgvDatos.ClearSelection();
            fila.Selected = true;
            DgvDatos_SelectionChanged(dgvDatos, EventArgs.Empty);
        }

        private void DgvDatos_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvDatos.SelectedRows.Count == 0) { LimpiarEdicion(); return; }
            int id = Convert.ToInt32(dgvDatos.SelectedRows[0].Cells["ID"].Value);
            var u = _usuarios.Find(x => x.Id == id);
            if (u == null) { LimpiarEdicion(); return; }

            _modoAlta = false;
            btnGuardar.Text  = Tr("btn.adminusr.guardar", "Guardar cambios");
            _idSeleccionado  = u.Id;
            txtNombre.Text   = u.Nombre   ?? "";
            txtApellido.Text = u.Apellido ?? "";
            txtUsername.Text = u.Username ?? "";
            txtEmail.Text    = u.Email    ?? "";
            if (u.FechaNacimiento.HasValue)
            {
                dtpNacimiento.Checked = true;
                dtpNacimiento.Value   = u.FechaNacimiento.Value;
            }
            else dtpNacimiento.Checked = false;

            cmbRol.SelectedIndex = -1;
            for (int i = 0; i < cmbRol.Items.Count; i++)
                if (cmbRol.Items[i] is RolItem ri &&
                    string.Equals(ri.Value, u.Perfil, StringComparison.OrdinalIgnoreCase))
                { cmbRol.SelectedIndex = i; break; }

            HabilitarEdicion(true);
            _fotoAlSeleccionar = FotoEdicion();
        }

        private void LimpiarEdicion()
        {
            _idSeleccionado = 0;
            _modoAlta = false;
            txtNombre.Text = txtApellido.Text = txtUsername.Text = txtEmail.Text = "";
            dtpNacimiento.Checked = false;
            cmbRol.SelectedIndex = -1;
            HabilitarEdicion(false);
            btnGuardar.Text = Tr("btn.adminusr.guardar", "Guardar cambios");
        }

        private void HabilitarEdicion(bool on)
        {
            txtNombre.Enabled = txtApellido.Enabled = txtUsername.Enabled = on;
            txtEmail.Enabled  = dtpNacimiento.Enabled = cmbRol.Enabled = on;
            btnGuardar.Enabled = btnCambiarRol.Enabled = btnHistorial.Enabled = on;
        }

        private void TxtBuscar_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; CargarDatos(txtBuscar.Text); }
        }

        private void BtnBuscar_Click(object sender, EventArgs e) => CargarDatos(txtBuscar.Text);

        private void BtnVerTodos_Click(object sender, EventArgs e) { txtBuscar.Clear(); CargarDatos(); }

        private void BtnNuevo_Click(object sender, EventArgs e) => ModoAlta();

        private void BtnGuardar_Click(object sender, EventArgs e) => Guardar();

        private void BtnCambiarRol_Click(object sender, EventArgs e) => CambiarRol();

        private void BtnHistorial_Click(object sender, EventArgs e) => VerHistorial();

        private void ModoAlta()
        {
            dgvDatos.ClearSelection();
            _modoAlta = true;
            _idSeleccionado = 0;
            txtNombre.Text = txtApellido.Text = txtUsername.Text = txtEmail.Text = "";
            dtpNacimiento.Checked = false;
            cmbRol.SelectedIndex = -1;
            HabilitarEdicion(true);
            btnCambiarRol.Enabled = false;
            btnHistorial.Enabled  = false;
            btnGuardar.Text = Tr("btn.adminusr.crear", "Crear usuario");
            lblMensaje.ForeColor = Color.DimGray;
            lblMensaje.Text = Tr("msg.adminusr.modoalta", "Cargue los datos del nuevo usuario y presione Crear.");
            txtNombre.Focus();
        }

        private void Guardar()
        {
            if (_modoAlta) { Alta(); return; }
            if (_idSeleccionado == 0) return;

            var actual = _usuarios.Find(x => x.Id == _idSeleccionado);
            string rolSel = (cmbRol.SelectedItem as RolItem)?.Value;
            bool rolDistinto = RolDistinto(rolSel, actual?.Perfil);
            bool rolConfirmado = rolDistinto && ConfirmarSiNo(Tr("conf.adminusr.cambiarrol",
                    "¿Cambiar el rol de '{0}' a '{1}'?\n\nSus permisos cambian en el próximo ingreso.",
                    new object[] { txtUsername.Text.Trim(), cmbRol.SelectedItem?.ToString() }),
                    Tr("conf.adminusr.cambiarrol.titulo", "Cambiar rol"), porDefectoNo: true);
            bool datosGuardados = false;
            try
            {
                DateTime? fnac = dtpNacimiento.Checked ? (DateTime?)dtpNacimiento.Value.Date : null;

                try
                {
                    usuarioBLL.Modificar(this.Text, _idSeleccionado,
                        txtNombre.Text, txtApellido.Text, txtUsername.Text, fnac, txtEmail.Text);
                    datosGuardados = true;
                }
                catch (BE.AppException ex) when (ex.Clave == "err.bll.usuario.sin_cambios") { }

                if (DebeCambiarRol(rolDistinto, rolConfirmado))
                {
                    usuarioBLL.CambiarRol(this.Text, _idSeleccionado, rolSel);
                    GUI.Menu.RefrescarSeguridadAbierta();
                }

                var resultado = ResolverGuardado(datosGuardados, rolDistinto, rolConfirmado);
                string texto = Tr(resultado.Clave, resultado.TextoEs);
                if (resultado.EsError) MostrarError(texto);
                else MostrarOk(texto);

                if (resultado.Recargar)
                {
                    int editado = _idSeleccionado;
                    CargarDatos(txtBuscar.Text, u => u.Id == editado);
                }
            }
            catch (Exception ex)
            {
                if (datosGuardados)
                {
                    int editado = _idSeleccionado;
                    CargarDatos(txtBuscar.Text, u => u.Id == editado);
                    MostrarError(string.Format(Tr("err.adminusr.guardadoparcial",
                        "Se guardaron los datos del usuario, pero no se pudo cambiar el rol: {0}"),
                        MensajeDeError(ex)));
                }
                else MostrarError(ex);
            }
        }

        internal static bool RolDistinto(string rolSeleccionado, string rolActual)
            => !string.IsNullOrWhiteSpace(rolSeleccionado) && rolActual != null
               && !string.Equals(rolSeleccionado, rolActual, StringComparison.OrdinalIgnoreCase);

        internal static bool DebeCambiarRol(bool rolDistinto, bool rolConfirmado)
            => rolDistinto && rolConfirmado;

        internal static (string Clave, string TextoEs, bool EsError, bool Recargar) ResolverGuardado(
            bool datosGuardados, bool rolDistinto, bool rolConfirmado)
        {
            if (rolDistinto && !rolConfirmado)
                return datosGuardados
                    ? ("msg.adminusr.guardado_rolnocambiado",
                       "Datos del usuario actualizados. El rol no se cambió porque no se confirmó el cambio.",
                       false, true)
                    : ("msg.adminusr.rolnocambiado",
                       "No se guardaron cambios: el rol no se cambió porque no se confirmó el cambio.",
                       true, true);

            if (datosGuardados || DebeCambiarRol(rolDistinto, rolConfirmado))
                return ("msg.adminusr.guardado", "Datos del usuario actualizados correctamente.", false, true);

            return ("err.bll.usuario.sin_cambios", "No hay cambios para guardar.", true, false);
        }

        private void Alta()
        {
            string rol = (cmbRol.SelectedItem as RolItem)?.Value;
            if (string.IsNullOrWhiteSpace(rol))
            { MostrarError(Tr("err.adminusr.rol_vacio", "Seleccione un rol.")); return; }
            try
            {
                DateTime? fnac = dtpNacimiento.Checked ? (DateTime?)dtpNacimiento.Value.Date : null;
                string ruta = usuarioBLL.Alta(this.Text, txtUsername.Text, rol,
                    txtNombre.Text, txtApellido.Text, fnac, txtEmail.Text);
                string creado = txtUsername.Text.Trim();
                _modoAlta = false;
                btnGuardar.Text = Tr("btn.adminusr.guardar", "Guardar cambios");
                CargarDatos(null, u => string.Equals(u.Username, creado, StringComparison.OrdinalIgnoreCase));
                MostrarOk(string.Format(
                    Tr("msg.adminusr.creado", "Usuario '{0}' creado. Credenciales en: {1}"), creado, ruta));
            }
            catch (Exception ex) { MostrarError(ex); }
        }

        private void CambiarRol()
        {
            if (_idSeleccionado == 0) return;
            string rol = (cmbRol.SelectedItem as RolItem)?.Value;
            if (string.IsNullOrWhiteSpace(rol))
            { MostrarError(Tr("err.adminusr.rol_vacio", "Seleccione un rol.")); return; }
            if (!ConfirmarSiNo(Tr("conf.adminusr.cambiarrol",
                    "¿Cambiar el rol de '{0}' a '{1}'?\n\nSus permisos cambian en el próximo ingreso.",
                    new object[] { txtUsername.Text.Trim(), cmbRol.SelectedItem?.ToString() }),
                    Tr("conf.adminusr.cambiarrol.titulo", "Cambiar rol"), porDefectoNo: true))
                return;
            try
            {
                usuarioBLL.CambiarRol(this.Text, _idSeleccionado, rol);
                GUI.Menu.RefrescarSeguridadAbierta();
                MostrarOk(Tr("msg.adminusr.rolcambiado", "Rol del usuario actualizado correctamente."));
                int editado = _idSeleccionado;
                CargarDatos(txtBuscar.Text, u => u.Id == editado);
            }
            catch (Exception ex) { MostrarError(ex); }
        }

        private void VerHistorial()
        {
            if (_idSeleccionado == 0) return;
            int id = _idSeleccionado;
            try
            {
                using (var historial = new VersionHistorialForm(id))
                    historial.ShowDialog(this);
            }
            catch (Exception ex) { MostrarError(ex); }
            CargarDatos(txtBuscar.Text, u => u.Id == id);
            CargarUsuarios();
        }

        private class RolItem
        {
            public string Value { get; }
            public string Label { get; }
            public RolItem(string value, string label) { Value = value; Label = label; }
            public override string ToString() => Label;
        }
    }
}
