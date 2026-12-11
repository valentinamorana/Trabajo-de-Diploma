using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Xml.Serialization;

namespace BE
{
    [Serializable]
    [XmlRoot("HistorialUsuarioWardrobeFlow")]
    [DataContract(Name = "HistorialUsuarioWardrobeFlow", Namespace = "")]
    public class HistorialUsuarioXml
    {
        public const int FormatoActual = 1;

        [XmlAttribute("version")]
        [DataMember(Order = 1)]
        public int Version { get; set; }

        [XmlElement("Equipo")]
        [DataMember(Order = 2)]
        public string Equipo { get; set; }

        [XmlElement("FechaExportacion")]
        [DataMember(Order = 3)]
        public DateTime FechaExportacion { get; set; }

        [XmlElement("ExportadoPor")]
        [DataMember(Order = 4)]
        public string ExportadoPor { get; set; }

        [XmlElement("IdUsuario")]
        [DataMember(Order = 5)]
        public int IdUsuario { get; set; }

        [XmlElement("Username")]
        [DataMember(Order = 6)]
        public string Username { get; set; }

        [XmlArray("Versiones")]
        [XmlArrayItem("Version")]
        [DataMember(Order = 7, IsRequired = true)]
        public List<VersionUsuario> Versiones { get; set; } = new List<VersionUsuario>();

        [XmlIgnore, IgnoreDataMember]
        public string FormatoArchivo { get; set; }
    }
}
