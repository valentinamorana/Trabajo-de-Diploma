using System.Collections.Generic;

namespace BLL.Comandos
{
    public sealed class InvocadorPedido
    {
        private readonly List<PedidoCommand> _ordenes = new List<PedidoCommand>();
        private readonly List<PedidoCommand> _historial = new List<PedidoCommand>();

        public void TomarOrden(PedidoCommand cmd) => _ordenes.Add(cmd);

        public void ProcesarOrdenes()
        {
            try
            {
                foreach (var orden in _ordenes)
                {
                    orden.Ejecutar();
                    _historial.Add(orden);
                }
            }
            finally { _ordenes.Clear(); }
        }

        public bool PuedeDeshacer(int idPedido)
        {
            var ultima = _historial.FindLast(o => o.IdPedido == idPedido);
            return ultima != null && ultima.EsReversible;
        }

        public void DeshacerUltima(int idPedido)
        {
            var ultima = _historial.FindLast(o => o.IdPedido == idPedido);
            if (ultima == null || !ultima.EsReversible)
                throw new BE.AppException("err.bll.comando.no_reversible", "Esta operación sobre el pedido no se puede deshacer.");
            ultima.Deshacer();
            _historial.Remove(ultima);
        }
    }
}
