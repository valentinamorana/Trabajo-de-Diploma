using System;
using System.Collections.Generic;
using System.Linq;

namespace BLL
{
    public static class MapaNavegacion
    {
        public const string Inicio = "Inicio";

        public sealed class Pantalla
        {
            public string Formulario { get; }
            public string ItemMenu   { get; }
            public string PistaEs    { get; }
            public bool   EsModal    { get; }

            public Pantalla(string formulario, string itemMenu, string pistaEs, bool esModal = false)
            {
                Formulario = formulario; ItemMenu = itemMenu; PistaEs = pistaEs; EsModal = esModal;
            }
        }

        public const string PistaInicioEs =
            "Elija una opción del menú superior. Para ver sus pendientes del día, abra Panel de Control.";

        public static readonly Pantalla[] Pantallas =
        {
            new Pantalla("DashboardForm",      "panelControlToolStripMenuItem",
                "Revise sus indicadores y tareas pendientes; haga clic en una tarea para abrir la pantalla que la resuelve."),
            new Pantalla("DashboardVendedor",  "panelControlToolStripMenuItem",
                "Revise sus pedidos: comunique al cliente los que tienen faltantes y formalice los separados. Haga clic en una tarjeta para abrir el pedido."),
            new Pantalla("DashboardDeposito",  "panelControlToolStripMenuItem",
                "Revise los pedidos a controlar y las prendas en mantenimiento. Haga clic en una tarjeta para abrir Control de Stock o Prendas."),
            new Pantalla("DashboardLogistica", "panelControlToolStripMenuItem",
                "Siga los pedidos pendientes, despachados y entregados. Haga clic en una tarjeta para abrir Pedidos Realizados."),

            new Pantalla("Clientes", "clientesToolStripMenuItem",
                "Busque un cliente por nombre o DNI. Con + Nuevo Cliente lo registra; con Editar corrige sus datos."),
            new Pantalla("Planes", "planesToolStripMenuItem",
                "Elija un plan y presione Editar plan para cambiarlo, o complete el formulario y presione Guardar Plan para crear uno."),
            new Pantalla("RenovacionSuscripcionForm", "renovacionSuscripcionToolStripMenuItem",
                "Elija el cliente y la decisión tomada al contactarlo (renovar, cambiar de plan, pausar o dar de baja) y presione Procesar."),
            new Pantalla("NuevaContratacionForm", "nuevaContratacionToolStripMenuItem",
                "Busque al cliente por DNI o nombre, elija el plan y la modalidad y presione Registrar contratación; luego Caja la cobra.",
                esModal: true),

            new Pantalla("Prendas", "prendasToolStripMenuItem",
                "Elija una prenda y presione Editar, Estado o Mantenimiento; con + Nueva Prenda la agrega al catálogo."),
            new Pantalla("ControlStockForm", "controlStockToolStripMenuItem",
                "Elija el pedido más antiguo de la cola: si falta alguna prenda, Informar faltantes; si están todas, Confirmar y Separar prendas."),
            new Pantalla("InspeccionDevolucionForm", "inspeccionDevolucionToolStripMenuItem",
                "Elija una prenda devuelta: Aprobar Reingreso si tiene desgaste normal, o Dar de Baja y Cobrar si el daño es irreparable."),
            new Pantalla("ListaEsperaForm", "listaEsperaToolStripMenuItem",
                "Consulte qué clientes esperan cada prenda; elija una anotación y presione Cancelar para quitarla de la lista."),

            new Pantalla("PedidosVenta", "pedidosVentaToolStripMenuItem",
                "Presione + Nuevo Pedido para armar uno; elija un pedido de la lista para ver sus faltantes, formalizarlo o cancelarlo."),
            new Pantalla("PedidosRealizados", "pedidosRealizadosToolStripMenuItem",
                "Elija un pedido y avance su circuito: Despachar, Marcar Entregado y, cuando vuelvan las prendas, Registrar Devolución."),

            new Pantalla("ContratacionesPendientesForm", "contratacionesPendientesToolStripMenuItem",
                "Elija una contratación de la cola, indique el medio de pago y presione Cobrar; si el pago se rechaza, Intento Fallido."),
            new Pantalla("CobroSuscripcionForm", "cobroSuscripcionToolStripMenuItem",
                "Elija el cliente y la modalidad, indique si el cobro fue Cobrado o Pago fallido y presione Procesar."),

            new Pantalla("CentroDecisionesForm", "centroDecisionesToolStripMenuItem",
                "Elija el período y el plan para analizar; luego revise las recomendaciones, simule opciones y mida el resultado de las promociones."),
            new Pantalla("PromocionesAdministracionForm", "gestionPromocionesToolStripMenuItem",
                "Cree promociones desde las sugerencias de Gerencia o con Alta Manual, y atienda las solicitudes de baja de Ventas."),
            new Pantalla("PromocionesContabilidadForm", "revisionContablePromocionesToolStripMenuItem",
                "Elija una promoción en revisión, escriba la observación y presione Aprobar y Activar o Rechazar."),
            new Pantalla("PromocionesVigentesForm", "promocionesVigentesToolStripMenuItem",
                "Consulte las promociones que se aplican hoy; si una no conviene, elíjala y presione Solicitar baja."),

            new Pantalla("Bitacora", "bitSistemaToolStripMenuItem",
                "Filtre por fecha, usuario, módulo o criticidad y presione Buscar; con Exportar PDF guarda el resultado."),
            new Pantalla("Bitacora", "bitNegocioToolStripMenuItem",
                "Filtre por fecha, usuario, módulo o criticidad y presione Buscar; con Exportar PDF guarda el resultado."),
            new Pantalla("ReporteJornadaForm", "reporteJornadaToolStripMenuItem",
                "Elija una fecha y presione Generar; también puede comparar dos jornadas o ver la tendencia de un rango de fechas."),

            new Pantalla("ReporteNegocioForm", "analisisAbandonoToolStripMenuItem",
                "Si el reporte tiene filtro, elíjalo; presione Generar y luego exporte el resultado a PDF o CSV."),
            new Pantalla("ReporteNegocioForm", "ventasVendedorToolStripMenuItem",
                "Si el reporte tiene filtro, elíjalo; presione Generar y luego exporte el resultado a PDF o CSV."),
            new Pantalla("ReporteNegocioForm", "analisisRotacionToolStripMenuItem",
                "Si el reporte tiene filtro, elíjalo; presione Generar y luego exporte el resultado a PDF o CSV."),
            new Pantalla("ReporteNegocioForm", "analisisMantenimientoToolStripMenuItem",
                "Si el reporte tiene filtro, elíjalo; presione Generar y luego exporte el resultado a PDF o CSV."),
            new Pantalla("ReporteNegocioForm", "analisisEscasezToolStripMenuItem",
                "Si el reporte tiene filtro, elíjalo; presione Generar y luego exporte el resultado a PDF o CSV."),
            new Pantalla("ReporteNegocioForm", "recomendacionPrendasToolStripMenuItem",
                "Si el reporte tiene filtro, elíjalo; presione Generar y luego exporte el resultado a PDF o CSV."),

            new Pantalla("Usuarios", "usuariosToolStripMenuItem",
                "En Cuentas desbloquee cuentas o resetee contraseñas; en Datos administrativos cree usuarios con Nuevo usuario o cambie su rol."),
            new Pantalla("VersionHistorialForm", "historialUsuariosToolStripMenuItem",
                "Elija un usuario y presione Cargar para ver sus versiones anteriores; puede restaurar una o exportarlas a XML o JSON."),
            new Pantalla("GestorPermisos", "perfilesToolStripMenuItem",
                "Elija un rol en el árbol para ver sus permisos; asigne o quite permisos y sub-roles con Asignar y Quitar."),
            new Pantalla("FormIdiomas", "idiomasToolStripMenuItem",
                "Elija un idioma, corrija sus textos en la grilla y presione Guardar cambios; con Nuevo idioma agrega otro."),
            new Pantalla("BackupForm", "backupToolStripMenuItem",
                "Presione Generar Copia de Seguridad para respaldar la base; elija una copia de la lista para restaurarla o eliminarla.",
                esModal: true),
            new Pantalla("DiagnosticoIntegridadForm", "integridadToolStripMenuItem",
                "Revise si hay filas con dígitos verificadores inválidos; Recalcular Todo o Recuperación (Espejo) las reparan."),

            new Pantalla("AlertasForm", "alertasItem",
                "Revise los avisos que requieren su atención según su rol; presione Actualizar para volver a calcularlos."),
            new Pantalla("MiPerfilForm", "miPerfilItem",
                "Elija idioma, fuente, tamaño, tema y formato de fecha, y presione Guardar preferencias.",
                esModal: true),
            new Pantalla("CambioClaveObligatorioForm", "cambiarClaveItem",
                "Escriba su contraseña actual y dos veces la nueva, y presione Cambiar.",
                esModal: true),
            new Pantalla("GuiaPrimerUsoForm", "guiaItem",
                "Lea los primeros pasos para su rol y presione Comenzar. Puede volver a abrir esta guía desde Sesión.",
                esModal: true),
            new Pantalla("AcercaDeForm", "acercaDeItem",
                "Consulte la versión instalada y la base de datos a la que está conectado; presione Cerrar para volver.",
                esModal: true),
        };

