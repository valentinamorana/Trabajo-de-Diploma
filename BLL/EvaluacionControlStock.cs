using System.Collections.Generic;
using System.Linq;

namespace BLL
{
    public static class EvaluacionControlStock
    {
        public static BE.EvaluacionControlStock Evaluar(List<BE.LineaControlStock> lineas, BE.Pedido pedido)
        {
            var resultado = new BE.EvaluacionControlStock();
            if (pedido == null || pedido.Estado != BE.EstadoPedido.EnControlStock)
                return resultado;

            bool disponible = lineas != null && lineas.Count > 0 && lineas.All(l => l != null && l.Disponible);

            resultado.SeleccionDisponible    = disponible;
            resultado.PuedeInformarFaltantes = !disponible;
            resultado.PuedeConfirmar         = disponible && !pedido.TodasConfirmadas;
            resultado.PuedeSeparar           = disponible && pedido.TodasConfirmadas;
            return resultado;
        }
    }
}
