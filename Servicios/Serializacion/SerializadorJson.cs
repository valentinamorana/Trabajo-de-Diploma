using System;
using System.Globalization;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;

namespace Servicios.Serializacion
{
    public sealed class SerializadorJson<T> : SerializadorAbstracto<T> where T : class
    {
        public const string FormatoFecha = "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK";

        private const int ProfundidadMaxima = 32;
        private const int LargoMaximoTexto  = 1024 * 1024;

        public override string Extension => FabricaSerializadores.ExtensionJson;
        public override string Formato   => FabricaSerializadores.FormatoJson;

        private static DataContractJsonSerializer Crear()
        {
            var fechas = new DateTimeFormat(FormatoFecha, CultureInfo.InvariantCulture)
            {
                DateTimeStyles = DateTimeStyles.RoundtripKind
            };
            return new DataContractJsonSerializer(typeof(T), new DataContractJsonSerializerSettings { DateTimeFormat = fechas });
        }

        public override void Serializar(T objeto, Stream destino)
        {
            if (objeto == null) throw new ArgumentNullException(nameof(objeto));
            if (destino == null) throw new ArgumentNullException(nameof(destino));
            using (var escritor = JsonReaderWriterFactory.CreateJsonWriter(destino, Encoding.UTF8, ownsStream: false, indent: true))
            {
                Crear().WriteObject(escritor, objeto);
                escritor.Flush();
            }
        }

        public override T Deserializar(Stream origen)
        {
            if (origen == null) throw new ArgumentNullException(nameof(origen));
            var cuotas = new XmlDictionaryReaderQuotas
            {
                MaxDepth               = ProfundidadMaxima,
                MaxStringContentLength = LargoMaximoTexto
            };
            T objeto;
            try
            {
                using (var lector = JsonReaderWriterFactory.CreateJsonReader(origen, cuotas))
                    objeto = (T)Crear().ReadObject(lector);
            }
            catch (SerializationException ex) { throw ErrorDeFormato(ex.Message); }
            catch (XmlException ex)           { throw ErrorDeFormato(ex.Message); }
            if (objeto == null) throw ErrorArchivoVacio();
            return objeto;
        }
    }
}
