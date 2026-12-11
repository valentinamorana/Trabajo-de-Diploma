using System.Collections.Generic;

namespace BE
{
    public class TableroVendedor
    {
        public List<Pedido> EnControlStock { get; set; } = new List<Pedido>();
        public List<Pedido> ConFaltantes   { get; set; } = new List<Pedido>();
        public List<Pedido> Separados      { get; set; } = new List<Pedido>();
        public int ContratacionesEnCaja    { get; set; }

        public int PedidosParaAtender => ConFaltantes.Count + Separados.Count;
    }
}
