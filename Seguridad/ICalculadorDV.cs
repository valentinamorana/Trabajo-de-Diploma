using System.Collections.Generic;

namespace Seguridad
{
    public interface ICalculadorDV
    {
        int CalcularDVH(params string[] campos);

        int CalcularDVV(IList<int> dvhValues);
    }
}
