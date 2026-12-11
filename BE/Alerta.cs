namespace BE
{
    public enum NivelAlerta
    {
        Info        = 0,
        Advertencia = 1,
        Critica     = 2
    }

    public class Alerta
    {
        public NivelAlerta Nivel           { get; set; }
        public string      ClaveI18n       { get; set; }
        public string      MensajeFallback { get; set; }
        public object[]    Parametros      { get; set; }
        public int         Cantidad        { get; set; }

        public bool        Leida           { get; set; }

        public Alerta() { }

        public Alerta(NivelAlerta nivel, string claveI18n, string mensajeFallback, int cantidad, params object[] parametros)
        {
            Nivel           = nivel;
            ClaveI18n       = claveI18n;
            MensajeFallback = mensajeFallback;
            Cantidad        = cantidad;
            Parametros      = parametros;
        }
    }
}
