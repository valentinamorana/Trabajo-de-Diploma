using System;

namespace BE
{
    public class Promocion
    {
        public int IdPromocion { get; set; }
        public string Nombre { get; set; }
        public string Descripcion { get; set; }
        public TipoDescuento TipoDescuento { get; set; }
        public decimal Valor { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime FechaFin { get; set; }
        public EstadoPromocion Estado { get; set; } = EstadoPromocion.EnRevisionContable;

        public int IdPlan { get; set; }

        public decimal MargenEstimado { get; set; }
        public string ImpactoEconomico { get; set; }
        public int? IdSugerenciaOrigen { get; set; }

        public int? IdUsuarioAlta { get; set; }

        public DateTime FechaAlta { get; set; }

        public string NombrePlan { get; set; }
        public string NombreUsuarioAlta { get; set; }

        public string Observacion { get; set; }

        public string MotivoBaja { get; set; }

        public bool EstaVigente() => Estado == EstadoPromocion.Vigente
            && DateTime.Today >= FechaInicio.Date && DateTime.Today <= FechaFin.Date;

        public bool EstaVencida() => Estado == EstadoPromocion.Vencida;

        public bool DebeVencer(DateTime hoy) => Estado == EstadoPromocion.Vigente && FechaFin.Date < hoy.Date;

        public bool EsFinal() => Estado == EstadoPromocion.DadaDeBaja || Estado == EstadoPromocion.Vencida;

        public bool PuedeAprobarseORechazarseContable() => Estado == EstadoPromocion.EnRevisionContable;

        public bool PuedeDictaminarla(int idUsuario) => !IdUsuarioAlta.HasValue || IdUsuarioAlta.Value != idUsuario;

        public bool TieneSolicitudBajaPendiente() => !string.IsNullOrWhiteSpace(MotivoBaja);

        public bool PuedeSolicitarseBaja() => Estado == EstadoPromocion.Vigente && !TieneSolicitudBajaPendiente();

        public bool PuedeReformularse() => Estado == EstadoPromocion.RechazadaContabilidad;

        public bool PuedeDarseDeBaja() => Estado == EstadoPromocion.Vigente || Estado == EstadoPromocion.RechazadaContabilidad;

        public bool SeSuperponeCon(Promocion otra) =>
            otra != null && otra.IdPromocion != IdPromocion && otra.IdPlan == IdPlan
            && otra.Estado == EstadoPromocion.Vigente
            && otra.FechaInicio.Date <= FechaFin.Date && FechaInicio.Date <= otra.FechaFin.Date;

        public bool TransicionValida(EstadoPromocion destino)
        {
            switch (Estado)
            {
                case EstadoPromocion.EnRevisionContable:
                    return destino == EstadoPromocion.Vigente || destino == EstadoPromocion.RechazadaContabilidad;
                case EstadoPromocion.RechazadaContabilidad:
                    return destino == EstadoPromocion.EnRevisionContable || destino == EstadoPromocion.DadaDeBaja;
                case EstadoPromocion.Vigente:
                    return destino == EstadoPromocion.DadaDeBaja || destino == EstadoPromocion.Vencida;
                default:
                    return false;
            }
        }
    }
}
