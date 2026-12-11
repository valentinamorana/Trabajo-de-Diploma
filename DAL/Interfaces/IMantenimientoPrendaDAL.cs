using System.Collections.Generic;

namespace DAL.Interfaces
{
    public interface IMantenimientoPrendaDAL
    {
        List<BE.MantenimientoPrenda> ObtenerPorPrenda(int idPrenda);
        List<BE.MantenimientoPrenda> ObtenerTodos();
        BE.MantenimientoPrenda ObtenerPorId(int id);
    }
}
