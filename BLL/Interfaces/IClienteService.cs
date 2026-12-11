using System.Collections.Generic;

namespace BLL.Interfaces
{
    public interface IClienteService
    {
        List<BE.Cliente> ObtenerTodos();

        List<BE.Cliente> BuscarPorIdentificacion(string texto);

        List<BE.Cliente> Filtrar(IEnumerable<BE.Cliente> clientes, string texto);

        List<BE.MedioPago> ObtenerMetodosPago(int? idMedioActual = null);

        bool PuedeCorregirPlanDirectamente();

        BE.Cliente ObtenerPorId(int idCliente);

        void Alta(string modulo, BE.Cliente cliente);

        void Modificar(string modulo, BE.Cliente cliente);

        void Baja(string modulo, BE.Cliente cliente);

        BE.EstadoComercialCliente ObtenerEstadoComercial(BE.Cliente cliente, int prendasSolicitadas);

        BE.Builders.Suscripcion ActivarSuscripcion(
            string modulo, BE.Cliente cliente, int idPlan, BE.Builders.ModalidadCobro modalidad);

        BE.Builders.Suscripcion ActivarSuscripcionDesdeContratacion(
            string modulo, BE.Cliente cliente, int idPlan, BE.Builders.ModalidadCobro modalidad, decimal consumoCredito = 0m,
            bool iniciarHoy = false);

        void ReanudarPausa(string modulo, BE.Cliente cliente);

        int AplicarCambiosDePlanProgramados(System.DateTime hoy);

        string Exportar(string modulo, List<BE.Cliente> clientes, string ruta);
    }
}
