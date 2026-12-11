namespace BLL.Manejadores
{
    public sealed class DetectarCobroHandler : ManejadorCobro
    {
        public override ResultadoCobro Procesar(ContextoCobro contexto)
        {
            var cliente = contexto.Cliente;

            if (!cliente.RequiereGestionDeVencimiento())
            {
                return new ResultadoCobro
                {
                    Resuelto = true,
                    Estado = BE.EstadoCobro.Pendiente,
                    Mensaje = $"La suscripción de {cliente.NombreCompleto} no está vencida ni próxima a vencer. " +
                              "Todavía no corresponde procesar el cobro.",
                    Clave = "cobro.msg.pendiente",
                    Args = new object[] { cliente.NombreCompleto }
                };
            }

            return DelegarASucesor(contexto);
        }
    }
}
