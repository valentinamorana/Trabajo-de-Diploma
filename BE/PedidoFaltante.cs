using System.Collections.Generic;

namespace BE
{
    public class PedidoFaltante
    {
        public int IdPedido { get; set; }

        public Prenda Prenda { get; set; }

        public EstadoPrenda EstadoAlRevisar { get; set; }

        public bool ReservadaParaOtro { get; set; }

        public List<Prenda> Alternativas { get; set; } = new List<Prenda>();
    }
}
