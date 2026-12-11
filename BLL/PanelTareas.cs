using System;
using System.Collections.Generic;
using System.Linq;

namespace BLL
{
    public class PanelTareas
    {
        private readonly Interfaces.IPedidoService _pedido;
        private readonly Func<int> _contarContrataciones;

        public PanelTareas() : this(new Pedido(), () => new Contratacion().ContarPendientesDePago()) { }

        public PanelTareas(Interfaces.IPedidoService pedido, Func<int> contarContrataciones)
        {
            _pedido = pedido ?? throw new ArgumentNullException(nameof(pedido));
            _contarContrataciones = contarContrataciones ?? (() => 0);
        }

        public BE.TableroVendedor ObtenerTareasVendedor()
        {
            var pedidos = _pedido.ObtenerTodos();
            List<BE.Pedido> En(BE.EstadoPedido e) =>
                pedidos.Where(p => p.Estado == e).OrderBy(p => p.FechaPedido).ToList();

            int contrataciones = 0;
            try { contrataciones = _contarContrataciones(); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning($"[BLL.PanelTareas] Contrataciones: {ex.Message}"); }

            return new BE.TableroVendedor
            {
                EnControlStock       = En(BE.EstadoPedido.EnControlStock),
                ConFaltantes         = En(BE.EstadoPedido.ConFaltantes),
                Separados            = En(BE.EstadoPedido.Separado),
                ContratacionesEnCaja = contrataciones
            };
        }

        public int ContarPedidosAControlar() => _pedido.ObtenerColaControlStock().Count;

        public BE.TableroLogistica ObtenerTableroLogistica() => ClasificarLogistica(_pedido.ObtenerTodos());

        public static BE.TableroLogistica ClasificarLogistica(IEnumerable<BE.Pedido> pedidos)
        {
            var lista = (pedidos ?? Enumerable.Empty<BE.Pedido>()).Where(p => p != null).ToList();
            List<BE.Pedido> En(BE.EstadoPedido e) =>
                lista.Where(p => p.Estado == e).OrderBy(p => p.FechaPedido).ToList();

            return new BE.TableroLogistica
            {
                Pendientes  = En(BE.EstadoPedido.Pendiente),
                Despachados = En(BE.EstadoPedido.Despachado),
                Entregados  = En(BE.EstadoPedido.Entregado)
            };
        }

        public static int ContarSuscripcionesAGestionar(IEnumerable<BE.Cliente> clientes) =>
            (clientes ?? Enumerable.Empty<BE.Cliente>()).Count(c => c != null && c.RequiereGestionDeVencimiento());
    }
}
