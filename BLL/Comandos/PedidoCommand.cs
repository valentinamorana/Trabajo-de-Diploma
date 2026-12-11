namespace BLL.Comandos
{
    public abstract class PedidoCommand
    {
        protected readonly Interfaces.IPedidoService _receptor;
        protected readonly BE.Pedido _pedido;
        protected readonly string _modulo;

        public PedidoCommand(Interfaces.IPedidoService receptor, BE.Pedido pedido, string modulo)
        {
            _receptor = receptor;
            _pedido = pedido;
            _modulo = modulo;
        }

        public int IdPedido => _pedido.IdPedido;

        public abstract void Ejecutar();

        public virtual bool EsReversible => false;

        public virtual void Deshacer() =>
            throw new BE.AppException("err.bll.comando.no_reversible", "Esta operación sobre el pedido no se puede deshacer.");
    }
}
