using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Xml.Serialization;

namespace BE
{
    [Serializable]
    [XmlType("Error")]
    [DataContract(Name = "Error", Namespace = "")]
    public class RegistroError
    {
        [XmlAttribute("fecha")]
        [DataMember(Order = 1)]
        public DateTime Fecha { get; set; }

        [XmlElement("Usuario")]
        [DataMember(Order = 2)]
        public string Usuario { get; set; }

        [XmlElement("Modulo")]
        [DataMember(Order = 3)]
        public string Modulo { get; set; }

        [XmlElement("Tipo")]
        [DataMember(Order = 4)]
        public string Tipo { get; set; }

        [XmlElement("Mensaje")]
        [DataMember(Order = 5)]
        public string Mensaje { get; set; }

        [XmlElement("Causa")]
        [DataMember(Order = 6)]
        public string Causa { get; set; }

        [XmlElement("Equipo")]
        [DataMember(Order = 7)]
        public string Equipo { get; set; }
    }

    [Serializable]
    [XmlRoot("ErroresWardrobeFlow")]
    [DataContract(Name = "ErroresWardrobeFlow", Namespace = "")]
    public class LibroErrores
    {
        public const int FormatoActual = 1;

        [XmlAttribute("version")]
        [DataMember(Order = 1)]
        public int Version { get; set; } = FormatoActual;

        [XmlElement("Error")]
        [DataMember(Order = 2, IsRequired = true)]
        public List<RegistroError> Errores { get; set; } = new List<RegistroError>();
    }
}
