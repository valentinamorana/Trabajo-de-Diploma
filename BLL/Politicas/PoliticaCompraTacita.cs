using System;
using System.Collections.Generic;
using System.Linq;

namespace BLL.Politicas
{
    public static class PoliticaCompraTacita
    {
        public const int DiasCompraTacita = 30;

        public static DateTime? FechaCompraTacita(BE.Pedido pedido)
        {
            if (pedido == null || pedido.Estado != BE.EstadoPedido.Entregado || !pedido.FechaEntrega.HasValue)
                return null;
            return pedido.FechaEntrega.Value.Date.AddDays(DiasCompraTacita);
        }

        public static bool PlazoVencido(BE.Pedido pedido, DateTime hoy)
        {
            var desde = FechaCompraTacita(pedido);
            return desde.HasValue && hoy.Date >= desde.Value;
        }

        public static bool EstaAtrasado(BE.Pedido pedido, DateTime hoy) =>
            pedido != null && !pedido.FechaDevolucion.HasValue && PlazoVencido(pedido, hoy);

        public static List<BE.Pedido> Atrasados(IEnumerable<BE.Pedido> pedidos, DateTime hoy) =>
            (pedidos ?? Enumerable.Empty<BE.Pedido>()).Where(p => EstaAtrasado(p, hoy)).ToList();

        public static void Exigir(BE.Pedido pedido, DateTime hoy)
        {
            var desde = FechaCompraTacita(pedido);
            if (!desde.HasValue)
                throw new BE.AppException("err.bll.insp.perdida_no_entregado",
                    "Solo se puede reportar como perdida una prenda de un pedido Entregado: el cliente todavía no la recibió.");
            if (hoy.Date < desde.Value)
                throw new BE.AppException("err.bll.insp.perdida_plazo",
                    "La compra tácita rige a los {0} días de la entrega: desde el {1:d}. Faltan {2} día(s).",
                    DiasCompraTacita, desde.Value, (desde.Value - hoy.Date).Days);
        }
    }
}
