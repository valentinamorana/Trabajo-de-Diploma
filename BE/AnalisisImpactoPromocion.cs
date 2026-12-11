using System;
using System.Collections.Generic;

namespace BE
{
    public class AnalisisImpactoPromocion
    {
        public Promocion Promocion { get; set; }
        public decimal? BeneficioEstimadoSugerencia { get; set; }
        public OrigenMetrica? OrigenSugerencia { get; set; }

        public decimal? TasaRetencionSugerencia { get; set; }

        public decimal IngresoEnRiesgoSugerencia { get; set; }
        public List<Promocion> Superpuestas { get; set; } = new List<Promocion>();

        public bool UsuarioPuedeDictaminar { get; set; }

        public bool TieneSuperposicion() => Superpuestas != null && Superpuestas.Count > 0;

        public decimal? PrecioPlan { get; set; }

        public int ClientesActivosPlan { get; set; }

        public decimal DescuentoPorCliente { get; set; }

        public decimal CostoDescuentoProyectado => DescuentoPorCliente * ClientesActivosPlan;

        public bool BeneficioDeSugerencia => BeneficioEstimadoSugerencia.HasValue;

        public decimal BeneficioEstimado =>
            BeneficioEstimadoSugerencia ?? (Promocion != null ? Promocion.MargenEstimado : 0m);

        public bool MargenCalculable => PrecioPlan.HasValue && !SugerenciaOrigenPerdida;

        public bool SugerenciaOrigenPerdida =>
            Promocion?.IdSugerenciaOrigen != null && !BeneficioEstimadoSugerencia.HasValue;

        public decimal MargenProyectado => MargenCalculable ? BeneficioEstimado - CostoDescuentoProyectado : 0m;

        public bool? Conviene => MargenCalculable ? MargenProyectado > 0 : (bool?)null;
    }
}
