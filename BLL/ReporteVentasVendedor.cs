using System.Collections.Generic;

namespace BLL
{
    public class ReporteVentasVendedor : Interfaces.IReporteVentasVendedorService
    {
        private readonly DAL.Interfaces.IPedidoDAL dalPedido;

        public ReporteVentasVendedor() : this(new DAL.Pedido()) { }

        public ReporteVentasVendedor(DAL.Interfaces.IPedidoDAL dalPedido)
        {
            this.dalPedido = dalPedido ?? throw new System.ArgumentNullException(nameof(dalPedido));
        }

        public List<BE.DesempenoVendedor> Obtener() => dalPedido.ObtenerEstadisticasPorEmpleado();
    }
}
