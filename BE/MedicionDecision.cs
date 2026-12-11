using System;

namespace BE
{
    public enum EstadoMedicion
    {
        SinDato = 0,
        EnMedicion = 1,
        Medido = 2
    }

    public sealed class MedicionDecision
    {
        public EstadoMedicion Estado { get; set; }
        public decimal? Valor { get; set; }
        public int Contactados { get; set; }
        public int Respondieron { get; set; }
        public DateTime? FechaCierre { get; set; }

        public bool EsFinal => Estado == EstadoMedicion.Medido;

        public static MedicionDecision Medida(decimal valor) =>
            new MedicionDecision { Estado = EstadoMedicion.Medido, Valor = valor };

        public static MedicionDecision EnCurso(int respondieron, int contactados, DateTime fechaCierre) =>
            new MedicionDecision { Estado = EstadoMedicion.EnMedicion, Respondieron = respondieron, Contactados = contactados, FechaCierre = fechaCierre };

        public static MedicionDecision SinDatos() => new MedicionDecision { Estado = EstadoMedicion.SinDato };
    }

    public sealed class ResumenMediciones
    {
        public int Decisiones { get; set; }
        public int Aceptadas { get; set; }
        public decimal EstimadoAceptadas { get; set; }
        public int ConReal { get; set; }
        public decimal EstimadoConReal { get; set; }
        public decimal Real { get; set; }
        public int Medidas { get; set; }
        public decimal EstimadoMedidas { get; set; }
        public decimal Medido { get; set; }
        public int EnMedicion { get; set; }
    }
}
