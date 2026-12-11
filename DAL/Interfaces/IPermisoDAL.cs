using System.Collections.Generic;

namespace DAL.Interfaces
{
    public interface IPermisoDAL
    {
        List<BE.Componente> ObtenerArbol();
        List<string>        ObtenerRoles();
        int                 ObtenerIdRol(string rolNombre);
        List<int>           ObtenerIdsHijos(int idPadre);
        void                AgregarRelacion(int idPadre, int idHijo);
        void                QuitarRelacion(int idPadre, int idHijo);
        int                 AltaComponente(string nombre, string nombreMenu, bool esFamilia, bool esRol, string tipoComponente);
        void                ModificarComponente(int idPermiso, string nombre, string nombreMenu);
        void                BajaComponente(int idPermiso);
        int                 ContarUsuariosPorRol(string rol);
        List<string>        ObtenerUsuariosPorRol(string rol);
    }
}
