using System;

namespace BE
{
    public class IntentoPago
    {
        public int      IdIntento       { get; set; }
        public int      IdContratacion  { get; set; }
        public int      NroIntento      { get; set; }
        public DateTime Fecha           { get; set; }
        public int?     IdMedioPago     { get; set; }
        public string   Motivo          { get; set; }
        public int      IdCaja          { get; set; }

        public string NombreMedioPago { get; set; }
        public string NombreCaja      { get; set; }
    }

    public class ResultadoIntentoPago
    {
        public int  NroIntento { get; set; }
        public int  Maximo     { get; set; }
        public bool Cancelada  { get; set; }
    }
}
