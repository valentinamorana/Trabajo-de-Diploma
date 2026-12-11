namespace BE
{
    public class SesionException : AppException
    {
        public SesionException(string clave, string mensajeFallback, params object[] args)
            : base(clave, mensajeFallback, args) { }
    }
}
