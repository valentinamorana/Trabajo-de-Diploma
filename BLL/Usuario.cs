using Seguridad;
using Servicios;

namespace BLL
{
    public partial class Usuario
    {
        private readonly DAL.Interfaces.IUsuarioDAL usuarioDAL;
        private DAL.Interfaces.IEmpleadoDAL _empleadoDALLazy;
        private DAL.Interfaces.IEmpleadoDAL empleadoDAL => _empleadoDALLazy ?? (_empleadoDALLazy = new DAL.Empleado());
        private BLL.Familia _perfilesLazy;
        private BLL.Familia perfilesBLL => _perfilesLazy ?? (_perfilesLazy = new BLL.Familia());
        private Servicios.IRegistroBitacora _bitacoraLazy;
        private Servicios.IRegistroBitacora bitacora => _bitacoraLazy ?? (_bitacoraLazy = Servicios.FabricaBitacora.CrearSistema());

        public Usuario() : this(new DAL.Usuario()) { }
        public Usuario(DAL.Interfaces.IUsuarioDAL usuarioDAL)
        {
            this.usuarioDAL = usuarioDAL;
        }

        internal Usuario(DAL.Interfaces.IUsuarioDAL usuarioDAL, BLL.Familia perfiles) : this(usuarioDAL)
        {
            _perfilesLazy = perfiles;
        }

        internal Usuario(DAL.Interfaces.IUsuarioDAL usuarioDAL, DAL.Interfaces.IEmpleadoDAL empleados) : this(usuarioDAL)
        {
            _empleadoDALLazy = empleados;
        }

        private static void ValidarEsAdministrador()
        {
            BLLHelper.ExigirAdministrador("err.bll.usuario.sin_permiso",
                "Solo un Administrador puede gestionar usuarios.");
        }
    }
}
