using Seguridad;
using Servicios;
using System;
using System.Collections.Generic;

namespace BLL
{
    public partial class Usuario
    {
        public string Alta(string modulo, string username, string perfil)
        {
            return Alta(modulo, username, perfil, null, null, null, null);
        }

        public string Alta(string modulo, string username, string perfil,
                           string nombre, string apellido, DateTime? fechaNacimiento, string email)
        {
            ValidarEsAdministrador();

            Configuracion.AsegurarIntegridadUsuarios();

            if (string.IsNullOrWhiteSpace(username))
                throw new BE.AppException("err.bll.usuario.username_requerido",
                    "El nombre de usuario es obligatorio.");

            if (username.Trim().Length < 3)
                throw new BE.AppException("err.bll.usuario.username_corto",
                    "El nombre de usuario debe tener al menos 3 caracteres.");

            if (string.IsNullOrWhiteSpace(perfil))
                throw new BE.AppException("err.bll.usuario.perfil_requerido",
                    "El perfil/rol es obligatorio.");

            ValidarDatosAdministrativos(username, email, fechaNacimiento, ObtenerUsernamesExcepto(0));

            perfil = NormalizarPerfil(perfil);

            string contrasena    = GeneradorCredenciales.GenerarContrasena();
            string claveHasheada = Encriptador.Hash(contrasena);
            usuarioDAL.Alta(username.Trim(), claveHasheada, perfil);

            var nuevo = usuarioDAL.ObtenerPorUsername(username.Trim());
            if (nuevo != null)
            {
                bool hayPerfil = !string.IsNullOrWhiteSpace(nombre) || !string.IsNullOrWhiteSpace(apellido)
                                 || !string.IsNullOrWhiteSpace(email) || fechaNacimiento.HasValue;
                if (hayPerfil)
                    usuarioDAL.Modificar(nuevo.Id, Limpiar(nombre), Limpiar(apellido), username.Trim(),
                                         fechaNacimiento, Limpiar(email));

                AsegurarEmpleado(empleadoDAL, nuevo.Id, nombre, apellido, email, perfil);

                try
                {
                    new VersionUsuario().GrabarVersion(nuevo.Id,
                        SessionManager.GetInstance().Usuario.Username,
                        "Alta de usuario (estado administrativo inicial).");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError("[BLL.Usuario.Alta] snapshot base: " + ex.Message);
                }
            }

            string rutaArchivo = GeneradorCredenciales.ExportarCredenciales(username.Trim(), contrasena);

            bitacora.Registrar(modulo,
                BE.ActividadesBitacora.AltaUsuarioPrefijo + "'" + username.Trim() + "' [" + perfil + "]",
                BE.Criticidad.Media);

            return rutaArchivo;
        }

        public void Modificar(string modulo, int idUsuario, string nombre, string apellido,
                              string username, DateTime? fechaNacimiento, string email)
        {
            ValidarEsAdministrador();
            Configuracion.AsegurarIntegridadUsuarios();

            BE.Usuario antes = ObtenerActivoPorId(idUsuario);
            if (antes == null)
                throw new BE.AppException("err.bll.usuario.no_existe",
                    "El usuario a modificar no existe o está archivado.");

            ValidarDatosAdministrativos(username, email, fechaNacimiento, ObtenerUsernamesExcepto(idUsuario));

            string nuevoUsername = username.Trim();
            string nuevoNombre   = Limpiar(nombre);
            string nuevoApellido = Limpiar(apellido);
            string nuevoEmail    = Limpiar(email);

            string detalle = DescribirCambios(antes, nuevoNombre, nuevoApellido, nuevoUsername, fechaNacimiento, nuevoEmail);
            if (detalle == null)
                throw new BE.AppException("err.bll.usuario.sin_cambios",
                    "No hay cambios para guardar.");

            string actor = SessionManager.GetInstance().Usuario.Username;

            var versionBLL = new VersionUsuario();
            if (versionBLL.ObtenerPorUsuario(idUsuario).Count == 0)
                versionBLL.GrabarVersion(idUsuario, actor, "Estado administrativo inicial.");

            usuarioDAL.Modificar(idUsuario, nuevoNombre, nuevoApellido, nuevoUsername, fechaNacimiento, nuevoEmail);

            versionBLL.GrabarVersion(idUsuario, actor, detalle);

            try
            {
                SincronizarEmpleado(empleadoDAL, idUsuario, nuevoNombre, nuevoApellido, nuevoEmail);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("[BLL.Usuario.Modificar] sincronizar empleado: " + ex.Message);
            }

            bitacora.RegistrarSinSesion(
                modulo:     modulo,
                actividad:  BE.ActividadesBitacora.ModificacionDeUsuario,
                criticidad: BE.Criticidad.Media,
                idUsuario:  SessionManager.GetInstance().Usuario.Id,
                detalle:    $"Usuario ID {idUsuario}: {detalle}");
        }

