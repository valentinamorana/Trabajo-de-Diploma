namespace BLL.Manejadores
{
    public sealed class VerificarVencimientoHandler : ManejadorRenovacion
    {
        public override ResultadoRenovacion Procesar(ContextoRenovacion contexto)
        {
            var cliente = contexto.Cliente;

            if (contexto.Decision != DecisionRenovacion.Pausar
                && !cliente.RequiereGestionDeVencimiento())
            {
                return new ResultadoRenovacion
                {
                    Resuelto = true,
                    Estado = BE.EstadoRenovacion.Pendiente,
                    Mensaje = $"La suscripción de {cliente.NombreCompleto} no está vencida ni próxima a vencer. " +
                              $"No se procesó la decisión '{contexto.Decision}': todavía no corresponde renovar.",
                    Clave = "renov.msg.pendiente",
                    Args = new object[] { cliente.NombreCompleto, contexto.Decision }
                };
            }

            return DelegarASucesor(contexto);
        }
    }
}
