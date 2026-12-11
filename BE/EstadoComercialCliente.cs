namespace BE
{
    public class EstadoComercialCliente
    {
        public bool PuedeProceder { get; set; }

        public string MotivoBloqueo { get; set; }

        public string NombrePlan      { get; set; }
        public int    StockUtilizado  { get; set; }
        public int    LimitePrendas   { get; set; }
        public string MetodoPago      { get; set; }
        public System.DateTime FechaAlta { get; set; }
        public System.DateTime? FechaVencimiento { get; set; }

        public bool SuperaLimite       { get; set; }
        public int  PrendasDisponibles { get; set; }
        public int  Exceso             { get; set; }

        public bool ExcedeCupo         { get; set; }

        public bool SuscripcionProximaAVencer { get; set; }
        public int? DiasHastaVencimiento      { get; set; }
    }
}
