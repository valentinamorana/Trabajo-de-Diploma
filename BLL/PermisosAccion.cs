using System;
using System.Collections.Generic;

namespace BLL
{
    public class UsuarioVigente
    {
        public UsuarioVigente(bool activo, string perfil, string rol = null)
        {
            Activo = activo;
            Perfil = perfil;
            Rol    = rol;
        }

        public bool   Activo { get; }
        public string Perfil { get; }
        public string Rol    { get; }
    }

    public static class PermisosAccion
    {
        public static bool PermiteAccion(bool esAdmin, bool tieneEditar) => esAdmin || tieneEditar;

        private static readonly TimeSpan VigenciaCache = TimeSpan.FromSeconds(60);
        private static readonly object _lockCache = new object();
        private static readonly Dictionary<int, (object Sesion, DateTime Leido, UsuarioVigente Valor)> _cache =
            new Dictionary<int, (object, DateTime, UsuarioVigente)>();

        private static Func<int, UsuarioVigente> _lector = LeerDeBase;

        internal static Func<int, UsuarioVigente> LectorUsuarioVigente
        {
            get => _lector;
            set { _lector = value ?? LeerDeBase; LimpiarCacheVigencia(); }
        }

        public static void LimpiarCacheVigencia()
        {
            lock (_lockCache) _cache.Clear();
        }

        private static UsuarioVigente LeerDeBase(int idUsuario)
        {
            var v = new DAL.Usuario().ObtenerVigencia(idUsuario);
            return v == null ? null : new UsuarioVigente(v.Value.Activo, v.Value.Perfil, v.Value.Rol);
        }

        private static bool MismoTexto(string a, string b) =>
            string.Equals((a ?? "").Trim(), (b ?? "").Trim(), StringComparison.OrdinalIgnoreCase);

        public static void ExigirUsuarioVigente(BE.Usuario usuario, object sesion = null)
        {
            UsuarioVigente vigente;
            var ahora = DateTime.UtcNow;
            lock (_lockCache)
            {
                if (_cache.TryGetValue(usuario.Id, out var c) && ReferenceEquals(c.Sesion, sesion)
                    && ahora - c.Leido < VigenciaCache)
                    vigente = c.Valor;
                else
                    vigente = null;
            }

            if (vigente == null)
            {
                try { vigente = _lector(usuario.Id); }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError("[PermisosAccion] No se pudo revalidar el usuario: " + ex.Message);
                    throw new BE.AppException("err.bll.permisos.no_verificable",
                        "No se pudo verificar su usuario contra la base de datos. La operación no se ejecutó.");
                }
                if (vigente != null)
                    lock (_lockCache) _cache[usuario.Id] = (sesion, ahora, vigente);
            }

            bool mismoRol = vigente != null
                            && MismoTexto(vigente.Perfil, usuario.Perfil)
                            && (vigente.Rol == null || MismoTexto(vigente.Rol, usuario.Rol));
            if (vigente == null || !vigente.Activo || !mismoRol)
                throw new BE.AppException("err.bll.permisos.usuario_no_vigente",
                    "Su usuario fue desactivado o cambió de rol. Cierre la sesión y vuelva a ingresar.");
        }

        public static bool Puede(string patenteEditar)
        {
            if (!Seguridad.SessionManager.IsLoggedIn) return false;
            var sm = Seguridad.SessionManager.GetInstance();
            return PermiteAccion(sm.Usuario.EsAdministrador, sm.TienePermiso(patenteEditar));
        }

        public static void Exigir(string patenteEditar, string patenteVer)
        {
            if (!Seguridad.SessionManager.IsLoggedIn)
                throw new BE.AppException("err.bll.sesion_expirada",
                    "La sesión expiró. Vuelva a iniciar sesión.");

            var sm = Seguridad.SessionManager.GetInstance();
            if (!PermiteAccion(sm.Usuario.EsAdministrador, sm.TienePermiso(patenteEditar)))
                throw new BE.AppException("err.bll.sin_permiso",
                    "No tiene permiso para ejecutar esta operación ('{0}').", patenteEditar);

            ExigirUsuarioVigente(sm.Usuario, sm);
        }
    }
}
