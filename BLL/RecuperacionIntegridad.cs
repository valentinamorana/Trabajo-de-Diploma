using System;
using System.Collections.Generic;
using System.Linq;

namespace BLL
{
    public enum TipoAlteracion
    {
        Modificada,
        DVHCorrupto,
        InsertadaExterna
    }

    public class CampoAlterado
    {
        public string Campo         { get; set; }
        public string ValorActual   { get; set; }
        public string ValorEsperado { get; set; }
    }

    public class FilaAlterada
    {
        public int            Id          { get; set; }
        public string         Username    { get; set; }
        public TipoAlteracion Tipo        { get; set; }
        public List<CampoAlterado> Campos { get; set; } = new List<CampoAlterado>();
        public string         Descripcion { get; set; }
    }

    public class DiagnosticoEspejo
    {
        public bool EspejoDisponible { get; set; }
        public bool TablaVaciada     { get; set; }
        public bool DvvOk            { get; set; }
        public int? DvvAlmacenado    { get; set; }
        public int  DvvCalculado     { get; set; }

        public List<FilaAlterada>      Alteradas { get; set; } = new List<FilaAlterada>();
        public List<BE.FilaUsuarioDV>  Faltantes { get; set; } = new List<BE.FilaUsuarioDV>();
        public List<string>            Resumen   { get; set; } = new List<string>();

        public List<string> OtrasTablasCorruptas { get; set; } = new List<string>();

        public bool Integro => !TablaVaciada && DvvOk && Alteradas.Count == 0 && Faltantes.Count == 0
                               && OtrasTablasCorruptas.Count == 0;

        public bool PuedeReparar        { get; set; }
        public bool PuedeAsumirPerdida  { get; set; }
        public bool PuedeRestaurarBackup { get; set; }
    }

    public static class RecuperacionIntegridad
    {
        public static DiagnosticoEspejo Diagnosticar()
        {
            var d     = new DiagnosticoEspejo();
            var dvDAL = new DAL.DigitoVerificador();
            var esp   = new DAL.EspejoUsuario();
            var svc   = Seguridad.CalculadorDV.Crear();

            try
            {
                d.OtrasTablasCorruptas.AddRange(Configuracion.ObtenerTablasAdicionalesCorruptas());
                if (d.OtrasTablasCorruptas.Count > 0)
                    d.Resumen.Add("Los dígitos verificadores de otras tablas protegidas no coinciden " +
                                  "(" + string.Join(", ", d.OtrasTablasCorruptas) + "). Si los datos son legítimos (por ejemplo, cargados por script), " +
                                  "use \"Asumir pérdida\" para recalcularlos.");
            }
            catch (Exception ex)
            {
                d.Resumen.Add("No se pudo verificar el resto de las tablas protegidas: " + ex.Message);
            }

            var actuales = dvDAL.ObtenerFilasUsuario();
            var espejo   = esp.Existe() ? esp.ObtenerFilas() : new List<BE.FilaUsuarioDV>();

            return Evaluar(d, actuales, espejo, dvDAL.ObtenerDVV("Usuario"), svc);
        }

