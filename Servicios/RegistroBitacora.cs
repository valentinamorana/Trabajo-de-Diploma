using System;

namespace Servicios
{
    public interface IRegistroBitacora
    {
        void Registrar(string modulo, string actividad, BE.Criticidad criticidad);
        void RegistrarSinSesion(string modulo, string actividad, BE.Criticidad criticidad,
                                int? idUsuario = null, string detalle = null);
    }

    public interface IRegistroBitacoraNegocio
    {
        void Registrar(BE.TipoEventoNegocio tipo, string descripcion,
                       int? idPedido = null, int? idPrenda = null, int? idCliente = null);
    }

    public static class FabricaBitacora
    {
        private static Func<IRegistroBitacora>        _sistema = () => new Bitacora();
        private static Func<IRegistroBitacoraNegocio> _negocio = () => new BitacoraNegocio();

        public static Func<IRegistroBitacora> Sistema
        {
            get => _sistema;
            set => _sistema = value ?? (() => new Bitacora());
        }

        public static Func<IRegistroBitacoraNegocio> Negocio
        {
            get => _negocio;
            set => _negocio = value ?? (() => new BitacoraNegocio());
        }

        public static IRegistroBitacora        CrearSistema() => _sistema();
        public static IRegistroBitacoraNegocio CrearNegocio() => _negocio();
    }

    public static class TextoSeguro
    {
        private const string Sufijo = "…";

        public static string Recortar(string texto, int largoMaximo)
        {
            if (texto == null || largoMaximo <= 0 || texto.Length <= largoMaximo) return texto;
            int corte = largoMaximo - Sufijo.Length;
            if (corte > 0 && char.IsHighSurrogate(texto[corte - 1])) corte--;
            return texto.Substring(0, Math.Max(corte, 0)) + Sufijo;
        }
    }
}