        public static readonly string[] ItemsSiempreVisibles = { "alertasItem", "miPerfilItem", "cambiarClaveItem", "guiaItem", "acercaDeItem" };

        public static IEnumerable<string> ItemsQueAbrenPantalla()
        {
            return MenuVisibilidad.Hojas.Select(h => h.Item)
                .Concat(new[] { "panelControlToolStripMenuItem" })
                .Concat(ItemsSiempreVisibles)
                .Distinct(StringComparer.Ordinal);
        }

        public static IEnumerable<string> Formularios()
            => Pantallas.Select(p => p.Formulario).Distinct(StringComparer.Ordinal);

        public static IList<Pantalla> EntradasDe(string formulario)
            => Pantallas.Where(p => string.Equals(p.Formulario, formulario, StringComparison.Ordinal)).ToList();

        public const string PistaGenericaEs = "Presione F1 para ver qué puede hacer en esta pantalla.";

        public static bool EsDialogoDelMenu(string formulario)
            => EntradasDe(formulario).Any(p => p.EsModal);

        public static string FormatoSeguro(string plantilla, string plantillaDeFabrica, params object[] args)
        {
            args = args ?? new object[0];
            foreach (var p in new[] { plantilla, plantillaDeFabrica })
            {
                if (string.IsNullOrEmpty(p)) continue;
                try { return string.Format(p, args); }
                catch (FormatException) { }
            }
            return string.Join(" · ", args.Select(a => a?.ToString() ?? string.Empty));
        }

