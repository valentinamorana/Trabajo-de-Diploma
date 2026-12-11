using System.Linq;

namespace BE
{
    public class TextoTraducible
    {
        public string Clave { get; set; }
        public string Fallback { get; set; }
        public object[] Args { get; set; }

        public TextoTraducible() { }

        public TextoTraducible(string clave, string fallback, params object[] args)
        {
            Clave = clave;
            Fallback = fallback;
            Args = args;
        }

        public string Espanol => Formatear(Fallback, Args?.Select(a => a is TextoTraducible t ? (object)t.Espanol : a).ToArray());

        public override string ToString() => Espanol;

        public static string Formatear(string texto, object[] args)
        {
            if (texto == null) return string.Empty;
            if (args == null || args.Length == 0) return texto;
            try { return string.Format(texto, args); }
            catch (System.FormatException) { return texto; }
        }
    }
}
