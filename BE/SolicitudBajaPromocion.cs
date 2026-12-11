using System;

namespace BE
{
    public class SolicitudBajaPromocion
    {
        public int IdSolicitud { get; set; }
        public int IdPromocion { get; set; }
        public int IdUsuarioSolicita { get; set; }
        public string Motivo { get; set; }
        public DateTime FechaSolicitud { get; set; }
        public EstadoSolicitudBaja Estado { get; set; } = EstadoSolicitudBaja.Pendiente;

        public int? IdUsuarioResuelve { get; set; }
        public DateTime? FechaResolucion { get; set; }

        public string Respuesta { get; set; }

        public bool DioDeBaja { get; set; }

        public string NombreUsuarioSolicita { get; set; }
        public string NombreUsuarioResuelve { get; set; }
        public string NombrePromocion { get; set; }

        public bool EstaPendiente() => Estado == EstadoSolicitudBaja.Pendiente;
        public bool FueAtendida()   => Estado == EstadoSolicitudBaja.Atendida;
    }
}
