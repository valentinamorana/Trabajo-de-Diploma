using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Xml.Serialization;

namespace BE
{
    [Serializable]
    [XmlRoot("ConstanciaDecisionWardrobeFlow")]
    [DataContract(Name = "ConstanciaDecisionWardrobeFlow", Namespace = "")]
    public class ConstanciaDecision
    {
        public const int FormatoActual = 1;

        [XmlAttribute("version")]
        [DataMember(Order = 1, IsRequired = true)]
        public int Version { get; set; }

        [DataMember(Order = 2, IsRequired = true)]
        public int IdDecision { get; set; }

        [DataMember(Order = 3)]
        public DateTime Fecha { get; set; }

        [DataMember(Order = 4)]
        public string Username { get; set; }

        [DataMember(Order = 5)]
        public string NombreUsuario { get; set; }

        [DataMember(Order = 6)]
        public string Accion { get; set; }

        [DataMember(Order = 7)]
        public string Motivo { get; set; }

        [DataMember(Order = 8)]
        public DateTime? PospuestaHasta { get; set; }

        [DataMember(Order = 9, IsRequired = true)]
        public ConstanciaRecomendacion Recomendacion { get; set; } = new ConstanciaRecomendacion();

        [DataMember(Order = 10)]
        public ConstanciaOpcion OpcionElegida { get; set; } = new ConstanciaOpcion();

        [XmlArray("Alternativas"), XmlArrayItem("Opcion")]
        [DataMember(Order = 11)]
        public List<ConstanciaOpcion> Alternativas { get; set; } = new List<ConstanciaOpcion>();

        [DataMember(Order = 12)]
        public ConstanciaPeriodo Periodo { get; set; } = new ConstanciaPeriodo();

        [XmlArray("Indicadores"), XmlArrayItem("Indicador")]
        [DataMember(Order = 13)]
        public List<ConstanciaIndicador> Indicadores { get; set; } = new List<ConstanciaIndicador>();

        [XmlArray("ParametrosDelAnalisis"), XmlArrayItem("Parametro")]
        [DataMember(Order = 14)]
        public List<ConstanciaParametro> ParametrosDelAnalisis { get; set; } = new List<ConstanciaParametro>();

        [XmlArray("Supuestos"), XmlArrayItem("Supuesto")]
        [DataMember(Order = 15)]
        public List<string> Supuestos { get; set; } = new List<string>();

        [XmlArray("Advertencias"), XmlArrayItem("Advertencia")]
        [DataMember(Order = 16)]
        public List<string> Advertencias { get; set; } = new List<string>();
    }

    [Serializable]
    [DataContract(Name = "Recomendacion", Namespace = "")]
    public class ConstanciaRecomendacion
    {
        [DataMember(Order = 1)] public string Clave { get; set; }
        [DataMember(Order = 2)] public string Titulo { get; set; }
        [DataMember(Order = 3)] public string Regla { get; set; }
        [DataMember(Order = 4)] public string Prioridad { get; set; }
        [DataMember(Order = 5)] public string Confianza { get; set; }
        [DataMember(Order = 6)] public string Diagnostico { get; set; }
        [DataMember(Order = 7)] public string Motivo { get; set; }
    }

    [Serializable]
    [DataContract(Name = "Opcion", Namespace = "")]
    public class ConstanciaOpcion
    {
        [DataMember(Order = 1)] public string Descripcion { get; set; }
        [DataMember(Order = 2)] public string Accion { get; set; }
        [DataMember(Order = 3)] public decimal ImpactoEstimado { get; set; }
        [DataMember(Order = 4)] public string Formula { get; set; }
    }

    [Serializable]
    [DataContract(Name = "Periodo", Namespace = "")]
    public class ConstanciaPeriodo
    {
        [DataMember(Order = 1)] public DateTime Desde { get; set; }
        [DataMember(Order = 2)] public DateTime Hasta { get; set; }
        [DataMember(Order = 3)] public int? IdPlan { get; set; }
        [DataMember(Order = 4)] public string Plan { get; set; }
    }

    [Serializable]
    [DataContract(Name = "Indicador", Namespace = "")]
    public class ConstanciaIndicador
    {
        [DataMember(Order = 1)] public string Clave { get; set; }
        [DataMember(Order = 2)] public string Nombre { get; set; }
        [DataMember(Order = 3)] public string Unidad { get; set; }
        [DataMember(Order = 4)] public decimal Valor { get; set; }
        [DataMember(Order = 5)] public decimal? Anterior { get; set; }
        [DataMember(Order = 6)] public decimal? Variacion { get; set; }
    }

    [Serializable]
    [DataContract(Name = "Parametro", Namespace = "")]
    public class ConstanciaParametro
    {
        [DataMember(Order = 1)] public string Clave { get; set; }
        [DataMember(Order = 2)] public string Nombre { get; set; }
        [DataMember(Order = 3)] public decimal Valor { get; set; }
    }

    public enum EstadoVerificacionConstancia
    {
        Coincide = 0,
        Modificada = 1,
        SinRegistro = 2,
        SinConstanciaEnSistema = 3
    }

    public class ConstanciaVerificada
    {
        public ConstanciaDecision Constancia { get; set; }
        public EstadoVerificacionConstancia Estado { get; set; }
        public List<string> Diferencias { get; set; } = new List<string>();
        public string FormatoArchivo { get; set; }
    }
}
