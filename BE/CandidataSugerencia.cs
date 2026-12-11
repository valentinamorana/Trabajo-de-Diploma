namespace BE
{
    public class CandidataSugerencia
    {
        public OrigenMetrica Origen { get; set; }

        public int IdPlan { get; set; }
        public string NombrePlan { get; set; }

        public string Motivo { get; set; }

        public string ClaveMotivo { get; set; }
        public object[] ArgsMotivo { get; set; }

        public TipoDescuento TipoSugerido { get; set; }

        public int ClientesEnRiesgo { get; set; }
        public decimal IngresoMensualEnRiesgo { get; set; }

        public decimal TasaRetencion { get; set; } = SugerenciaPromocion.TasaRetencionPorDefecto;

        public decimal BeneficioEstimado => SugerenciaPromocion.CalcularBeneficio(IngresoMensualEnRiesgo, TasaRetencion);
    }
}
