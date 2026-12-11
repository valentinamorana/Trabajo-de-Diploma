using System;

namespace BE
{
    public class AppException : Exception
    {
        public string   Clave { get; }
        public object[] Args  { get; }

        public AppException(string clave, string mensajeFallback, params object[] args)
            : base(args != null && args.Length > 0
                   ? string.Format(mensajeFallback, args)
                   : mensajeFallback)
        {
            Clave = clave;
            Args  = args;
        }
    }
}
