using System.Collections.Generic;

namespace BE
{
    public class TableroLogistica
    {
        public List<Pedido> Pendientes  { get; set; } = new List<Pedido>();
        public List<Pedido> Despachados { get; set; } = new List<Pedido>();
        public List<Pedido> Entregados  { get; set; } = new List<Pedido>();

        public int CantidadPendientes  => Pendientes.Count;
        public int CantidadDespachados => Despachados.Count;
        public int CantidadEntregados  => Entregados.Count;
    }
}
