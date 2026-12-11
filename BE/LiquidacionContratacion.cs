using System;
using System.Collections.Generic;
using System.Linq;

namespace BE
{
    public class ResultadoDescuento
    {
        public decimal Bruto { get; set; }

        public decimal Descuento { get; set; }

        public decimal CreditoCambioPlan { get; set; }

        public bool EsUpgrade { get; set; }

        public DateTime? CambioProgramadoDesde { get; set; }

        public decimal Total => Math.Max(0, Bruto - Descuento - CreditoCambioPlan);

        public Promocion Promocion { get; set; }

        public bool UsaCreditoReferido { get; set; }
    }

    public class LiquidacionContratacion
    {
        public decimal Bruto { get; set; }
        public decimal Descuento { get; set; }
        public decimal CreditoCambioPlan { get; set; }
        public System.DateTime? CambioProgramadoDesde { get; set; }
        public decimal Cargos { get; set; }
        public int CantidadCargos { get; set; }
        public decimal Total => System.Math.Max(0, Bruto - Descuento - CreditoCambioPlan) + Cargos;
        public string NombrePromocion { get; set; }
        public bool UsaCreditoReferido { get; set; }
        public string NumeroComprobante { get; set; }

        public System.DateTime? VigenciaDesde { get; set; }
        public System.DateTime? VigenciaHasta { get; set; }

        public string ReferenteAcreditado { get; set; }

        public int CantidadCuotas { get; set; } = 1;
        public decimal RecargoPorcentaje { get; set; }
        public decimal RecargoCuotas { get; set; }
        public decimal ValorCuota { get; set; }

        public decimal TotalConRecargo => Total + RecargoCuotas;

        public void AplicarFinanciacion(FinanciacionCuotas f)
        {
            if (f == null) return;
            CantidadCuotas = f.CantidadCuotas;
            RecargoPorcentaje = f.RecargoPorcentaje;
            RecargoCuotas = f.Recargo;
            ValorCuota = f.ValorCuota;
        }
    }
}
