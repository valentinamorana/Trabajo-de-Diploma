using System;
using System.Runtime.Serialization;
using System.Xml.Serialization;

namespace BE
{
    [Serializable]
    [XmlType("VersionUsuario")]
    [DataContract(Name = "VersionUsuario", Namespace = "")]
    public class VersionUsuario : Memento.IMemento
    {
        [XmlAttribute("id")]
        [DataMember(Order = 1)]
        public int       Id               { get; set; }
        [DataMember(Order = 2)]
        public int       IdUsuario        { get; set; }
        [DataMember(Order = 3)]
        public DateTime  Fecha            { get; set; }
        [DataMember(Order = 4)]
        public string    Actor            { get; set; }
        [DataMember(Order = 5)]
        public string    Detalle          { get; set; }
        [DataMember(Order = 6)]
        public string    UsernameSnapshot { get; set; }

        [DataMember(Order = 7)]
        public string    NombreSnapshot   { get; set; }
        [DataMember(Order = 8)]
        public string    ApellidoSnapshot { get; set; }
        [DataMember(Order = 9)]
        public DateTime? FechaNacSnapshot { get; set; }
        [DataMember(Order = 10)]
        public string    EmailSnapshot    { get; set; }

        [XmlIgnore, IgnoreDataMember]
        public string    ClaveSnapshot    { get; set; }
        [XmlIgnore, IgnoreDataMember]
        public bool      EstadoSnapshot   { get; set; }
        [XmlIgnore, IgnoreDataMember]
        public int       IntentosSnapshot { get; set; }
    }
}
