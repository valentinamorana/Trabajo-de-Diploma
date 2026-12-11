using System;

namespace BE
{
    public class SugerenciaPromocion
    {
        public int IdSugerencia { get; set; }
        public int? IdPlan { get; set; }
        public string Motivo { get; set; }
        public TipoDescuento TipoDescuentoSugerido { get; set; }
        public decimal BeneficioEstimado { get; set; }

        public decimal TasaRetencion { get; set; } = TasaRetencionPorDefecto;

        public const decimal TasaRetencionPorDefecto = 30m;

        public decimal? IngresoMensualEnRiesgo { get; set; }

        public static decimal CalcularBeneficio(decimal ingresoMensualEnRiesgo, decimal tasaRetencion) =>
            Math.Round(ingresoMensualEnRiesgo * tasaRetencion / 100m, 2, MidpointRounding.AwayFromZero);

        public decimal IngresoEnRiesgo() =>
            IngresoMensualEnRiesgo ?? (TasaRetencion > 0 ? Math.Round(BeneficioEstimado * 100m / TasaRetencion, 2) : 0m);

        public EstadoSugerencia Estado { get; set; } = EstadoSugerencia.Pendiente;
        public DateTime FechaAlta { get; set; }

        public OrigenMetrica OrigenMetrica { get; set; } = OrigenMetrica.Manual;

        public int? IdUsuarioAlta { get; set; }

        public string MotivoDescarte { get; set; }

        public DateTime? FechaEvaluacion { get; set; }

        public string NombrePlan { get; set; }
        public string NombreUsuarioAlta { get; set; }

        public bool AplicaAPlan() => IdPlan.HasValue;

        public bool PuedeEvaluarse() => Estado == EstadoSugerencia.Pendiente;
        public bool EstaDescartada() => Estado == EstadoSugerencia.Descartada;

        public const decimal DescuentoInicialPorcentaje = 10m;

        public decimal ValorInicialPromocion(decimal? precioPlan)
        {
            if (TipoDescuentoSugerido == TipoDescuento.Porcentaje)
                return DescuentoInicialPorcentaje;
            if (!precioPlan.HasValue || precioPlan.Value <= 0)
                return 0m;
            decimal descuento = Math.Round(precioPlan.Value * DescuentoInicialPorcentaje / 100m, 2, MidpointRounding.AwayFromZero);
            return TipoDescuentoSugerido == TipoDescuento.PrecioPromocional
                ? Math.Round(precioPlan.Value - descuento, 2, MidpointRounding.AwayFromZero)
                : descuento;
        }

        public bool TransicionValida(EstadoSugerencia destino)
        {
            switch (Estado)
            {
                case EstadoSugerencia.Pendiente:
                    return destino == EstadoSugerencia.Evaluada || destino == EstadoSugerencia.Descartada;
                case EstadoSugerencia.Evaluada:
                    return destino == EstadoSugerencia.Pendiente;
                default:
                    return false;
            }
        }
    }
}
