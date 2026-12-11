using System.Collections.Generic;

namespace BLL.Interfaces
{
    public interface IRecomendacionPrendasService
    {
        List<BE.PrendaRecomendada> Recomendar(int idCliente);
    }
}
