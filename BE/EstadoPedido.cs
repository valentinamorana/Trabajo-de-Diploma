namespace BE
{
    public enum EstadoPedido
    {
        Pendiente = 0,
        Despachado = 1,
        Entregado = 2,
        Cancelado = 3,

        EnControlStock = 4,

        ConFaltantes = 5,

        Separado = 6,

        Desistido = 7
    }
}
