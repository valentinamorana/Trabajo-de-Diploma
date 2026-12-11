namespace BE
{
    public enum VeredictoPromocion
    {
        SinDatos = 0,
        Mantener = 1,
        Extender = 2,
        DarDeBaja = 3
    }

    public class MedicionPromocion
    {
        public ResultadoPromocion Resultado { get; set; }
        public Promocion Promocion { get; set; }
        public decimal PrecioPlan { get; set; }
        public decimal TotalDescontado { get; set; }
        public int Cobros { get; set; }
        public decimal? BeneficioEstimado { get; set; }
        public decimal? RetenidosAtribuibles { get; set; }
        public decimal? BeneficioReal { get; set; }
        public decimal? RoiReal { get; set; }
        public decimal? RoiEstimado { get; set; }
        public VeredictoPromocion Veredicto { get; set; }
        public TextoTraducible Explicacion { get; set; }

        public int IdPromocion => Resultado?.IdPromocion ?? Promocion?.IdPromocion ?? 0;
        public string Nombre => Resultado?.Nombre ?? Promocion?.Nombre;
    }
}
