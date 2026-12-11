using System;

namespace BE
{
    public enum OrigenMantenimiento
    {
        Manual = 0,
        Devolucion = 1
    }

    public class MantenimientoPrenda
    {
        public int       IdMantenimiento { get; set; }
        public int       IdPrenda        { get; set; }
        public string    NombrePrenda    { get; set; }
        public DateTime  FechaEntrada    { get; set; }
        public DateTime? FechaSalida     { get; set; }

        public string    Actor           { get; set; }

        public OrigenMantenimiento Origen { get; set; } = OrigenMantenimiento.Manual;

        public bool EstaAbierto => !FechaSalida.HasValue;

        public bool VieneDeDevolucion => Origen == OrigenMantenimiento.Devolucion;

        public int? DuracionDias => FechaSalida.HasValue
            ? (int?)(FechaSalida.Value.Date - FechaEntrada.Date).TotalDays
            : null;

        public int DiasTranscurridos => (int)(DateTime.Today - FechaEntrada.Date).TotalDays;

        public NivelUrgencia NivelUrgencia =>
            DiasTranscurridos > 7 ? NivelUrgencia.Urgente
            : DiasTranscurridos >= 2 ? NivelUrgencia.Normal
            : NivelUrgencia.Reciente;
    }
}
