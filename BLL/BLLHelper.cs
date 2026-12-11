namespace BLL
{
    internal static class BLLHelper
    {
        internal static void ValidarPermiso(string nombrePatente)
        {
            if (!Seguridad.SessionManager.IsLoggedIn)
                throw new BE.AppException("err.bll.sesion_expirada",
                    "La sesión expiró. Vuelva a iniciar sesión.");
            if (!Seguridad.SessionManager.GetInstance().TienePermiso(nombrePatente))
                throw new BE.AppException("err.bll.sin_permiso",
                    "No tiene permiso para ejecutar esta operación ('{0}').", nombrePatente);
            ExigirVigente();
        }

        internal static void ExigirVigente()
        {
            if (Configuracion.IntegridadComprometida) return;
            var sm = Seguridad.SessionManager.GetInstance();
            PermisosAccion.ExigirUsuarioVigente(sm.Usuario, sm);
        }

        internal static void ExigirAdministrador(string claveSinPermiso, string mensajeSinPermiso)
        {
            if (!Seguridad.SessionManager.IsLoggedIn)
                throw new BE.AppException("err.bll.sesion_expirada",
                    "La sesión expiró. Vuelva a iniciar sesión.");
            if (!Seguridad.SessionManager.GetInstance().Usuario.EsAdministrador)
                throw new BE.AppException(claveSinPermiso, mensajeSinPermiso);
            ExigirVigente();
        }

        internal static int ResolverEmpleadoActivo(DAL.Interfaces.IEmpleadoDAL dalEmpleado)
        {
            if (!Seguridad.SessionManager.IsLoggedIn)
                throw new BE.AppException("err.bll.sesion_expirada",
                    "La sesión expiró. Vuelva a iniciar sesión.");

            var usuario  = Seguridad.SessionManager.GetInstance().Usuario;
            var empleado = dalEmpleado.ObtenerPorUsuario(usuario.Id);
            if (empleado == null)
                throw new BE.AppException("err.bll.empleado_sin_vinculo",
                    "El usuario '{0}' no tiene un Empleado vinculado. " +
                    "Pídale al Administrador que configure el vínculo.",
                    usuario.Username);
            return empleado.IdEmpleado;
        }

        internal static int ResolverUsuarioActivo()
        {
            if (!Seguridad.SessionManager.IsLoggedIn)
                throw new BE.AppException("err.bll.sesion_expirada",
                    "La sesión expiró. Vuelva a iniciar sesión.");
            return Seguridad.SessionManager.GetInstance().Usuario.Id;
        }

        internal static void ExigirGestionUsuarios()
        {
            if (!Seguridad.SessionManager.IsLoggedIn)
                throw new BE.AppException("err.bll.sesion_expirada",
                    "La sesión expiró. Vuelva a iniciar sesión.");
            var u = Seguridad.SessionManager.GetInstance().Usuario;
            bool tieneGestion = u.EsAdministrador
                                || (u.Permisos != null && u.Permisos.Exists(p => p.NombreMenu == "mnuUsuarios"));
            if (!tieneGestion)
                throw new BE.AppException("err.bll.familia.sin_permiso",
                    "No tiene permiso para gestionar usuarios y permisos.");
            ExigirVigente();
        }
    }
}