        internal static DiagnosticoEspejo Evaluar(DiagnosticoEspejo d, List<BE.FilaUsuarioDV> actuales,
                                                  List<BE.FilaUsuarioDV> espejo, int? dvvAlmacenado,
                                                  Seguridad.ICalculadorDV svc)
        {
            d.EspejoDisponible = espejo.Count > 0;

            var dvhsActuales = new List<int>();
            foreach (var f in actuales) dvhsActuales.Add(svc.CalcularDVH(f.CamposParaDVH()));
            d.DvvCalculado  = svc.CalcularDVV(dvhsActuales);
            d.DvvAlmacenado = dvvAlmacenado;
            d.DvvOk         = d.DvvAlmacenado != null && d.DvvAlmacenado == d.DvvCalculado;

            if (!d.EspejoDisponible)
            {
                d.Resumen.Add("No hay un espejo de integridad disponible (BD recién migrada o sin sembrar). " +
                              "No se puede reparar a valores legítimos; sí recalcular o restaurar un backup.");
                d.PuedeReparar         = false;
                d.PuedeAsumirPerdida   = true;
                d.PuedeRestaurarBackup = true;
                return d;
            }

            if (actuales.Count == 0)
            {
                d.TablaVaciada = true;
                d.Resumen.Add("ALERTA CRÍTICA: la tabla Usuario fue vaciada por completo. " +
                              "Solo se puede recuperar desde un backup.");
                d.PuedeReparar         = false;
                d.PuedeAsumirPerdida   = false;
                d.PuedeRestaurarBackup = true;
                return d;
            }

            var espejoById   = espejo.ToDictionary(x => x.Id);
            var actualesById = new HashSet<int>(actuales.Select(x => x.Id));

            foreach (var act in actuales)
            {
                int  dvhCalc    = svc.CalcularDVH(act.CamposParaDVH());
                bool dvhStoreOk = act.DVHAlmacenado != null && act.DVHAlmacenado == dvhCalc;

                if (!espejoById.TryGetValue(act.Id, out var esp1))
                {
                    d.Alteradas.Add(new FilaAlterada
                    {
                        Id = act.Id, Username = act.Username, Tipo = TipoAlteracion.InsertadaExterna,
                        Descripcion = "Registro inexistente en el espejo (inserción externa detectada)."
                    });
                    continue;
                }

                var diffs = CompararCampos(act, esp1);
                if (diffs.Count > 0)
                    d.Alteradas.Add(new FilaAlterada
                    {
                        Id = act.Id, Username = act.Username, Tipo = TipoAlteracion.Modificada, Campos = diffs
                    });
                else if (!dvhStoreOk)
                    d.Alteradas.Add(new FilaAlterada
                    {
                        Id = act.Id, Username = act.Username, Tipo = TipoAlteracion.DVHCorrupto,
                        Descripcion = "Los datos coinciden con el espejo, pero el DVH almacenado fue corrompido manualmente."
                    });
            }

            foreach (var e in espejo)
                if (!actualesById.Contains(e.Id)) d.Faltantes.Add(e);

            if (d.Faltantes.Count > 0)
                d.Resumen.Add($"Se detectó la ELIMINACIÓN física de {d.Faltantes.Count} registro(s) (presentes en el espejo, ausentes hoy).");
            foreach (var a in d.Alteradas)
            {
                if (a.Tipo == TipoAlteracion.InsertadaExterna)
                    d.Resumen.Add($"Inserción externa: usuario '{a.Username}' (ID {a.Id}).");
                else if (a.Tipo == TipoAlteracion.DVHCorrupto)
                    d.Resumen.Add($"DVH corrompido a mano: usuario '{a.Username}' (ID {a.Id}).");
                else
                    d.Resumen.Add($"Modificación externa: usuario '{a.Username}' (ID {a.Id}), {a.Campos.Count} campo(s) alterado(s).");
            }
            if (!d.DvvOk && d.Alteradas.Count == 0 && d.Faltantes.Count == 0)
                d.Resumen.Add("El DVV de la tabla no coincide (posible reordenamiento de filas).");
            if (d.Resumen.Count == 0)
                d.Resumen.Add("Integridad verificada: los datos coinciden con el espejo.");

            d.PuedeReparar         = d.Faltantes.Count == 0 && (d.Alteradas.Count > 0 || !d.DvvOk);
            d.PuedeAsumirPerdida   = true;
            d.PuedeRestaurarBackup = true;
            return d;
        }

