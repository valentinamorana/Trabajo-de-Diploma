using System;
using System.Collections.Generic;
using System.Data.SqlClient;

namespace DAL.Interfaces
{
    public interface IClienteDAL
    {
        List<BE.Cliente> ObtenerTodos();
        BE.Cliente       ObtenerPorId(int idCliente);
        int              Alta(BE.Cliente cliente);
        void             Modificar(BE.Cliente cliente);
        void             Baja(int idCliente);
        bool             ExisteDNI(string dni);
        bool             ExisteDNIParaOtro(string dni, int idExcluir);
        bool             TieneContratacionPendiente(int idCliente);
        HashSet<int>     ObtenerIdsConContratacionPendiente();
        List<BE.MedioPago> ObtenerMediosPago();

        void EjecutarTransaccion(Action<SqlConnection, SqlTransaction> accion);

        void ModificarEnTx(SqlConnection conexion, SqlTransaction tx, BE.Cliente cliente);

        bool RenovarVencimientoEnTx(SqlConnection conexion, SqlTransaction tx, int idCliente,
                                    DateTime? vencimientoLeido, DateTime nuevoVencimiento);

        void SumarCreditoEnTx(SqlConnection conexion, SqlTransaction tx, int idCliente, decimal monto);

        void ConsumirCreditoEnTx(SqlConnection conexion, SqlTransaction tx, int idCliente, decimal monto);
    }
}
