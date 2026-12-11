using System.Data;
using System.Text;

namespace Servicios.Exportacion
{
    public static class SerializadorCsv
    {
        private const char Separador = ';';

        public static string Generar(string[] encabezados, DataTable datos)
        {
            var sb = new StringBuilder();

            if (encabezados != null && encabezados.Length > 0)
                sb.AppendLine(UnirFila(encabezados));

            if (datos != null)
            {
                foreach (DataRow fila in datos.Rows)
                {
                    var celdas = new string[datos.Columns.Count];
                    for (int col = 0; col < datos.Columns.Count; col++)
                        celdas[col] = fila[col]?.ToString() ?? string.Empty;
                    sb.AppendLine(UnirFila(celdas));
                }
            }

            return sb.ToString();
        }

        private static string UnirFila(string[] campos)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < campos.Length; i++)
            {
                if (i > 0) sb.Append(Separador);
                sb.Append(Escapar(campos[i] ?? string.Empty));
            }
            return sb.ToString();
        }

        private static readonly char[] PrefijosFormula = { '=', '+', '-', '@', '\t' };

        private static string Escapar(string campo)
        {
            if (campo.Length > 0 && System.Array.IndexOf(PrefijosFormula, campo[0]) >= 0)
                campo = "'" + campo;

            bool necesitaComillas =
                campo.IndexOf(Separador) >= 0 ||
                campo.IndexOf('"') >= 0 ||
                campo.IndexOf('\n') >= 0 ||
                campo.IndexOf('\r') >= 0;

            if (!necesitaComillas) return campo;
            return "\"" + campo.Replace("\"", "\"\"") + "\"";
        }
    }
}
