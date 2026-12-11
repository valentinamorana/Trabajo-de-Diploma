using System.Collections.Generic;

namespace BLL.Interfaces
{
    public interface ICobroService
    {
        Manejadores.ResultadoCobro Procesar(
            string modulo, BE.Cliente cliente, Manejadores.DecisionCobro decision,
            BE.Builders.ModalidadCobro modalidad, int? idMedioPago = null);

        BE.Cobro ObtenerCobro(int idCobro);
        List<BE.MedioPago> ObtenerMediosPago();

        List<BE.Cliente> ObtenerElegibles();

        BE.PrevisualizacionCobro PrevisualizarCobro(int idCliente,
            BE.Builders.ModalidadCobro modalidad = BE.Builders.ModalidadCobro.Mensual);
    }
}
