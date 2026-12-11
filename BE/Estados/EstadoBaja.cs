namespace BE.Estados
{
    public sealed class EstadoBaja : Estado
    {
        public override bool EsTransicionValida(EstadoPrenda destino) => destino == EstadoPrenda.Baja;
    }
}
