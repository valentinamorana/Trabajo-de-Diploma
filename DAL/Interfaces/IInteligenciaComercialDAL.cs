using System;
using System.Collections.Generic;

namespace DAL.Interfaces
{
    public interface IInteligenciaComercialDAL : IParametrosSistemaDAL
    {
        List<BE.ClienteComercial> ObtenerClientes();

        List<BE.MovimientoSuscripcion> ObtenerMovimientos(DateTime desde, DateTime hastaExcl);

        List<BE.AltaSuscripcion> ObtenerAltas(DateTime desde, DateTime hastaExcl);

        List<BE.CobroComercial> ObtenerCobros(DateTime desde, DateTime hastaExcl);

        List<BE.PrendaComercial> ObtenerPrendas(DateTime desde, DateTime hastaExcl);
    }
}
