using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Xml.Serialization;

namespace BE
{
    [Serializable]
    [XmlRoot("ClientesWardrobeFlow")]
    [DataContract(Name = "ClientesWardrobeFlow", Namespace = "")]
    public class LibroClientes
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

        [XmlArray("Clientes")]
        [XmlArrayItem("Cliente")]
        [DataMember(Order = 5, IsRequired = true)]
        public List<Cliente> Clientes { get; set; } = new List<Cliente>();
    }
}
