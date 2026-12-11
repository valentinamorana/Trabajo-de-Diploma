using System;

namespace DAL
{
    internal static class SqlIdentificador
    {
        public static string Validar(string identificador)
        {
            if (string.IsNullOrEmpty(identificador))
                throw new ArgumentException("Identificador SQL vacío.");
            foreach (char c in identificador)
                if (!(char.IsLetterOrDigit(c) || c == '_'))
                    throw new ArgumentException($"Identificador SQL inválido: '{identificador}'.");
            if (char.IsDigit(identificador[0]))
                throw new ArgumentException($"Identificador SQL inválido: '{identificador}'.");
            return "[" + identificador + "]";
        }
    }
}
