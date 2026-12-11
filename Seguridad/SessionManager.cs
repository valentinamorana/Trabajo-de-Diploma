using System;
using BE;

namespace Seguridad
{
    public sealed class SessionManager
    {
        private static readonly object _lock    = new object();
        private static volatile SessionManager _session;

        public Usuario Usuario    { get; private set; }

        public DateTime FechaInicio { get; private set; }

        public static SessionManager GetInstance()
        {
            if (_session == null)
                throw new BE.SesionException("err.seg.sesion_no_iniciada",
                    "La sesión no está iniciada. Inicie sesión primero.");

            return _session;
        }

        public static bool IsLoggedIn => _session != null;

        public bool TienePermiso(string nombreMenu)
        {
            var u = this.Usuario;
            if (u == null) return false;
            if (u.EsAdministrador) return true;
            return u.Permisos != null &&
                   u.Permisos.Exists(p => string.Equals(p.NombreMenu, nombreMenu, StringComparison.OrdinalIgnoreCase));
        }

        public static void Login(Usuario usuario)
        {
            lock (_lock)
            {
                if (_session == null)
                {
                    _session             = new SessionManager();
                    _session.Usuario     = usuario;
                    _session.FechaInicio = DateTime.Now;
                }
                else
                {
                    throw new BE.SesionException("err.seg.sesion_ya_iniciada",
                        "Ya hay una sesión iniciada. Cierre la sesión actual antes de iniciar otra.");
                }
            }
        }

        public static void Logout()
        {
            lock (_lock) { _session = null; }
        }

        private SessionManager() { }
    }
}
