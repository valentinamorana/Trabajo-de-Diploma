using System.Collections.Generic;

namespace BLL.Interfaces
{
    public interface IListaEsperaService
    {
        void Anotar(string modulo, int idPrenda, int idCliente);

        void Cancelar(string modulo, int idListaEspera);

        void NotificarSiCorresponde(int idPrenda);

        bool EstaReservadaParaOtro(int idPrenda, int idClienteSolicitante);

        void CerrarSiReservada(string modulo, int idPrenda, int idCliente);

        List<int> ObtenerIdsReservadosParaOtro(int? idClienteSolicitante);

        List<BE.ListaEspera> ObtenerActivas();

        int ContarReservadasVigentes();
    }
}
