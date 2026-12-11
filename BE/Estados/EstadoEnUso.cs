namespace BE.Estados
{
    public sealed class EstadoEnUso : Estado
    {
        public override bool EsTransicionValida(EstadoPrenda destino) =>
            destino == EstadoPrenda.EnUso || destino == EstadoPrenda.Baja;
    }
}
