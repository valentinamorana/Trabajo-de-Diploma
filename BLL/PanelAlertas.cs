using System;
using System.Collections.Generic;
using System.Linq;

namespace BLL
{
    public class PanelAlertas
    {
        private readonly Cliente        _cliente     = new Cliente();
        private readonly Prenda         _prenda      = new Prenda();
        private readonly ReporteJornada _reporte     = new ReporteJornada();
        private readonly Interfaces.IListaEsperaService _listaEspera = new ListaEspera();
        private readonly Pedido         _pedido      = new Pedido();

        public static readonly IReadOnlyDictionary<string, string[]> PatentesPorAlerta =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                ["alert.subs.vencidas"]  = new[] { BE.Patentes.Clientes, BE.Patentes.RenovacionSuscripcion, BE.Patentes.CobroSuscripcion },
                ["alert.subs.porvencer"] = new[] { BE.Patentes.Clientes, BE.Patentes.RenovacionSuscripcion, BE.Patentes.CobroSuscripcion },
                ["alert.backup.nunca"]   = new[] { BE.Patentes.Usuarios },
                ["alert.backup.dias"]    = new[] { BE.Patentes.Usuarios },
                ["alert.dv.corruptos"]   = new[] { BE.Patentes.Usuarios },
                ["alert.prendas.limpieza"]       = new[] { BE.Patentes.Prendas, BE.Patentes.Stock, BE.Patentes.InspeccionDevolucion },
                ["alert.listaespera.reservadas"] = new[] { BE.Patentes.ListaEspera },
                ["alert.pedidos.control"]    = new[] { BE.Patentes.ControlStock, BE.Patentes.PedidosVenta },
                ["alert.pedidos.faltantes"]  = new[] { BE.Patentes.PedidosVenta },
                ["alert.pedidos.formalizar"] = new[] { BE.Patentes.PedidosVenta },
                ["alert.contr.pendientes"]   = new[] { BE.Patentes.Caja },
                ["alert.pedidos.atrasados"]  = new[] { BE.Patentes.PedidosRealizados, BE.Patentes.InspeccionDevolucion },
            };

