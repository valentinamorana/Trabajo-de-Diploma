using System;
using System.Data.SqlClient;

namespace DAL
{
    namespace Interfaces
    {
        public interface IInspeccionDevolucionDAL
        {
            int DarDeBajaConCargo(BE.CargoPrenda cargo, BE.EstadoPrenda estadoEsperado, int? idPedidoACerrar = null);

            BE.Pedido ObtenerPedidoEnCurso(int idPrenda);
        }
    }

    public class InspeccionDevolucion : BaseDAL, Interfaces.IInspeccionDevolucionDAL
    {
        public int DarDeBajaConCargo(BE.CargoPrenda cargo, BE.EstadoPrenda estadoEsperado, int? idPedidoACerrar = null)
        {
            if (cargo == null) throw new ArgumentNullException(nameof(cargo));
            int idNuevo = 0;

            acceso.EjecutarTransaccion((cn, tx) =>
            {
                if (idPedidoACerrar.HasValue)
                    DigitoVerificador.Bloquear(cn, tx, Pedido.DV_Tabla);

                using (var cmd = new SqlCommand(
                    "INSERT INTO CargoPrenda (IdPrenda, IdCliente, Motivo, Monto, FechaRegistro, Actor, Estado) " +
                    "VALUES (@IdPrenda, @IdCliente, @Motivo, @Monto, @FechaRegistro, @Actor, @Estado); " +
                    "SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx))
                {
                    cmd.Parameters.AddWithValue("@IdPrenda",      cargo.IdPrenda);
                    cmd.Parameters.AddWithValue("@IdCliente",     cargo.IdCliente);
                    cmd.Parameters.AddWithValue("@Motivo",        cargo.Motivo);
                    cmd.Parameters.AddWithValue("@Monto",         cargo.Monto);
                    cmd.Parameters.AddWithValue("@FechaRegistro", cargo.FechaRegistro);
                    cmd.Parameters.AddWithValue("@Actor",         (object)cargo.Actor ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Estado",        (int)BE.EstadoCargo.Pendiente);
                    object r = cmd.ExecuteScalar();
                    idNuevo = r == null || r == DBNull.Value ? 0 : Convert.ToInt32(r);
                }

                using (var cmd = new SqlCommand(
                    "UPDATE Prenda SET Estado=@Estado, IdClienteActual=NULL " +
                    "WHERE IdPrenda=@IdPrenda AND Estado=@EstadoAnterior", cn, tx))
                {
                    cmd.Parameters.AddWithValue("@Estado",         (int)BE.EstadoPrenda.Baja);
                    cmd.Parameters.AddWithValue("@EstadoAnterior", (int)estadoEsperado);
                    cmd.Parameters.AddWithValue("@IdPrenda",       cargo.IdPrenda);
                    if (cmd.ExecuteNonQuery() == 0)
                        throw new BE.AppException("err.dal.prenda.estado_cambio",
                            "El estado de la prenda cambió desde que se consultó. Actualice la pantalla e intente de nuevo.");
                }

                using (var cmd = new SqlCommand(
                    "UPDATE MantenimientoPrenda SET FechaSalida = GETDATE() " +
                    "WHERE IdPrenda = @IdPrenda AND FechaSalida IS NULL; " +
                    "UPDATE ListaEspera SET Estado = @Cancelada, FechaResolucion = GETDATE(), Actor = @Actor " +
                    "WHERE IdPrenda = @IdPrenda AND Estado IN (@Pendiente, @Reservada);", cn, tx))
                {
                    cmd.Parameters.AddWithValue("@IdPrenda",  cargo.IdPrenda);
                    cmd.Parameters.AddWithValue("@Cancelada", (int)BE.EstadoListaEspera.Cancelada);
                    cmd.Parameters.AddWithValue("@Pendiente", (int)BE.EstadoListaEspera.Pendiente);
                    cmd.Parameters.AddWithValue("@Reservada", (int)BE.EstadoListaEspera.Reservada);
                    cmd.Parameters.AddWithValue("@Actor",     (object)cargo.Actor ?? DBNull.Value);
                    cmd.ExecuteNonQuery();
                }

                if (idPedidoACerrar.HasValue)
                {
                    int cerrado;
                    using (var cmd = new SqlCommand(
                        "UPDATE Pedido SET FechaDevolucion = GETDATE() " +
                        "WHERE IdPedido = @IdPedido AND FechaDevolucion IS NULL " +
                        "AND NOT EXISTS (SELECT 1 FROM PedidoPrenda pp INNER JOIN Prenda pr ON pr.IdPrenda = pp.IdPrenda " +
                        "                WHERE pp.IdPedido = @IdPedido AND pr.Estado = @EnUso AND pr.IdClienteActual = @IdCliente)",
                        cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@IdPedido",  idPedidoACerrar.Value);
                        cmd.Parameters.AddWithValue("@EnUso",     (int)BE.EstadoPrenda.EnUso);
                        cmd.Parameters.AddWithValue("@IdCliente", cargo.IdCliente);
                        cerrado = cmd.ExecuteNonQuery();
                    }
                    if (cerrado > 0) new Pedido().ActualizarDVEnTx(cn, tx, idPedidoACerrar.Value);
                }
            });

            return idNuevo;
        }

        public BE.Pedido ObtenerPedidoEnCurso(int idPrenda)
        {
            SqlParameter[] p =
            {
                new SqlParameter("@IdPrenda",   idPrenda),
                new SqlParameter("@Separado",   (int)BE.EstadoPedido.Separado),
                new SqlParameter("@Pendiente",  (object)(int)BE.EstadoPedido.Pendiente),
                new SqlParameter("@Despachado", (int)BE.EstadoPedido.Despachado),
                new SqlParameter("@Entregado",  (int)BE.EstadoPedido.Entregado)
            };
            var dt = acceso.Leer(
                "SELECT TOP 1 p.IdPedido, p.IdCliente, p.Estado, p.FechaEntrega, p.FechaDevolucion " +
                "FROM Pedido p INNER JOIN PedidoPrenda pp ON pp.IdPedido = p.IdPedido " +
                "WHERE pp.IdPrenda = @IdPrenda AND p.Estado IN (@Separado, @Pendiente, @Despachado, @Entregado) " +
                "AND p.FechaDevolucion IS NULL " +
                "ORDER BY p.FechaPedido DESC, p.IdPedido DESC", p);
            if (dt.Rows.Count == 0) return null;

            var r = dt.Rows[0];
            return new BE.Pedido
            {
                IdPedido        = Convert.ToInt32(r["IdPedido"]),
                IdCliente       = Convert.ToInt32(r["IdCliente"]),
                Estado          = (BE.EstadoPedido)Convert.ToInt32(r["Estado"]),
                FechaEntrega    = r["FechaEntrega"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["FechaEntrega"]),
                FechaDevolucion = r["FechaDevolucion"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["FechaDevolucion"])
            };
        }
    }
}
