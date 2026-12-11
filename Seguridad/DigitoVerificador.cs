using System.Collections.Generic;

namespace Seguridad
{
    public class DigitoVerificador : ICalculadorDV
    {
        private const int Modulo = 999_983;

        public int CalcularDVH(params string[] campos)
        {
            long suma      = 0;
            int campoIdx   = 1;

            foreach (string campo in campos)
            {
                string valor  = campo ?? string.Empty;
                int charPos   = 1;

                foreach (char c in valor)
                {
                    suma += (long)(int)c * charPos * campoIdx;
                    charPos++;
                }

                campoIdx++;
            }

            return (int)(suma % Modulo);
        }

        public int CalcularDVV(IList<int> dvhValues)
        {
            long suma = 0;
            for (int i = 0; i < dvhValues.Count; i++)
                suma += (long)dvhValues[i] * (i + 1);
            return (int)(suma % Modulo);
        }
    }
}
