using System;
using System.Collections.Generic;

namespace Servicios.Multiidioma
{
    public static class GestorIdioma
    {
        private static readonly IList<IIdiomaObserver> _observers = new List<IIdiomaObserver>();
        private static readonly object _lockObs = new object();
        private static Idioma _idiomaActual = Traductor.ObtenerIdiomaDefault();
        private static Dictionary<string, string> _tradActuales = null;
        private static IList<Idioma> _idiomasDisponibles = null;

        public static Idioma IdiomaActual => _idiomaActual;

        public static Dictionary<string, string> TradActuales => _tradActuales;

        public static IList<Idioma> IdiomasDisponibles => _idiomasDisponibles;

        public static void SetIdiomasDisponibles(IList<Idioma> idiomas)
        {
            _idiomasDisponibles = idiomas;
        }

        public static void SuscribirObservador(IIdiomaObserver observer)
        {
            lock (_lockObs)
            {
                if (!_observers.Contains(observer))
                    _observers.Add(observer);
            }
        }

        public static void DesuscribirObservador(IIdiomaObserver observer)
        {
            lock (_lockObs)
                _observers.Remove(observer);
        }

        public static void CambiarIdioma(Idioma idioma, Dictionary<string, string> traducciones)
        {
            _idiomaActual = idioma;
            _tradActuales = traducciones;
            Notificar(idioma);
        }

        public static void CambiarIdioma(Idioma idioma)
        {
            _idiomaActual = idioma;
            Notificar(idioma);
        }

        private static void Notificar(Idioma idioma)
        {
            List<IIdiomaObserver> copia;
            lock (_lockObs)
                copia = new List<IIdiomaObserver>(_observers);

            foreach (var observer in copia)
            {
                try { observer.UpdateLanguage(idioma); }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError(
                        $"[GestorIdioma] Error notificando {observer.GetType().Name}: {ex.Message}");
                }
            }
        }
    }
}
