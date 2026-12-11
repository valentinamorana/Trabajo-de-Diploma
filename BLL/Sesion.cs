namespace BLL
{
    public static class Sesion
    {
        public static bool Activa => Seguridad.SessionManager.IsLoggedIn;

        public static BE.Usuario Usuario => Activa ? Seguridad.SessionManager.GetInstance().Usuario : null;

        public static string Actor => Usuario?.Username;

        public const string ActorSistema = "sistema";

        public static int? IdUsuario => Usuario?.Id;

        public static bool TienePermiso(string patente) =>
            Activa && (Usuario.EsAdministrador || Seguridad.SessionManager.GetInstance().TienePermiso(patente));

        public static System.Collections.Generic.List<BE.Permiso> RefrescarPermisos()
            => RefrescarPermisos(new Familia());

        internal static System.Collections.Generic.List<BE.Permiso> RefrescarPermisos(Familia resolutor)
        {
            if (!Activa) return null;
            var usuario  = Seguridad.SessionManager.GetInstance().Usuario;
            var permisos = resolutor.ObtenerPermisosEfectivos(usuario.Rol ?? usuario.Perfil)
                           ?? new System.Collections.Generic.List<BE.Permiso>();
            usuario.Permisos = permisos;
            PermisosAccion.LimpiarCacheVigencia();
            return permisos;
        }
    }
}
