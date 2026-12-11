using System.Collections.Generic;

namespace DAL.Interfaces
{
    public interface IControlMapeadoDAL
    {
        List<BE.ControlMapeado> ObtenerTodos();

        List<BE.ControlMapeado> ObtenerPorPermiso(int idPermiso);
    }
}
