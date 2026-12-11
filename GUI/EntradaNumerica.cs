using System;
using System.Windows.Forms;
using Servicios;
using Servicios.Multiidioma;

namespace GUI
{
    public static class EntradaNumerica
    {
        public static bool TryLeer(string texto, string mensajeVacio, out decimal valor, out string mensaje)
        {
            if (LectorNumeros.TryLeer(texto, out valor, out var error)) { mensaje = null; return true; }
            mensaje = Mensaje(error, mensajeVacio);
            return false;
        }

        public static string Mensaje(ErrorNumero error, string mensajeVacio = null)
        {
            switch (error)
            {
                case ErrorNumero.UsarComaDecimal:
                    return Tr("num.invalido.coma", "Use la coma como separador decimal (por ejemplo, 21600,50): el punto solo separa los miles.");
                case ErrorNumero.Formato:
                    return Tr("num.invalido.formato", "Número no válido: use la coma para los decimales y el punto solo para separar los miles en grupos de tres (por ejemplo, 21.600,50).");
                default:
                    return mensajeVacio ?? Tr("cdc.umbrales.numero", "Ingrese un número.");
            }
        }

        private static string Tr(string clave, string fallback) =>
            Traductor.Resolver(clave, fallback, null, GestorIdioma.IdiomaActual);
    }

    public class NumericUpDownLocal : NumericUpDown
    {
        public event EventHandler<string> EntradaInvalida;

        protected override void ValidateEditText()
        {
            string texto = Text;
            if (!UserEdit || Hexadecimal || string.IsNullOrWhiteSpace(texto) || texto.Trim() == "-")
            {
                base.ValidateEditText();
                return;
            }
            UserEdit = false;
            if (LectorNumeros.TryLeer(texto, out var valor, out var error))
            {
                decimal acotado = Math.Min(Maximum, Math.Max(Minimum, Math.Round(valor, DecimalPlaces, MidpointRounding.AwayFromZero)));
                if (acotado != Value) Value = acotado;
                UpdateEditText();
                return;
            }
            UpdateEditText();
            EntradaInvalida?.Invoke(this, EntradaNumerica.Mensaje(error));
        }
    }
}
