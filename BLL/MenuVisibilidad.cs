using System;
using System.Collections.Generic;
using System.Linq;

namespace BLL
{
    public static class MenuVisibilidad
    {
        public static readonly (string Item, string Permiso)[] Hojas =
        {
            ("prendasToolStripMenuItem",              "mnuPrendas"),
            ("clientesToolStripMenuItem",              "mnuClientes"),
            ("planesToolStripMenuItem",                "mnuPlanSuscripciones"),
            ("renovacionSuscripcionToolStripMenuItem", "mnuRenovacionSuscripcion"),
            ("cobroSuscripcionToolStripMenuItem",      "mnuCobroSuscripcion"),
            ("pedidosVentaToolStripMenuItem",          "mnuPedidosVenta"),
            ("pedidosRealizadosToolStripMenuItem",     "mnuPedidosRealizados"),
            ("nuevaContratacionToolStripMenuItem",      "mnuClientes"),
            ("contratacionesPendientesToolStripMenuItem", "mnuCaja"),
            ("centroDecisionesToolStripMenuItem",              "mnuSugerenciaPromocion"),
            ("gestionPromocionesToolStripMenuItem",             "mnuPromocionesAdmin"),
            ("revisionContablePromocionesToolStripMenuItem",    "mnuPromocionesContable"),
            ("promocionesVigentesToolStripMenuItem",            "mnuPromocionesVigentes"),
            ("controlStockToolStripMenuItem",          "mnuControlStock"),
            ("inspeccionDevolucionToolStripMenuItem",  "mnuInspeccionDevolucion"),
            ("listaEsperaToolStripMenuItem",           "mnuListaEspera"),
            ("usuariosToolStripMenuItem",              "mnuUsuarios"),
            ("perfilesToolStripMenuItem",              "mnuUsuarios"),
            ("idiomasToolStripMenuItem",               "mnuUsuarios"),
            ("historialUsuariosToolStripMenuItem",     "mnuUsuarios"),
            ("backupToolStripMenuItem",                "mnuUsuarios"),
            ("integridadToolStripMenuItem",            "mnuUsuarios"),
            ("bitSistemaToolStripMenuItem",            "mnuAuditoria"),
            ("bitNegocioToolStripMenuItem",             "mnuAuditoria"),
            ("reporteJornadaToolStripMenuItem",        "mnuAuditoria"),
            ("analisisAbandonoToolStripMenuItem", "mnuAnalisisAbandono"),
            ("ventasVendedorToolStripMenuItem", "mnuVentasVendedor"),
            ("analisisRotacionToolStripMenuItem", "mnuAnalisisRotacion"),
            ("analisisMantenimientoToolStripMenuItem", "mnuAnalisisMantenimiento"),
            ("analisisEscasezToolStripMenuItem", "mnuAnalisisEscasez"),
            ("recomendacionPrendasToolStripMenuItem", "mnuRecomendacionPrendas"),
        };

        public static readonly (BE.ReporteAnalitica Reporte, string Item, string Permiso)[] PatentesReportes =
        {
            (BE.ReporteAnalitica.AnalisisAbandono, "analisisAbandonoToolStripMenuItem", "mnuAnalisisAbandono"),
            (BE.ReporteAnalitica.VentasVendedor, "ventasVendedorToolStripMenuItem", "mnuVentasVendedor"),
            (BE.ReporteAnalitica.RotacionPrendas, "analisisRotacionToolStripMenuItem", "mnuAnalisisRotacion"),
            (BE.ReporteAnalitica.TiemposMantenimiento, "analisisMantenimientoToolStripMenuItem", "mnuAnalisisMantenimiento"),
            (BE.ReporteAnalitica.EscasezStock, "analisisEscasezToolStripMenuItem", "mnuAnalisisEscasez"),
            (BE.ReporteAnalitica.RecomendacionPrendas, "recomendacionPrendasToolStripMenuItem", "mnuRecomendacionPrendas"),
        };

        public static BE.ReporteAnalitica? ReporteDelItem(string item)
        {
            foreach (var r in PatentesReportes)
                if (string.Equals(r.Item, item, StringComparison.Ordinal)) return r.Reporte;
            return null;
        }

        public static string ItemDelReporte(BE.ReporteAnalitica reporte) =>
            PatentesReportes.First(r => r.Reporte == reporte).Item;

        public static readonly (string Grupo, string[] Hijos)[] Grupos =
        {
            ("suscriptoresToolStripMenuItem", new[]
            {
                "clientesToolStripMenuItem", "planesToolStripMenuItem",
                "renovacionSuscripcionToolStripMenuItem",
                "nuevaContratacionToolStripMenuItem"
            }),
            ("ventasToolStripMenuItem", new[]
            {
                "pedidosVentaToolStripMenuItem", "pedidosRealizadosToolStripMenuItem", "recomendacionPrendasToolStripMenuItem",
                "analisisAbandonoToolStripMenuItem", "ventasVendedorToolStripMenuItem"
            }),
            ("cajaToolStripMenuItem", new[] { "contratacionesPendientesToolStripMenuItem", "cobroSuscripcionToolStripMenuItem" }),
            ("promocionesToolStripMenuItem", new[]
            {
                "centroDecisionesToolStripMenuItem", "gestionPromocionesToolStripMenuItem",
                "revisionContablePromocionesToolStripMenuItem", "promocionesVigentesToolStripMenuItem"
            }),
            ("auditoriaToolStripMenuItem", new[]
            {
                "bitSistemaToolStripMenuItem", "bitNegocioToolStripMenuItem", "reporteJornadaToolStripMenuItem"
            }),
        };

        public static Dictionary<string, bool> Resolver(IEnumerable<string> patentes, bool esAdmin)
        {
            var nombresMenu = new HashSet<string>(patentes ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            bool Permite(string nm) => esAdmin || nombresMenu.Contains(nm);

            var visible = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase)
            {
                ["panelControlToolStripMenuItem"] = true
            };

            foreach (var h in Hojas)
                visible[h.Item] = Permite(h.Permiso);

            visible["inventarioToolStripMenuItem"] =
                visible["prendasToolStripMenuItem"] || visible["listaEsperaToolStripMenuItem"] ||
                visible["inspeccionDevolucionToolStripMenuItem"] || visible["controlStockToolStripMenuItem"] ||
                visible["analisisRotacionToolStripMenuItem"] || visible["analisisMantenimientoToolStripMenuItem"] ||
                visible["analisisEscasezToolStripMenuItem"] ||
                Permite("mnuStock");

            foreach (var g in Grupos)
                visible[g.Grupo] = g.Hijos.Any(h => visible.TryGetValue(h, out var v) && v);

            bool tieneUsuarios = Permite("mnuUsuarios");
            visible["grpUsuarios"] = tieneUsuarios;
            visible["grpSistema"] = tieneUsuarios;
            visible["gestionToolStripMenuItem"] = tieneUsuarios;

            return visible;
        }
    }
}
