using System;
using System.Collections.Generic;
using System.Linq;

namespace BE
{
    public class PlanCuotas
    {
        public int     IdPlanCuotas      { get; set; }
        public int     CantidadCuotas    { get; set; }
        public decimal RecargoPorcentaje { get; set; }
        public bool    Activo            { get; set; } = true;

        public bool SinInteres => RecargoPorcentaje == 0;

        public override string ToString() => SinInteres
            ? $"{CantidadCuotas} cuota(s) sin interés"
            : $"{CantidadCuotas} cuotas (recargo {RecargoPorcentaje:0.##} %)";
    }

    public class FinanciacionCuotas
    {
        public int     CantidadCuotas    { get; set; } = 1;
        public decimal RecargoPorcentaje { get; set; }
        public decimal Recargo           { get; set; }
        public decimal TotalFinanciado   { get; set; }
        public decimal ValorCuota        { get; set; }
    }
}
