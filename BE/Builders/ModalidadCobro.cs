namespace BE.Builders
{
    public enum ModalidadCobro
    {
        Mensual = 0,
        Trimestral = 1,
        Anual = 2
    }

    public static class ModalidadCobroExtensiones
    {
        public static int Meses(this ModalidadCobro modalidad)
        {
            switch (modalidad)
            {
                case ModalidadCobro.Trimestral: return 3;
                case ModalidadCobro.Anual: return 12;
                default: return 1;
            }
        }
    }
}
