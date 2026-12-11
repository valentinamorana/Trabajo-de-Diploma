using System;

namespace BE.Builders
{
    public static class DirectorSuscripcion
    {
        public static Suscripcion Construir(SuscripcionBuilder builder, Cliente cliente, PlanSuscripcion plan,
                                            bool iniciarHoy = false)
        {
            if (builder == null) throw new ArgumentNullException(nameof(builder));
            if (cliente == null) throw new ArgumentNullException(nameof(cliente));
            if (plan == null) throw new ArgumentNullException(nameof(plan));

            builder.AsignarCliente(cliente);
            builder.AsignarPlan(plan);
            builder.IniciarHoy = iniciarHoy;
            return builder.BuildSuscripcion();
        }
    }
}
