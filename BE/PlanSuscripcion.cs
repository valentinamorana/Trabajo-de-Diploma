namespace BE
{
    public class PlanSuscripcion
    {
        public int IdPlan { get; set; }
        public string Nombre { get; set; }

        public int LimitePrendas { get; set; }

        public decimal Precio { get; set; }
        public bool Estado { get; set; } = true;
    }
}
