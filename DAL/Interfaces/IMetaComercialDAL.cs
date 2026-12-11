using System;
using System.Collections.Generic;

namespace DAL.Interfaces
{
    public interface IMetaComercialDAL
    {
        List<BE.MetaComercial> Obtener(DateTime desdePeriodo, DateTime hastaPeriodo);

        int Alta(BE.MetaComercial meta);

        bool Modificar(BE.MetaComercial meta);

        bool Eliminar(int idMeta);
    }
}
