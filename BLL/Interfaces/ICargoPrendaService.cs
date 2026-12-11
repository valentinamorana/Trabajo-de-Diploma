using System.Collections.Generic;

namespace BLL.Interfaces
{
    public interface ICargoPrendaService
    {
        void RegistrarCargo(string modulo, BE.Prenda prenda, string motivo, decimal monto);

        void ValidarDatos(string motivo, decimal monto);

        List<BE.CargoPrenda> ObtenerPendientesPorCliente(int idCliente);
    }
}