        public void CambiarRol(string modulo, int idUsuario, string nuevoPerfil)
        {
            ValidarEsAdministrador();
            Configuracion.AsegurarIntegridadUsuarios();

            BE.Usuario antes = ObtenerActivoPorId(idUsuario);
            if (antes == null)
                throw new BE.AppException("err.bll.usuario.no_existe",
                    "El usuario a modificar no existe o está archivado.");

            if (string.IsNullOrWhiteSpace(nuevoPerfil))
                throw new BE.AppException("err.bll.usuario.perfil_requerido", "El perfil/rol es obligatorio.");

            string perfilNorm = NormalizarPerfil(nuevoPerfil);

            ValidarPuedeCambiarRol(antes.Perfil, perfilNorm, usuarioDAL.ContarAdministradoresActivos());

            if (string.Equals(antes.Perfil, perfilNorm, StringComparison.OrdinalIgnoreCase))
                throw new BE.AppException("err.bll.usuario.sin_cambios", "No hay cambios para guardar.");

            new VersionUsuario().GrabarVersion(idUsuario,
                SessionManager.GetInstance().Usuario.Username,
                $"Cambio de rol: '{antes.Perfil}' → '{perfilNorm}'.");

            usuarioDAL.CambiarRol(idUsuario, perfilNorm);

            AsegurarEmpleado(empleadoDAL, idUsuario, antes.Nombre, antes.Apellido, antes.Email, perfilNorm);

            bitacora.RegistrarSinSesion(
                modulo:     modulo,
                actividad:  BE.ActividadesBitacora.CambioDeRolDeUsuario,
                criticidad: BE.Criticidad.Alta,
                idUsuario:  SessionManager.GetInstance().Usuario.Id,
                detalle:    $"Usuario ID {idUsuario} ('{antes.Username}'): rol '{antes.Perfil}' → '{perfilNorm}'.");
        }

        internal static bool AsegurarEmpleado(DAL.Interfaces.IEmpleadoDAL empleados, int idUsuario,
                                              string nombre, string apellido, string email, string puesto)
        {
            if (empleados.ObtenerPorUsuario(idUsuario) != null) return false;
            empleados.CrearParaUsuario(idUsuario, nombre, apellido, email, puesto);
            return true;
        }

        internal static bool SincronizarEmpleado(DAL.Interfaces.IEmpleadoDAL empleados, int idUsuario,
                                                 string nombre, string apellido, string email)
        {
            if (string.IsNullOrWhiteSpace(nombre) && string.IsNullOrWhiteSpace(apellido)
                && string.IsNullOrWhiteSpace(email))
                return false;
            return empleados.SincronizarDatosPersonales(idUsuario, nombre, apellido, email) > 0;
        }

        public List<BE.Usuario> Buscar(string filtro)
        {
            var todos = usuarioDAL.ObtenerTodos();
            if (string.IsNullOrWhiteSpace(filtro)) return todos;
            string f = SinTildes(filtro.Trim());
            bool Coincide(string s) => !string.IsNullOrEmpty(s) && SinTildes(s).Contains(f);
            return todos.FindAll(u => Coincide(u.Nombre) || Coincide(u.Apellido)
                                      || Coincide(u.Email) || Coincide(u.Username));
        }

        internal static string SinTildes(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return string.Empty;
            var sb = new System.Text.StringBuilder(texto.Length);
            foreach (char c in texto.Normalize(System.Text.NormalizationForm.FormD))
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            return sb.ToString().Normalize(System.Text.NormalizationForm.FormC).ToLowerInvariant();
        }

        public List<BE.Usuario> ObtenerTodos()
        {
            return usuarioDAL.ObtenerTodos();
        }

