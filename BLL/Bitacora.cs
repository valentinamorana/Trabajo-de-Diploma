using System;
using System.Data;

namespace BLL
{
    public class Bitacora : Interfaces.IBitacoraService
    {
        private readonly Servicios.Bitacora        srvSistema = new Servicios.Bitacora();
        private readonly Servicios.BitacoraNegocio srvNegocio = new Servicios.BitacoraNegocio();

        public void RegistrarSinSesion(string modulo, string actividad, BE.Criticidad criticidad,
                                        int? idUsuario = null, string detalle = null)
            => Servicios.FabricaBitacora.CrearSistema().RegistrarSinSesion(modulo, actividad, criticidad, idUsuario, detalle);

        public DataTable ObtenerTodosSistema()
        {
            ExigirVerSistema();
            return srvSistema.ObtenerTodos();
        }

        public DataTable ObtenerUltimosNDiasSistema(int dias)
        {
            ExigirVerSistema();
            return srvSistema.ObtenerUltimosNDias(dias);
        }

        public DataTable BuscarPorFiltrosSistema(
            DateTime? desde, DateTime? hasta,
            int idUsuario, string actividad, int criticidad)
        {
            ExigirVerSistema();
            return srvSistema.BuscarPorFiltros(desde, hasta, idUsuario, actividad, criticidad);
        }

        public DataTable ObtenerTodosNegocio()
            => srvNegocio.ObtenerTodos();

        public DataTable BuscarPorFiltrosNegocio(
            DateTime? desde, DateTime? hasta,
            string tipo, int? idCliente, int? idPedido)
            => srvNegocio.BuscarPorFiltros(desde, hasta, tipo, idCliente, idPedido);

        public bool UsuarioPuedeVerSistema()
        {
            if (!Seguridad.SessionManager.IsLoggedIn) return false;
            var sm = Seguridad.SessionManager.GetInstance();
            if (sm.Usuario == null) return false;
            return sm.Usuario.EsAdministrador || sm.TienePermiso(BE.Patentes.Auditoria);
        }

        private void ExigirVerSistema()
        {
            if (!Seguridad.SessionManager.IsLoggedIn)
                throw new BE.AppException("err.bll.sesion_expirada",
                    "La sesión expiró. Vuelva a iniciar sesión.");
            if (!UsuarioPuedeVerSistema())
                throw new BE.AppException("err.bll.bitacora.sin_permiso_sistema",
                    "No tiene permiso para consultar la bitácora del sistema.");
            BLLHelper.ExigirVigente();
        }
    }
}
