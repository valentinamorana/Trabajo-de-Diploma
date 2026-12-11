using System;

namespace BE.Builders
{
    public class Suscripcion
    {
        public Cliente Cliente { get; }
        public PlanSuscripcion Plan { get; }
        public ModalidadCobro Modalidad { get; }
        public DateTime FechaActivacion { get; }
        public DateTime FechaVencimiento { get; }
        public DateTime InicioPeriodo { get; }

        public Suscripcion(Cliente cliente, PlanSuscripcion plan, ModalidadCobro modalidad,
                            DateTime fechaActivacion, DateTime fechaVencimiento, DateTime? inicioPeriodo = null)
        {
            InicioPeriodo = inicioPeriodo ?? fechaActivacion;
            Cliente = cliente;
            Plan = plan;
            Modalidad = modalidad;
            FechaActivacion = fechaActivacion;
            FechaVencimiento = fechaVencimiento;
        }
    }
}
