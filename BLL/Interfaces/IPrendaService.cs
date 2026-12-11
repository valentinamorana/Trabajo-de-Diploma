using System.Collections.Generic;

namespace BLL.Interfaces
{
    public interface IPrendaService
    {
        List<BE.Prenda> ObtenerTodos();

        List<BE.Prenda> ObtenerDisponibles(int? idClienteSolicitante = null);

        List<BE.Prenda> ObtenerPorCliente(int idCliente);

        void Alta(string modulo, BE.Prenda prenda);

        void Modificar(string modulo, BE.Prenda prenda);

        void CambiarEstado(string modulo, BE.Prenda prenda, BE.EstadoPrenda nuevoEstado);

        void ReingresarInspeccionada(string modulo, BE.Prenda prenda);

        bool EstaPendienteDeInspeccion(BE.Prenda prenda);

        (bool Disponible, List<BE.Prenda> NoDisponibles) VerificarDisponibilidad(List<BE.Prenda> seleccion);

        System.Collections.Generic.List<BE.MantenimientoPrenda> ObtenerHistorialMantenimiento(int idPrenda);

        System.Collections.Generic.List<BE.MantenimientoPrenda> ObtenerEnMantenimiento();

        BE.OcupacionStock ObtenerOcupacion();

        List<BE.Prenda> ObtenerEnLimpieza();

        List<BE.EstadoPrenda> ObtenerTransicionesManuales(BE.Prenda prenda);
    }
}
