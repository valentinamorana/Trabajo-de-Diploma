using System;

namespace BE
{
    public enum EstadoDecision
    {
        Pendiente = 0,
        Aceptada = 1,
        Descartada = 2,
        Pospuesta = 3,
        Ejecutada = 4
    }

    public class DecisionComercial
    {
        public int IdDecision { get; set; }
        public DateTime Fecha { get; set; }
        public int IdUsuario { get; set; }
        public string NombreUsuario { get; set; }
        public string TipoRegla { get; set; }
        public string ClaveRecomendacion { get; set; }
        public PrioridadRecomendacion Prioridad { get; set; }
        public string Titulo { get; set; }
        public string Diagnostico { get; set; }
        public string AccionElegida { get; set; }
        public bool EsAlternativa { get; set; }
        public decimal ImpactoEstimado { get; set; }
        public EstadoDecision Estado { get; set; } = EstadoDecision.Pendiente;
        public string Motivo { get; set; }
        public string TipoReferencia { get; set; }
        public int? Referencia { get; set; }
        public DateTime? PospuestaHasta { get; set; }
        public DateTime? FechaEjecucion { get; set; }
        public DateTime? FechaEvaluacion { get; set; }
        public decimal? ResultadoReal { get; set; }

        public bool TieneConstancia { get; set; }

        public string AvisoConstancia { get; set; }

        public DateTime FechaVigencia => FechaEjecucion ?? Fecha;

        public const string RefSugerencia = "Sugerencia";
        public const string RefPromocion = "Promocion";
        public const string RefSolicitudBaja = "SolicitudBaja";

        public const string DetalleCliente = "Cliente";
        public const string DetallePrenda = "Prenda";

        public bool TransicionValida(EstadoDecision destino)
        {
            switch (Estado)
            {
                case EstadoDecision.Pendiente:
                    return destino == EstadoDecision.Aceptada || destino == EstadoDecision.Descartada
                        || destino == EstadoDecision.Pospuesta;
                case EstadoDecision.Pospuesta:
                    return destino == EstadoDecision.Aceptada || destino == EstadoDecision.Descartada
                        || destino == EstadoDecision.Pospuesta;
                case EstadoDecision.Aceptada:
                    return destino == EstadoDecision.Ejecutada || destino == EstadoDecision.Descartada;
                default:
                    return false;
            }
        }

        public bool EsFinal() => Estado == EstadoDecision.Descartada || Estado == EstadoDecision.Ejecutada;

        public bool PospuestaVigente(DateTime hoy) =>
            Estado == EstadoDecision.Pospuesta && PospuestaHasta.HasValue && PospuestaHasta.Value.Date > hoy.Date;

        public bool AdmiteResultado() => Estado == EstadoDecision.Aceptada || Estado == EstadoDecision.Ejecutada;

        public decimal? Desvio => ResultadoReal.HasValue ? ResultadoReal.Value - ImpactoEstimado : (decimal?)null;
    }
}
