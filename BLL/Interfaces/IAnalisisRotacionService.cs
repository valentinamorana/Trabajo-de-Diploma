using System;
using System.Collections.Generic;

namespace BLL.Interfaces
{
    public interface IAnalisisRotacionService
    {
        List<BE.RotacionPrenda> Detectar(DateTime? desde = null);
    }
}
