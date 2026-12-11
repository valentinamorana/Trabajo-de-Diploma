using System;

namespace BE.Builders
{
    public sealed class SuscripcionAnualBuilder : SuscripcionBuilder
    {
        public override ModalidadCobro Modalidad => ModalidadCobro.Anual;

        protected override DateTime CalcularVencimiento(DateTime fechaActivacion) => fechaActivacion.AddMonths(12);
    }
}
