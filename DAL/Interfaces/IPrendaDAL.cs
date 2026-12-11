using System.Collections.Generic;

namespace DAL.Interfaces
{
    public interface IPrendaDAL
    {
        List<BE.Prenda> ObtenerTodos();

        List<BE.Prenda> ObtenerDisponibles(int? idClienteSolicitante = null);
        BE.Prenda ObtenerPorId(int idPrenda);

        List<BE.Prenda> ObtenerPorIds(List<int> ids);

        List<BE.Prenda> ObtenerPorCliente(int idCliente);
        int Alta(BE.Prenda prenda);
        void Modificar(BE.Prenda prenda);
        void CambiarEstado(int idPrenda, BE.EstadoPrenda estadoAnterior, BE.EstadoPrenda nuevoEstado, int? idClienteActual = null,
                           MovimientoMantenimiento mantenimiento = MovimientoMantenimiento.Ninguno, string actor = null);
        List<BE.StockPorTalleCategoria> ObtenerConteoDisponiblesPorTalleCategoria();

        List<string> ObtenerCategorias();
    }

    public enum MovimientoMantenimiento
    {
        Ninguno,
        Abrir,
        Cerrar
    }
}