        public static string ClavePista(string formulario)
        {
            if (string.IsNullOrEmpty(formulario) || formulario == Inicio) return "ux.hint." + Inicio;
            return EntradasDe(formulario).Count > 0 ? "ux.hint." + formulario : "ux.hint.generica";
        }

        public static string PistaEs(string formulario)
        {
            if (string.IsNullOrEmpty(formulario) || formulario == Inicio) return PistaInicioEs;
            return EntradasDe(formulario).Select(p => p.PistaEs).FirstOrDefault() ?? PistaGenericaEs;
        }

        public static string ClaveTooltip(string formulario, string control) => "tip." + formulario + "." + control;

        public static string ArmarRuta(IList<IList<string>> recorridos, string tituloVentana)
        {
            var validos = (recorridos ?? new List<IList<string>>())
                .Where(r => r != null && r.Count > 0).ToList();
            if (validos.Count == 0)
                return string.IsNullOrWhiteSpace(tituloVentana) ? Inicio : tituloVentana.Trim();

            List<string> niveles;
            if (validos.Count == 1)
                niveles = validos[0].ToList();
            else
            {
                niveles = new List<string>();
                for (int i = 0; i < validos.Min(r => r.Count) - 1; i++)
                {
                    string nivel = validos[0][i];
                    if (validos.All(r => r[i] == nivel)) niveles.Add(nivel); else break;
                }
                niveles.Add(string.IsNullOrWhiteSpace(tituloVentana) ? validos[0].Last() : tituloVentana.Trim());
            }
            return string.Join(" → ", niveles.Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n.Trim()));
        }
    }
}
