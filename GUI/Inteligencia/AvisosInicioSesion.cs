using System;
using System.Threading.Tasks;

namespace GUI.Inteligencia
{
    internal static class AvisosInicioSesion
    {
        private const string Modulo = "Avisos del Centro de decisiones";

        public static Action Preparar(Menu menu)
        {
            if (menu == null || !BLL.Sesion.Activa) return () => { };
            if (!BLL.Inteligencia.AvisosComerciales.Corresponde(BLL.PermisosAccion.Puede)) return () => { };
            int? idUsuario = BLL.Sesion.IdUsuario;
            if (!idUsuario.HasValue) return () => { };

            var calculo = Task.Run(() =>
            {
                try
                {
                    if (new BLL.Inteligencia.AvisosComerciales().OcultoHoy(idUsuario.Value)) return null;
                    return new BLL.Inteligencia.InteligenciaComercial().ResumirAvisos(Modulo);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError("[AvisosInicioSesion] " + ex.Message);
                    return null;
                }
            });

            return () => calculo.ContinueWith(t =>
            {
                var resumen = t.Status == TaskStatus.RanToCompletion ? t.Result : null;
                if (resumen == null || !resumen.HayAlgo) return;
                if (menu.IsDisposed || !menu.IsHandleCreated) return;
                menu.CuandoLaVentanaEsteLibre(() =>
                {
                    if (menu.IsDisposed || !BLL.Sesion.Activa) return;
                    var aviso = new AvisoComercialForm(resumen, idUsuario.Value, Modulo,
                        () => menu.AbrirUnico(() => new CentroDecisionesForm()));
                    aviso.MostrarEnEsquina(menu);
                });
            });
        }
    }
}
