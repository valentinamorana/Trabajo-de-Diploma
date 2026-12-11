using System.Globalization;
using System.Text.RegularExpressions;

namespace Servicios
{
    public enum ErrorNumero
    {
        Ninguno = 0,
        Vacio = 1,
        UsarComaDecimal = 2,
        Formato = 3
    }

    public static class LectorNumeros
    {
        private static readonly Regex Numero = new Regex(@"^(?<signo>-)?(?<entero>\d*(?:\.\d+)*)(?:,(?<dec>\d+))?$", RegexOptions.CultureInvariant);
        private static readonly Regex EnteroConMiles = new Regex(@"^\d{1,3}(?:\.\d{3})+$", RegexOptions.CultureInvariant);
        private static readonly Regex PuntoDecimal = new Regex(@"^-?\d*\.\d{1,2}$", RegexOptions.CultureInvariant);

        public static bool TryLeer(string texto, out decimal valor, out ErrorNumero error)
        {
            valor = 0m;
            string t = (texto ?? string.Empty).Trim();
            if (t.Length == 0) { error = ErrorNumero.Vacio; return false; }

            var m = Numero.Match(t);
            string entero = m.Success ? m.Groups["entero"].Value : null;
            bool conDecimales = m.Success && m.Groups["dec"].Success;
            if (!m.Success || (entero.Length == 0 && !conDecimales))
            {
                error = PuntoDecimal.IsMatch(t) ? ErrorNumero.UsarComaDecimal : ErrorNumero.Formato;
                return false;
            }
            if (entero.Contains("."))
            {
                if (!EnteroConMiles.IsMatch(entero))
                {
                    error = !conDecimales && PuntoDecimal.IsMatch(t) ? ErrorNumero.UsarComaDecimal : ErrorNumero.Formato;
                    return false;
                }
                entero = entero.Replace(".", string.Empty);
            }

            string canonico = m.Groups["signo"].Value + (entero.Length == 0 ? "0" : entero)
                              + (conDecimales ? "." + m.Groups["dec"].Value : string.Empty);
            if (!decimal.TryParse(canonico, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                                  CultureInfo.InvariantCulture, out valor))
            {
                valor = 0m;
                error = ErrorNumero.Formato;
                return false;
            }
            error = ErrorNumero.Ninguno;
            return true;
        }

        public static decimal? Leer(string texto) => TryLeer(texto, out var v, out _) ? v : (decimal?)null;
    }
}
