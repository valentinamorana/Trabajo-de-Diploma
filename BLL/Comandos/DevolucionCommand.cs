namespace BLL.Comandos
{
    public sealed class DevolucionCommand : PedidoCommand
    {
        public DevolucionCommand(Interfaces.IPedidoService receptor, BE.Pedido pedido, string modulo)
            : base(receptor, pedido, modulo)
        {
        }

        public int PrendasDevueltas { get; private set; }

        public override void Ejecutar() => PrendasDevueltas = _receptor.RegistrarDevolucion(_modulo, _pedido);
    }
}