        public static bool PuedeVer(string claveAlerta, IEnumerable<string> patentes, bool esAdmin)
        {
            if (esAdmin) return true;
            if (string.IsNullOrEmpty(claveAlerta)) return false;
            if (!PatentesPorAlerta.TryGetValue(claveAlerta, out var requeridas)) return false;
            var set = new HashSet<string>(patentes ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            return requeridas.Any(set.Contains);
        }

        public static List<BE.Alerta> FiltrarPorPatentes(IEnumerable<BE.Alerta> alertas,
            IEnumerable<string> patentes, bool esAdmin)
        {
            var lista = patentes?.ToList() ?? new List<string>();
            return (alertas ?? Enumerable.Empty<BE.Alerta>())
                .Where(a => a != null && PuedeVer(a.ClaveI18n, lista, esAdmin))
                .ToList();
        }

        public static bool PuedeVerIntegridad(BE.Usuario usuario)
        {
            if (usuario == null) return false;
            return PuedeVer("alert.dv.corruptos", PatentesDe(usuario), usuario.EsAdministrador);
        }

        private static List<string> PatentesDe(BE.Usuario usuario) =>
            (usuario?.Permisos ?? new List<BE.Permiso>())
                .Where(p => p != null && !string.IsNullOrEmpty(p.NombreMenu))
                .Select(p => p.NombreMenu)
                .ToList();

        public List<BE.Alerta> ObtenerAlertas(BE.Usuario usuario)
        {
            if (usuario == null) return new List<BE.Alerta>();
            var patentes = PatentesDe(usuario);
            bool esAdmin = usuario.EsAdministrador;
            bool Ve(string clave) => PuedeVer(clave, patentes, esAdmin);

            int vencidas = Desconocido, porVencer = Desconocido, diasSinBackup = Desconocido,
                enLimpieza = Desconocido, dvRotas = Desconocido, reservadasEspera = Desconocido,
                enControl = Desconocido, conFaltantes = Desconocido, separados = Desconocido,
                contratacionesPendientes = Desconocido, atrasados = Desconocido;

            if (Ve("alert.subs.vencidas") || Ve("alert.subs.porvencer"))
            {
                try
                {
                    var clientes = _cliente.ObtenerTodos();
                    porVencer = clientes.Count(c => c.SuscripcionProximaAVencer(7));
                    vencidas  = clientes.Count(c => c.VencimientoExpirado);
                }
                catch { }
            }

            if (Ve("alert.backup.dias"))
                try { diasSinBackup = _reporte.ObtenerDiasSinBackup(); } catch { }

            if (Ve("alert.prendas.limpieza"))
            {
                try
                {
                    enLimpieza = _prenda.ObtenerTodos()
                        .Count(p => p.Estado == BE.EstadoPrenda.EnLimpieza);
                }
                catch { }
            }

            if (Ve("alert.dv.corruptos"))
            {
                try
                {
                    var diag = Configuracion.ObtenerDiagnostico();
                    dvRotas = diag.Integro ? 0 : diag.FilasRotas.Count;
                }
                catch { }
            }

            if (Ve("alert.listaespera.reservadas"))
                try { reservadasEspera = _listaEspera.ContarReservadasVigentes(); } catch { }

            bool veArmado    = Ve("alert.pedidos.control") || Ve("alert.pedidos.faltantes") || Ve("alert.pedidos.formalizar");
            bool veAtrasados = Ve("alert.pedidos.atrasados");
            if (veArmado || veAtrasados)
            {
                try
                {
                    var pedidos = _pedido.ObtenerTodos();
                    if (veArmado)
                    {
                        enControl    = pedidos.Count(p => p.Estado == BE.EstadoPedido.EnControlStock);
                        conFaltantes = pedidos.Count(p => p.Estado == BE.EstadoPedido.ConFaltantes);
                        separados    = pedidos.Count(p => p.Estado == BE.EstadoPedido.Separado);
                    }
                    if (veAtrasados)
                        atrasados = Politicas.PoliticaCompraTacita.Atrasados(pedidos, DateTime.Today).Count;
                }
                catch { }
            }

            if (Ve("alert.contr.pendientes"))
                try { contratacionesPendientes = new Contratacion().ContarPendientesDePago(); } catch { }

            var todas = EvaluarAlertas(vencidas, porVencer, diasSinBackup, enLimpieza, dvRotas, reservadasEspera,
                                       enControl, conFaltantes, separados, contratacionesPendientes, atrasados);
            return FiltrarPorPatentes(todas, patentes, esAdmin);
        }

        public const int Desconocido = int.MinValue;

        public static List<BE.Alerta> EvaluarAlertas(int vencidas, int porVencer,
            int diasSinBackup, int enLimpieza, int dvRotas, int reservadasEspera = 0,
            int enControl = 0, int conFaltantes = 0, int separados = 0, int contratacionesPendientes = 0,
            int atrasados = 0)
        {
            var alertas = new List<BE.Alerta>();

            if (vencidas > 0)
                alertas.Add(new BE.Alerta(BE.NivelAlerta.Critica, "alert.subs.vencidas",
                    "{0} suscripción(es) vencida(s).", vencidas, vencidas));
            if (porVencer > 0)
                alertas.Add(new BE.Alerta(BE.NivelAlerta.Advertencia, "alert.subs.porvencer",
                    "{0} suscripción(es) vence(n) en los próximos 7 días.", porVencer, porVencer));

            if (diasSinBackup != Desconocido)
            {
                if (diasSinBackup < 0)
                    alertas.Add(new BE.Alerta(BE.NivelAlerta.Critica, "alert.backup.nunca",
                        "No hay backups registrados.", 0));
                else if (diasSinBackup >= 7)
                    alertas.Add(new BE.Alerta(BE.NivelAlerta.Advertencia, "alert.backup.dias",
                        "Hace {0} día(s) que no se realiza un backup.", diasSinBackup, diasSinBackup));
            }

            if (enLimpieza > 0)
                alertas.Add(new BE.Alerta(BE.NivelAlerta.Info, "alert.prendas.limpieza",
                    "{0} prenda(s) en limpieza.", enLimpieza, enLimpieza));

            if (dvRotas > 0)
                alertas.Add(new BE.Alerta(BE.NivelAlerta.Critica, "alert.dv.corruptos",
                    "Integridad comprometida: {0} fila(s) con DV inválido.", dvRotas, dvRotas));

            if (reservadasEspera > 0)
                alertas.Add(new BE.Alerta(BE.NivelAlerta.Info, "alert.listaespera.reservadas",
                    "{0} prenda(s) reservada(s) por Lista de Espera esperando que el cliente pase a retirarlas.",
                    reservadasEspera, reservadasEspera));

            if (enControl > 0)
                alertas.Add(new BE.Alerta(BE.NivelAlerta.Advertencia, "alert.pedidos.control",
                    "{0} pedido(s) esperando el control de stock de Depósito.", enControl, enControl));
            if (conFaltantes > 0)
                alertas.Add(new BE.Alerta(BE.NivelAlerta.Advertencia, "alert.pedidos.faltantes",
                    "{0} pedido(s) con faltantes para comunicar al cliente.", conFaltantes, conFaltantes));
            if (separados > 0)
                alertas.Add(new BE.Alerta(BE.NivelAlerta.Info, "alert.pedidos.formalizar",
                    "{0} pedido(s) con las prendas separadas, listos para formalizar.", separados, separados));

            if (contratacionesPendientes > 0)
                alertas.Add(new BE.Alerta(BE.NivelAlerta.Info, "alert.contr.pendientes",
                    "{0} contratación(es) esperando el cobro de Caja.", contratacionesPendientes, contratacionesPendientes));

            if (atrasados > 0)
                alertas.Add(new BE.Alerta(BE.NivelAlerta.Advertencia, "alert.pedidos.atrasados",
                    "{0} pedido(s) atrasado(s): entregados hace 30 días o más, sin devolución registrada.",
                    atrasados, atrasados));

            return alertas;
        }

        public int Contar(BE.Usuario usuario)
        {
            return ObtenerAlertas(usuario).Count;
        }

        public List<BE.Alerta> ObtenerAlertasConLectura(BE.Usuario usuario, AlertasLeidas leidas = null)
        {
            var alertas = ObtenerAlertas(usuario);
            if (usuario == null || alertas.Count == 0) return alertas;
            return (leidas ?? new AlertasLeidas()).Aplicar(usuario.Id, alertas);
        }

        public int ContarNoLeidas(BE.Usuario usuario) => ObtenerAlertasConLectura(usuario).Count(a => !a.Leida);
    }
}
