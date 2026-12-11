using System.Collections.Generic;

namespace BLL.Interfaces
{
    public interface IAnalisisAbandonoService
    {
        void CambiarEstrategia(Estrategias.EstrategiaRiesgo estrategia);

        List<BE.ClienteEnRiesgo> Detectar();
    }
}
