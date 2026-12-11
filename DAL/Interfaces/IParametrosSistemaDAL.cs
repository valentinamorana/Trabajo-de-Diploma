using System.Collections.Generic;

namespace DAL.Interfaces
{
    public interface IParametrosSistemaDAL
    {
        Dictionary<string, string> ObtenerParametros(string prefijo);

        void GuardarParametros(string prefijo, Dictionary<string, string> valores);
    }
}
