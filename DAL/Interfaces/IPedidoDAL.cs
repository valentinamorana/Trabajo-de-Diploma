using System;
using System.Collections.Generic;

namespace DAL.Interfaces
{
    public interface IPedidoDAL
    {
        List<BE.Pedido> ObtenerTodos();
        List<BE.Pedido> ObtenerPendientes();
        List<BE.Pedido> ObtenerPorEstado(BE.EstadoPedido estado);
        Dictionary<int, DateTime> ObtenerFechaUltimoPedidoPorCliente();
        List<BE.DesempenoVendedor> ObtenerEstadisticasPorEmpleado();
        Dictionary<int, int> ObtenerCantidadPedidosPorPrenda(DateTime? desde = null);
        List<BE.Prenda> ObtenerPrendasHistoricasPorCliente(int idCliente);
        BE.Pedido ObtenerPorId(int idPedido);
        bool TienePedidoActivo(int idCliente);

        int AltaSinReserva(BE.Pedido pedido, List<BE.PedidoHistorial> historial = null);
        void ReemplazarSeleccion(int idPedido, List<BE.Prenda> prendas, List<BE.PedidoHistorial> historial = null);
        void RegistrarFaltantes(int idPedido, int idEmpleadoControl, List<BE.PedidoFaltante> faltantes,
                                List<BE.PedidoHistorial> historial = null);
        void ConfirmarPrendas(int idPedido, int idEmpleadoControl, List<BE.PedidoHistorial> historial = null);
        void SepararPrendas(int idPedido, int idCliente, List<BE.PedidoHistorial> historial = null);
        void Formalizar(int idPedido, List<BE.PedidoHistorial> historial = null);
        void RegistrarDesistimiento(int idPedido, string motivo, BE.EtapaDesistimiento etapa,
                                    List<BE.Prenda> seleccionAjustada = null, List<BE.PedidoHistorial> historial = null);
        List<BE.PedidoFaltante> ObtenerFaltantes(int idPedido);

        void Despachar(int idPedido, List<BE.PedidoHistorial> historial = null);
        void MarcarEntregado(int idPedido, List<BE.PedidoHistorial> historial = null);
        int RegistrarDevolucion(int idPedido, int idCliente, string actor,
                                Func<int, List<BE.PedidoHistorial>> historial = null);
        void RestaurarOperacionAtomica(int idPedido, int idOperacion, BE.EstadoPedido estadoEsperado,
                                       IList<(string Campo, string ValorAnterior)> campos,
                                       List<BE.PedidoHistorial> historial = null);
        void Cancelar(int idPedido, int idCliente, BE.EstadoPedido estadoEsperado, string motivo,
                      List<BE.PedidoHistorial> historial = null);
        bool DesCancelar(int idPedido, int idCliente, List<BE.PedidoHistorial> historial = null);
        List<BE.FilaDV> ObtenerFilasDV();
        void RecalcularDV();
    }
}
