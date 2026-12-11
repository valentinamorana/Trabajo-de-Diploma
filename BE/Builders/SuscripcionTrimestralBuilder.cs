using System;

namespace BE.Builders
{
    public sealed class SuscripcionTrimestralBuilder : SuscripcionBuilder
    {
        public override ModalidadCobro Modalidad => ModalidadCobro.Trimestral;

        protected override DateTime CalcularVencimiento(DateTime fechaActivacion) => fechaActivacion.AddMonths(3);
    }
}