        public static void ValidarDatosAdministrativos(string username, string email,
                                                        DateTime? fechaNacimiento, IEnumerable<string> otrosUsernames)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new BE.AppException("err.bll.usuario.username_requerido", "El nombre de usuario es obligatorio.");
            if (username.Trim().Length < 3)
                throw new BE.AppException("err.bll.usuario.username_corto",
                    "El nombre de usuario debe tener al menos 3 caracteres.");
            if (otrosUsernames != null)
                foreach (var u in otrosUsernames)
                    if (string.Equals(u, username.Trim(), StringComparison.OrdinalIgnoreCase))
                        throw new BE.AppException("err.bll.usuario.username_duplicado",
                            "Ya existe un usuario con el nombre '{0}'.", username.Trim());

            if (!string.IsNullOrWhiteSpace(email) && !EsEmailValido(email.Trim()))
                throw new BE.AppException("err.bll.usuario.email_invalido",
                    "El correo electrónico no tiene un formato válido.");

            if (fechaNacimiento.HasValue)
            {
                if (fechaNacimiento.Value.Date > DateTime.Today)
                    throw new BE.AppException("err.bll.usuario.fechanac_futura",
                        "La fecha de nacimiento no puede ser futura.");
                if (fechaNacimiento.Value.Date > DateTime.Today.AddYears(-18))
                    throw new BE.AppException("err.bll.usuario.fechanac_menor",
                        "El usuario debe ser mayor de edad (18 años).");
            }
        }

        public static void ValidarPuedeCambiarRol(string perfilActual, string nuevoPerfil, int adminsActivos)
        {
            if (BE.Roles.EsAdministrador(perfilActual)
                && !BE.Roles.EsAdministrador(nuevoPerfil)
                && adminsActivos <= 1)
                throw new BE.AppException("err.bll.usuario.ultimo_admin_rol",
                    "No se puede quitar el rol de Administrador al último administrador activo. " +
                    "Asigne el rol Administrador a otro usuario antes de cambiar este.");
        }

        private static bool EsEmailValido(string email)
        {
            int at = email.IndexOf('@');
            if (at <= 0 || at != email.LastIndexOf('@') || at == email.Length - 1) return false;
            string dominio = email.Substring(at + 1);
            int punto = dominio.IndexOf('.');
            return punto > 0 && punto < dominio.Length - 1 && !email.Contains(" ");
        }

        private static string DescribirCambios(BE.Usuario antes, string nombre, string apellido,
                                               string username, DateTime? fechaNac, string email)
        {
            var partes = new List<string>();
            void Cmp(string campo, string viejo, string nuevo)
            {
                if (!string.Equals(viejo ?? "", nuevo ?? "", StringComparison.Ordinal))
                    partes.Add($"{campo}: '{viejo ?? ""}' → '{nuevo ?? ""}'");
            }
            Cmp("Usuario",  antes.Username, username);
            Cmp("Nombre",   antes.Nombre,   nombre);
            Cmp("Apellido", antes.Apellido, apellido);
            Cmp("Email",    antes.Email,    email);
            string fechaVieja = antes.FechaNacimiento?.ToString("yyyy-MM-dd") ?? "";
            string fechaNueva = fechaNac?.ToString("yyyy-MM-dd") ?? "";
            if (!string.Equals(fechaVieja, fechaNueva, StringComparison.Ordinal))
                partes.Add($"Fecha nac.: '{fechaVieja}' → '{fechaNueva}'");
            return partes.Count == 0 ? null : string.Join("; ", partes);
        }

        private static string Limpiar(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        private BE.Usuario ObtenerActivoPorId(int idUsuario)
        {
            return usuarioDAL.ObtenerTodos().Find(u => u.Id == idUsuario);
        }

        private List<string> ObtenerUsernamesExcepto(int idExcluir)
        {
            var lista = new List<string>();
            foreach (var u in usuarioDAL.ObtenerTodos())
                if (u.Id != idExcluir) lista.Add(u.Username);
            try
            {
                foreach (var u in usuarioDAL.ObtenerArchivados())
                    if (u.Id != idExcluir) lista.Add(u.Username);
            }
            catch { }
            return lista;
        }

        private static string NormalizarPerfil(string perfil)
        {
            switch (perfil.Trim())
            {
                case "Depósito":               return "Deposito";
                case "Operador Logístico":      return "OperadorLogistico";
                case "Gerente Comercial":       return "GerenteComercial";
                case "Gerente de Inventario":   return "GerenteInventario";
                case "Auditor":                 return "Auditor";
                default:                        return perfil.Trim();
            }
        }
    }
}
