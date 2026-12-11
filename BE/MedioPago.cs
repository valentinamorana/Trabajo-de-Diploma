namespace BE
{
    public class MedioPago
    {
        public const int IdEfectivo = 1;

        public int    IdMedioPago     { get; set; }
        public string Nombre          { get; set; }
        public string ClaveTraduccion { get; set; }

        public bool   PermiteCuotas   { get; set; }

        public bool   Activo          { get; set; } = true;

        public override string ToString() => Nombre;
    }
}
