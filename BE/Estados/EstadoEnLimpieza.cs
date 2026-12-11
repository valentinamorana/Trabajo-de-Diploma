namespace BE.Estados
{
    public sealed class EstadoEnLimpieza : Estado
    {
        public override bool EsTransicionValida(EstadoPrenda destino) =>
            destino == EstadoPrenda.EnLimpieza ||
            destino == EstadoPrenda.Disponible ||
            destino == EstadoPrenda.Baja;
    }
}
