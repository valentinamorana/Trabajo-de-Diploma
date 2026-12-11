using System;

namespace BLL.Manejadores
{
    public abstract class ManejadorRenovacion
    {
        private ManejadorRenovacion _sucesor;

        public void AgregarSiguiente(ManejadorRenovacion siguiente)
        {
            _sucesor = siguiente;
        }

        protected ResultadoRenovacion DelegarASucesor(ContextoRenovacion contexto)
        {
            if (_sucesor == null)
                throw new InvalidOperationException(
                    "Cadena de Renovación mal configurada: " + GetType().Name +
                    " no tiene un sucesor asignado (falta AgregarSiguiente).");
            return _sucesor.Procesar(contexto);
        }

        public abstract ResultadoRenovacion Procesar(ContextoRenovacion contexto);
    }
}
