using System.Collections.Generic;

namespace BLL.Interfaces
{
    public interface IAnalisisMantenimientoService
    {
        List<BE.TiempoMantenimientoPrenda> Detectar();
    }
}
