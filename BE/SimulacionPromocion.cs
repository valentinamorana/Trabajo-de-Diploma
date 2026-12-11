using System.Collections.Generic;

namespace BE
{
    public class EscenarioPromocion
    {
        public string Nombre { get; set; }
        public int IdPlan { get; set; }
        public string NombrePlan { get; set; }
        public decimal PrecioPlan { get; set; }
        public int ClientesPlan { get; set; }
        public int ClientesObjetivo { get; set; }
        public decimal DescuentoPorcentaje { get; set; }
        public int DuracionDias { get; set; }
        public decimal TasaRetencion { get; set; }
        public decimal HorizonteMeses { get; set; }
    }

    public enum VeredictoSimulacion
    {
        SinDatos = 0,
        Conviene = 1,
        Riesgoso = 2,
        NoConviene = 3
    }

    public class PuntoSensibilidad
    {
        public decimal TasaRetencion { get; set; }
        public decimal BeneficioNeto { get; set; }
    }

    public class ResultadoSimulacion
    {
        public EscenarioPromocion Escenario { get; set; }
        public decimal Meses { get; set; }
        public decimal CostoDescuento { get; set; }
        public decimal ClientesRetenidos { get; set; }
        public decimal IngresoRetenido { get; set; }
        public decimal BeneficioNeto { get; set; }
        public decimal? Roi { get; set; }
        public decimal? TasaEquilibrio { get; set; }
        public decimal? MargenSeguridad { get; set; }
        public VeredictoSimulacion Veredicto { get; set; }
        public TextoTraducible Explicacion { get; set; }
        public List<PuntoSensibilidad> Curva { get; set; } = new List<PuntoSensibilidad>();
    }
}
