using System.Collections.Generic;

namespace DAL.Interfaces
{
    public interface IControlCambiosPrendaDAL
    {
        List<BE.VersionPrenda> ObtenerPorPrenda(int idPrenda);

        BE.VersionPrenda ObtenerPorId(int idPrendaC);

        bool Reactivar(int idPrendaC);
    }
}
