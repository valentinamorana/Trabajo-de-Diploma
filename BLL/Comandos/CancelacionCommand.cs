namespace BLL.Comandos
{
    public sealed class CancelacionCommand : PedidoCommand
    {
        private readonly string _motivo;

        public CancelacionCommand(Interfaces.IPedidoService receptor, BE.Pedido pedido, string modulo, string motivo)
            : base(receptor, pedido, modulo)
        {
            _motivo = motivo;
        }

        public override void Ejecutar() => _receptor.Cancelar(_modulo, _pedido, _motivo);

        public override bool EsReversible => true;

        public override void Deshacer() =>
            _receptor.DesCancelar(_modulo, _receptor.ObtenerPorId(_pedido.IdPedido) ?? _pedido);
    }
}