        private static List<CampoAlterado> CompararCampos(BE.FilaUsuarioDV a, BE.FilaUsuarioDV e)
        {
            var l = new List<CampoAlterado>();
            void Cmp(string nombre, string va, string ve)
            {
                if ((va ?? "") != (ve ?? ""))
                    l.Add(new CampoAlterado { Campo = nombre, ValorActual = va, ValorEsperado = ve });
            }
            Cmp("Username",         a.Username,         e.Username);
            if ((a.Clave ?? "") != (e.Clave ?? ""))
                l.Add(new CampoAlterado { Campo = "Clave (hash)", ValorActual = "•••(alterada)", ValorEsperado = "•••(original)" });
            Cmp("Rol",              a.Rol,              e.Rol);
            Cmp("Perfil",           a.Perfil,           e.Perfil);
            Cmp("Estado",           a.Estado,           e.Estado);
            Cmp("IntentosFallidos", a.IntentosFallidos, e.IntentosFallidos);
            Cmp("Activo",           a.Activo,           e.Activo);
            Cmp("RequiereCambioClave", a.RequiereCambioClave, e.RequiereCambioClave);
            Cmp("CantidadBloqueos", a.CantidadBloqueos, e.CantidadBloqueos);
            Cmp("FechaBloqueo",     a.FechaBloqueo,     e.FechaBloqueo);
            return l;
        }

        public static void RepararDesdeEspejo()
        {
            Configuracion.ExigirAdminDV("Reparar desde espejo (DV)");

            var d = Diagnosticar();
            if (!d.EspejoDisponible)
                throw new BE.AppException("err.bll.espejo.no",
                    "No hay un espejo de integridad disponible para reparar. Use «Recalcular» o restaure un backup.");
            if (!d.PuedeReparar)
                throw new BE.AppException("err.bll.espejo.norep",
                    "El daño detectado no se puede reparar desde el espejo (hay registros eliminados físicamente). " +
                    "Restaure un backup para recuperarlos.");

            var espejo = new DAL.EspejoUsuario().ObtenerFilas();
            var espById = espejo.ToDictionary(x => x.Id);
            var espIds  = new HashSet<int>(espejo.Select(x => x.Id));
            var actuales = new DAL.DigitoVerificador().ObtenerFilasUsuario();
            var usuarioDAL = new DAL.Usuario();

            usuarioDAL.EjecutarTransaccion((conn, tx) =>
            {
                foreach (var act in actuales)
                {
                    if (espIds.Contains(act.Id)) continue;
                    usuarioDAL.EliminarEnTx(conn, tx, act.Id);
                }
                foreach (var act in actuales)
                {
                    if (!espById.TryGetValue(act.Id, out var e)) continue;
                    usuarioDAL.RevertirDesdeEspejoEnTx(conn, tx, e);
                }
            });

            Configuracion.RecalcularUsuario();

            int? idActor = Seguridad.SessionManager.IsLoggedIn
                           ? (int?)Seguridad.SessionManager.GetInstance().Usuario.Id : null;
            string actor = Seguridad.SessionManager.IsLoggedIn
                           ? Seguridad.SessionManager.GetInstance().Usuario.Username : "(arranque/sin sesión)";
            Servicios.FabricaBitacora.CrearSistema().RegistrarSinSesion(
                modulo:     "Integridad de Datos",
                actividad:  "Reparación desde Espejo de Integridad",
                criticidad: BE.Criticidad.Alta,
                idUsuario:  idActor,
                detalle:    $"{actor} restauró la tabla Usuario a los valores legítimos del espejo " +
                            $"({d.Alteradas.Count} fila(s) alterada(s)) a las {DateTime.Now:HH:mm:ss}.");
        }

        public static void AsumirPerdida()
        {
            Configuracion.RecalcularIntegridadDV();

            int? idActor = Seguridad.SessionManager.IsLoggedIn
                           ? (int?)Seguridad.SessionManager.GetInstance().Usuario.Id : null;
            string actor = Seguridad.SessionManager.IsLoggedIn
                           ? Seguridad.SessionManager.GetInstance().Usuario.Username : "(arranque/sin sesión)";
            Servicios.FabricaBitacora.CrearSistema().RegistrarSinSesion(
                modulo:     "Integridad de Datos",
                actividad:  "Asumir pérdida (recálculo de DV sobre datos actuales)",
                criticidad: BE.Criticidad.Alta,
                idUsuario:  idActor,
                detalle:    $"{actor} aceptó los datos actuales como legítimos y recalculó los dígitos " +
                            $"verificadores a las {DateTime.Now:HH:mm:ss}.");
        }
    }
}
