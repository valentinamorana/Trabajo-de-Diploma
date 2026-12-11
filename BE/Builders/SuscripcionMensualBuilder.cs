using System;

namespace BE.Builders
{
    public sealed class SuscripcionMensualBuilder : SuscripcionBuilder
    {
        public override ModalidadCobro Modalidad => ModalidadCobro.Mensual;

        protected override DateTime CalcularVencimiento(DateTime fechaActivacion) => fechaActivacion.AddMonths(1);
    }
}
