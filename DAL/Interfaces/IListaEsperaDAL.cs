using System.Collections.Generic;

namespace DAL.Interfaces
{
    public interface IListaEsperaDAL
    {
        int Alta(BE.ListaEspera fila);

        BE.ListaEspera ObtenerPorId(int id);

        BE.ListaEspera ObtenerPendienteMasAntigua(int idPrenda);

        BE.ListaEspera ObtenerReservaVigenteDeOtro(int idPrenda, int idClienteSolicitante);

        BE.ListaEspera ObtenerReservaVigenteDeCliente(int idPrenda, int idCliente);

        List<BE.ListaEspera> ObtenerActivas();
        List<BE.ListaEspera> ObtenerPorPrenda(int idPrenda);

        int ContarReservadasVigentes();

        bool CambiarEstado(int idListaEspera, BE.EstadoListaEspera nuevoEstado,
                           System.DateTime? fechaLimiteReserva, string actor, BE.EstadoListaEspera estadoEsperado);
    }
}
