using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BLL
{
    public class AlertasLeidas
    {
        public const string Prefijo = "Alerta.Leida.";

        private readonly DAL.Interfaces.IParametrosSistemaDAL dal;

        public AlertasLeidas() : this(new DAL.InteligenciaComercial()) { }

        public AlertasLeidas(DAL.Interfaces.IParametrosSistemaDAL dal)
        {
            this.dal = dal ?? throw new ArgumentNullException(nameof(dal));
        }

        private static string PrefijoDe(int idUsuario) => Prefijo + idUsuario.ToString(CultureInfo.InvariantCulture) + ".";

        public static string Firma(BE.Alerta alerta)
        {
            if (alerta == null) return string.Empty;
            var partes = (alerta.Parametros ?? new object[0])
                .Select(p => Convert.ToString(p, CultureInfo.InvariantCulture) ?? string.Empty);
            string firma = alerta.Cantidad.ToString(CultureInfo.InvariantCulture) + "|" + string.Join(";", partes);
            return firma.Length <= 400 ? firma : firma.Substring(0, 400);
        }

        public static bool EstaLeida(BE.Alerta alerta, IDictionary<string, string> marcas) =>
            alerta != null && !string.IsNullOrEmpty(alerta.ClaveI18n) && marcas != null
            && marcas.TryGetValue(alerta.ClaveI18n, out var firma) && firma == Firma(alerta);

        public List<BE.Alerta> Aplicar(int idUsuario, IEnumerable<BE.Alerta> alertas)
        {
            var lista = (alertas ?? Enumerable.Empty<BE.Alerta>()).Where(a => a != null).ToList();
            Dictionary<string, string> marcas;
            try { marcas = dal.ObtenerParametros(PrefijoDe(idUsuario)) ?? new Dictionary<string, string>(); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("[BLL.AlertasLeidas] " + ex.Message);
                foreach (var a in lista) a.Leida = false;
                return lista;
            }

            foreach (var a in lista) a.Leida = EstaLeida(a, marcas);

            var activas = new HashSet<string>(lista.Select(a => a.ClaveI18n ?? string.Empty), StringComparer.OrdinalIgnoreCase);
            var viejas = marcas.Where(m => !string.IsNullOrEmpty(m.Value) && !activas.Contains(m.Key))
                               .ToDictionary(m => m.Key, m => string.Empty);
            if (viejas.Count > 0)
            {
                try { dal.GuardarParametros(PrefijoDe(idUsuario), viejas); }
                catch (Exception ex) { System.Diagnostics.Trace.TraceError("[BLL.AlertasLeidas] " + ex.Message); }
            }
            return lista;
        }

        public void MarcarLeidas(int idUsuario, IEnumerable<BE.Alerta> alertas)
        {
            var valores = (alertas ?? Enumerable.Empty<BE.Alerta>())
                .Where(a => a != null && !string.IsNullOrEmpty(a.ClaveI18n))
                .GroupBy(a => a.ClaveI18n, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => Firma(g.Last()), StringComparer.OrdinalIgnoreCase);
            if (valores.Count == 0) return;
            dal.GuardarParametros(PrefijoDe(idUsuario), valores);
            foreach (var a in alertas.Where(a => a != null && valores.ContainsKey(a.ClaveI18n ?? ""))) a.Leida = true;
        }

        public void MarcarNoLeida(int idUsuario, BE.Alerta alerta)
        {
            if (alerta == null || string.IsNullOrEmpty(alerta.ClaveI18n)) return;
            dal.GuardarParametros(PrefijoDe(idUsuario), new Dictionary<string, string> { [alerta.ClaveI18n] = string.Empty });
            alerta.Leida = false;
        }
    }
}
