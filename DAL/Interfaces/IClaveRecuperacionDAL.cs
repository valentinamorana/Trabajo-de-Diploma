using System.Collections.Generic;

namespace DAL.Interfaces
{
    public interface IClaveRecuperacionDAL
    {
        void Insertar(string claveHash);
        int  ContarTotal();
        int  ContarDisponibles();
        List<KeyValuePair<int, string>> ObtenerDisponibles();
        bool MarcarUsada(int idClave, string username);
    }
}
