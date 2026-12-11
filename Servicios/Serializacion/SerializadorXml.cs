using System;
using System.IO;
using System.Xml;
using System.Xml.Serialization;

namespace Servicios.Serializacion
{
    public sealed class SerializadorXml<T> : SerializadorAbstracto<T> where T : class
    {
        private static readonly XmlSerializer Serializador = new XmlSerializer(typeof(T));

        public override string Extension => FabricaSerializadores.ExtensionXml;
        public override string Formato   => FabricaSerializadores.FormatoXml;

        public override void Serializar(T objeto, Stream destino)
        {
            if (objeto == null) throw new ArgumentNullException(nameof(objeto));
            if (destino == null) throw new ArgumentNullException(nameof(destino));
            var opciones = new XmlWriterSettings { Indent = true, Encoding = Utf8SinBom, CloseOutput = false };
            using (var escritor = XmlWriter.Create(destino, opciones))
            {
                Serializador.Serialize(escritor, objeto);
                escritor.Flush();
            }
        }

        public override T Deserializar(Stream origen)
        {
            if (origen == null) throw new ArgumentNullException(nameof(origen));
            var opciones = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, CloseInput = false };
            try
            {
                using (var lector = XmlReader.Create(origen, opciones))
                    return (T)Serializador.Deserialize(lector);
            }
            catch (InvalidOperationException ex)
            {
                throw ErrorDeFormato(ex.InnerException?.Message ?? ex.Message);
            }
            catch (XmlException ex)
            {
                throw ErrorDeFormato(ex.Message);
            }
        }
    }
}
