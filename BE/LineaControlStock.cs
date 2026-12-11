namespace BE
{
    public class LineaControlStock
    {
        public Prenda Prenda { get; set; }

        public EstadoPrenda EstadoActual { get; set; }

        public bool ReservadaParaOtro { get; set; }

        public bool Confirmada { get; set; }

        public bool Disponible => EstadoActual == EstadoPrenda.Disponible && !ReservadaParaOtro;
    }
}
