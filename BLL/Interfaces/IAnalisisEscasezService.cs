using System.Collections.Generic;

namespace BLL.Interfaces
{
    public interface IAnalisisEscasezService
    {
        List<BE.EscasezStock> Detectar(int umbralMinimo);
    }
}
