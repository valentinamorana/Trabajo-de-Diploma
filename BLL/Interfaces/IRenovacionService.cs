using System;
using System.Collections.Generic;

namespace BLL.Interfaces
{
    public interface IRenovacionService
    {
        Manejadores.ResultadoRenovacion Procesar(
            string modulo, BE.Cliente cliente, Manejadores.DecisionRenovacion decision,
            int? idPlanNuevo, BE.Builders.ModalidadCobro modalidad,
            DateTime? fechaPausaHasta = null);

        List<BE.Cliente> ObtenerElegibles(Manejadores.DecisionRenovacion decision);
    }
}
