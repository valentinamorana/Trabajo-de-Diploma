using System;
using System.Runtime.Serialization;
using System.Xml.Serialization;

namespace BE
{
    [DataContract(Name = "Cliente", Namespace = "")]
    public class Cliente
    {
        [DataMember(Order = 1)]
        public int IdCliente { get; set; }
        [DataMember(Order = 6)]
        public DateTime FechaAlta { get; set; }
        [DataMember(Order = 2)]
        public string Nombre { get; set; }
        [DataMember(Order = 3)]
        public string Apellido { get; set; }
        [DataMember(Order = 4)]
        public string DNI { get; set; }
        [DataMember(Order = 5)]
        public string Email { get; set; }

        [XmlIgnore, IgnoreDataMember]
        public int? IdMedioPagoPreferido { get; set; } = MedioPago.IdEfectivo;

        [XmlIgnore, IgnoreDataMember]
        public string MetodoPago { get; set; }
        [XmlIgnore, IgnoreDataMember]
        public string ClaveTraduccionMedioPago { get; set; }

        [DataMember(Order = 8)]
        public int? IdPlan { get; set; }

        [XmlIgnore, IgnoreDataMember]
        public string NombrePlan { get; set; }

        [XmlIgnore, IgnoreDataMember]
        public int? IdPlanSiguiente { get; set; }
        [XmlIgnore, IgnoreDataMember]
        public string NombrePlanSiguiente { get; set; }
        [XmlIgnore, IgnoreDataMember]
        public DateTime? FechaCambioPlan { get; set; }
        public bool TieneCambioDePlanProgramado => IdPlanSiguiente.HasValue && FechaCambioPlan.HasValue;

        [XmlIgnore, IgnoreDataMember]
        public int StockUtilizado { get; set; }

        [XmlIgnore, IgnoreDataMember]
        public int LimitePrendas { get; set; }

        [XmlIgnore, IgnoreDataMember]
        public decimal PrecioPlan { get; set; }

        public string NombreCompleto => $"{Nombre} {Apellido}";

        public bool TienePlan() => IdPlan.HasValue;

        public bool PuedeSolicitarPrendas(int cantidadNuevas)
            => TienePlan() && (StockUtilizado + cantidadNuevas) <= LimitePrendas;

        public int PrendasDisponiblesEnPlan()
            => TienePlan() ? Math.Max(0, LimitePrendas - StockUtilizado) : 0;

        [DataMember(Order = 7)]
        public DateTime? FechaNacimiento { get; set; }

        [DataMember(Order = 9)]
        public DateTime? FechaVencimiento { get; set; }

        public bool VencimientoExpirado => VencimientoExpiradoAl(FechaVencimiento, DateTime.Today);

        public bool SuscripcionVigente()
        {
            if (!TienePlan()) return false;
            if (!FechaVencimiento.HasValue) return true;
            return FechaVencimiento.Value.Date >= DateTime.Today;
        }

        public bool SuscripcionProximaAVencer(int diasAlerta = 7) =>
            TienePlan()
            && FechaVencimiento.HasValue
            && FechaVencimiento.Value.Date >= DateTime.Today
            && (FechaVencimiento.Value.Date - DateTime.Today).TotalDays <= diasAlerta;

        public bool RequiereGestionDeVencimiento() => VencimientoExpirado || SuscripcionProximaAVencer();

        public bool TieneLimiteDePrendas => TienePlan() && LimitePrendas > 0;

        public EstadoVencimiento ObtenerEstadoVencimiento()
        {
            if (!FechaVencimiento.HasValue) return EstadoVencimiento.SinVencimiento;
            if (VencimientoExpirado) return EstadoVencimiento.Vencida;
            if (SuscripcionProximaAVencer()) return EstadoVencimiento.ProximaAVencer;
            return EstadoVencimiento.Vigente;
        }

        public EstadoVencimiento ObtenerEstadoSuscripcion() =>
            EstaPausada ? EstadoVencimiento.Pausada : ObtenerEstadoVencimiento();

        public int? DiasHastaVencimiento() =>
            FechaVencimiento.HasValue
                ? Math.Max(0, (FechaVencimiento.Value.Date - DateTime.Today).Days)
                : (int?)null;

        [DataMember(Order = 10)]
        public DateTime? FechaLimiteGracia { get; set; }

        public bool EstaEnGracia =>
            FechaLimiteGracia.HasValue && FechaLimiteGracia.Value.Date >= DateTime.Today;

        public bool EstaSuspendidoPorPago => SuspendidoPorPagoAl(FechaLimiteGracia, DateTime.Today);

        [DataMember(Order = 11)]
        public DateTime? FechaPausaHasta { get; set; }

        public bool EstaPausada => PausaVigente(FechaPausaHasta, DateTime.Today);

        public static bool PausaVigente(DateTime? fechaPausaHasta, DateTime dia) =>
            fechaPausaHasta.HasValue && fechaPausaHasta.Value.Date >= dia.Date;

        public static bool VencimientoExpiradoAl(DateTime? fechaVencimiento, DateTime dia) =>
            fechaVencimiento.HasValue && fechaVencimiento.Value.Date < dia.Date;

        public static bool SuspendidoPorPagoAl(DateTime? fechaLimiteGracia, DateTime dia) =>
            fechaLimiteGracia.HasValue && fechaLimiteGracia.Value.Date < dia.Date;

        [XmlIgnore, IgnoreDataMember]
        public int? IdClienteReferente { get; set; }

        [XmlIgnore, IgnoreDataMember]
        public decimal DescuentoProximoCobro { get; set; }

        [XmlIgnore, IgnoreDataMember]
        public bool BeneficioReferidoOtorgado { get; set; }

        public bool TieneDescuentoPendiente => DescuentoProximoCobro > 0;
    }
}
