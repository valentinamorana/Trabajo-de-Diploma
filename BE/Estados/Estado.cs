namespace BE.Estados
{
    public abstract class Estado
    {
        public abstract bool EsTransicionValida(EstadoPrenda destino);

        public bool ControlarEstado(Prenda prenda, EstadoPrenda destino)
        {
            if (!EsTransicionValida(destino)) return false;
            prenda.Estado = destino;
            return true;
        }
    }
}
