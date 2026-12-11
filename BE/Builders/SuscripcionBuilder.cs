using System;

namespace BE.Builders
{
    public abstract class SuscripcionBuilder
    {
        protected Cliente _cliente;
        protected PlanSuscripcion _plan;

        public abstract ModalidadCobro Modalidad { get; }

        public virtual void AsignarCliente(Cliente cliente) => _cliente = cliente;

        public virtual void AsignarPlan(PlanSuscripcion plan) => _plan = plan;

        public bool IniciarHoy { get; set; }

        protected abstract DateTime CalcularVencimiento(DateTime fechaActivacion);

        public Suscripcion BuildSuscripcion()
        {
            var fechaActivacion = DateTime.Today;
            var inicioPeriodo = !IniciarHoy && _cliente != null && _cliente.FechaVencimiento.HasValue
                                && _cliente.FechaVencimiento.Value.Date > fechaActivacion
                ? _cliente.FechaVencimiento.Value.Date
                : fechaActivacion;
            var fechaVencimiento = CalcularVencimiento(inicioPeriodo);
            return new Suscripcion(_cliente, _plan, Modalidad, fechaActivacion, fechaVencimiento, inicioPeriodo);
        }
    }
}
