using System.Collections.Generic;

namespace BLL.Interfaces
{
    public interface ISugerenciaPromocionService
    {
        List<BE.SugerenciaPromocion> ObtenerPendientes();
        List<BE.SugerenciaPromocion> ObtenerTodas();
        BE.SugerenciaPromocion ObtenerPorId(int idSugerencia);

        int RegistrarSugerencia(string modulo, BE.OrigenMetrica origen, int idPlan,
                                string motivo, BE.TipoDescuento tipoSugerido, decimal ingresoMensualEnRiesgo,
                                decimal tasaRetencion);

        void DescartarSugerencia(string modulo, int idSugerencia, string motivo);
    }
}
