namespace BE
{
    public class OcupacionStock
    {
        public int Total       { get; set; }
        public int EnUso       { get; set; }
        public int EnLimpieza  { get; set; }
        public int Disponibles { get; set; }

        public int PorcentajeOcupacion =>
            Total > 0 ? (int)((EnUso * 100.0) / Total) : 0;
    }
}
