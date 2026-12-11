using System;
using System.Security.Cryptography;
using System.Text;

namespace Seguridad
{
    public static class CifradorCampos
    {
        public const string Prefijo = "ENC1:";
        public const int LargoClave = 64;

        private const int IvSize  = 16;
        private const int MacSize = 32;

        public static bool EstaCifrado(string valor)
            => valor != null && valor.StartsWith(Prefijo, StringComparison.Ordinal);

        public static string Cifrar(string texto)
        {
            if (texto == null) return null;
            byte[] clave = ClaveEquipo.Obtener(ClaveEquipo.Campos, LargoClave);
            try
            {
                return Cifrar(texto, clave);
            }
            finally { Array.Clear(clave, 0, clave.Length); }
        }

        public static string Descifrar(string valor)
        {
            if (!EstaCifrado(valor)) return valor;
            byte[] clave = ClaveEquipo.Obtener(ClaveEquipo.Campos, LargoClave);
            try
            {
                return Descifrar(valor, clave);
            }
            finally { Array.Clear(clave, 0, clave.Length); }
        }

        internal static string Cifrar(string texto, byte[] clave)
        {
            Partir(clave, out byte[] claveAes, out byte[] claveMac);
            try
            {
                byte[] plano = Encoding.UTF8.GetBytes(texto);
                byte[] iv, cifrado;
                using (var aes = CrearAes(claveAes))
                {
                    aes.GenerateIV();
                    iv = aes.IV;
                    using (var enc = aes.CreateEncryptor())
                        cifrado = enc.TransformFinalBlock(plano, 0, plano.Length);
                }

                byte[] salida = new byte[IvSize + cifrado.Length + MacSize];
                Buffer.BlockCopy(iv, 0, salida, 0, IvSize);
                Buffer.BlockCopy(cifrado, 0, salida, IvSize, cifrado.Length);
                byte[] mac;
                using (var h = new HMACSHA256(claveMac)) mac = h.ComputeHash(salida, 0, IvSize + cifrado.Length);
                Buffer.BlockCopy(mac, 0, salida, IvSize + cifrado.Length, MacSize);
                return Prefijo + Convert.ToBase64String(salida);
            }
            finally
            {
                Array.Clear(claveAes, 0, claveAes.Length);
                Array.Clear(claveMac, 0, claveMac.Length);
            }
        }

        internal static string Descifrar(string valor, byte[] clave)
        {
            byte[] datos;
            try { datos = Convert.FromBase64String(valor.Substring(Prefijo.Length)); }
            catch (FormatException ex) { throw new CryptographicException("El valor cifrado está dañado.", ex); }
            if (datos.Length < IvSize + 16 + MacSize || (datos.Length - IvSize - MacSize) % 16 != 0)
                throw new CryptographicException("El valor cifrado está dañado.");

            Partir(clave, out byte[] claveAes, out byte[] claveMac);
            try
            {
                int largoCifrado = datos.Length - IvSize - MacSize;
                byte[] macCalculado;
                using (var h = new HMACSHA256(claveMac)) macCalculado = h.ComputeHash(datos, 0, IvSize + largoCifrado);
                int dif = 0;
                for (int i = 0; i < MacSize; i++) dif |= macCalculado[i] ^ datos[IvSize + largoCifrado + i];
                if (dif != 0)
                    throw new CryptographicException("El valor cifrado fue alterado o se cifró con otra clave (HMAC inválido).");

                byte[] iv = new byte[IvSize];
                Buffer.BlockCopy(datos, 0, iv, 0, IvSize);
                using (var aes = CrearAes(claveAes))
                {
                    aes.IV = iv;
                    using (var dec = aes.CreateDecryptor())
                        return Encoding.UTF8.GetString(dec.TransformFinalBlock(datos, IvSize, largoCifrado));
                }
            }
            finally
            {
                Array.Clear(claveAes, 0, claveAes.Length);
                Array.Clear(claveMac, 0, claveMac.Length);
            }
        }

        private static void Partir(byte[] clave, out byte[] claveAes, out byte[] claveMac)
        {
            if (clave == null || clave.Length != LargoClave)
                throw new ArgumentException("La clave de campos debe tener 64 bytes.", nameof(clave));
            claveAes = new byte[32];
            claveMac = new byte[32];
            Buffer.BlockCopy(clave, 0,  claveAes, 0, 32);
            Buffer.BlockCopy(clave, 32, claveMac, 0, 32);
        }

        private static Aes CrearAes(byte[] clave)
        {
            var aes = Aes.Create();
            aes.KeySize = 256;
            aes.Mode    = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.Key     = clave;
            return aes;
        }
    }
}
