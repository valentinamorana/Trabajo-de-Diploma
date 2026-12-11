using BE;
using System;
using System.Data;

namespace Servicios
{
    public class BitacoraNegocio : IRegistroBitacoraNegocio
    {
        private readonly DAL.BitacoraNegocio dal = new DAL.BitacoraNegocio();

        public const int LargoDescripcion = 500;

        public void Registrar(
            TipoEventoNegocio tipo,
            string descripcion,
            int? idPedido  = null,
            int? idPrenda  = null,
            int? idCliente = null)
        {
            try
            {
                int? idUsuario = null;
                if (Seguridad.SessionManager.IsLoggedIn)
                    idUsuario = Seguridad.SessionManager.GetInstance().Usuario.Id;

                var evento = new BE.BitacoraNegocio
                {
                    Fecha       = DateTime.Now,
                    Tipo        = tipo,
                    IdUsuario   = idUsuario,
                    IdPedido    = idPedido,
                    IdPrenda    = idPrenda,
                    IdCliente   = idCliente,
                    Descripcion = TextoSeguro.Recortar(descripcion ?? string.Empty, LargoDescripcion)
                };

                dal.Registrar(evento);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(
                    $"[Servicios.BitacoraNegocio] Error al registrar evento {tipo}: {ex.Message}");
            }
        }

        public DataTable ObtenerTodos()
        {
            return dal.ObtenerTodos();
        }

        public DataTable BuscarPorFiltros(
            DateTime? desde, DateTime? hasta,
            string tipo, int? idCliente, int? idPedido)
        {
            return dal.BuscarPorFiltros(desde, hasta, tipo, idCliente, idPedido);
        }
    }
}
