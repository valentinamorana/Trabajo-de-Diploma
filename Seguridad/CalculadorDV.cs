namespace Seguridad
{
    public static class CalculadorDV
    {
        public static ICalculadorDV Crear()
        {
            return new DigitoVerificador();
        }
    }
}
