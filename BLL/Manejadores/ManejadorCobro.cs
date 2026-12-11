using System;

namespace BLL.Manejadores
{
    public abstract class ManejadorCobro
    {
        private ManejadorCobro _sucesor;

        public void AgregarSiguiente(ManejadorCobro siguiente)
        {
            _sucesor = siguiente;
        }

        protected ResultadoCobro DelegarASucesor(ContextoCobro contexto)
        {
            if (_sucesor == null)
                throw new InvalidOperationException(
                    "Cadena de Cobro mal configurada: " + GetType().Name +
                    " no tiene un sucesor asignado (falta AgregarSiguiente).");
            return _sucesor.Procesar(contexto);
        }

        public abstract ResultadoCobro Procesar(ContextoCobro contexto);
    }
}
