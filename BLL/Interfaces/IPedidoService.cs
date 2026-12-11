using System;
using System.Collections.Generic;
using System.Data;

namespace BLL.Interfaces
{
    public interface IPedidoService
    {
        List<BE.Pedido> ObtenerTodos();

        List<BE.Pedido> ObtenerPendientes();

        BE.Pedido ObtenerPorId(int id);

        BE.Cliente VerificarVigencia(int idCliente);

        void RevisarPedidoActivo(BE.Cliente cliente);

        BE.Cliente ValidarPuedeArmarPedido(int idCliente);

        BE.PlanSuscripcion ComprobarCupo(BE.Cliente cliente, int cantidadPrendas);

        int EnviarAControlStock(string modulo, int idCliente, List<BE.Prenda> prendas);

        int AsentarDesistimiento(string modulo, int idCliente, List<BE.Prenda> prendas, string motivo);

        void AsentarDesistimiento(string modulo, BE.Pedido pedido, string motivo, BE.EtapaDesistimiento etapa,
                                  List<BE.Prenda> seleccionAjustada = null);

        void AjustarSeleccion(string modulo, BE.Pedido pedido, List<BE.Prenda> prendas);

        List<BE.LineaControlStock> RevisarStock(BE.Pedido pedido);

        List<BE.PedidoFaltante> InformarFaltantes(string modulo, BE.Pedido pedido);

        void ConfirmarPrendasDisponibles(string modulo, BE.Pedido pedido);

        void SepararPrendas(string modulo, BE.Pedido pedido);

        void FormalizarPedido(string modulo, BE.Pedido pedido);

        BE.Pedido PrepararConfirmacion(string modulo, int idPedido);

        List<BE.Pedido> ObtenerColaControlStock();

        List<BE.PedidoFaltante> ObtenerInformeFaltantes(int idPedido);

        void Despachar(string modulo, BE.Pedido pedido);

        void MarcarEntregado(string modulo, BE.Pedido pedido);

        int RegistrarDevolucion(string modulo, BE.Pedido pedido);

        void Cancelar(string modulo, BE.Pedido pedido, string motivo);

        void DesCancelar(string modulo, BE.Pedido pedido);

        System.Data.DataTable ObtenerHistorial(int idPedido, string accion = null,
                                               System.DateTime? desde = null,
                                               System.DateTime? hasta = null);

        void RestaurarOperacion(string modulo, int idPedido, int idOperacion);

        BE.NivelUrgencia CalcularNivelUrgencia(BE.Pedido pedido);
    }
}
