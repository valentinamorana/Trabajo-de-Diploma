namespace BE.Estados
{
    public sealed class EstadoDisponible : Estado
    {
        public override bool EsTransicionValida(EstadoPrenda destino) =>
            destino == EstadoPrenda.Disponible ||
            destino == EstadoPrenda.EnLimpieza ||
            destino == EstadoPrenda.Baja;
    }
}
