using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Seguridad
{
    public static class Encriptador
    {
        private const int SaltSize   = 16;
        private const int HashSize   = 32;
        private const int Iterations = 100000;

        public static string Hash(string contrasena)
        {
            byte[] salt = new byte[SaltSize];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(salt);

            using (var pbkdf2 = new Rfc2898DeriveBytes(
                contrasena, salt, Iterations, HashAlgorithmName.SHA256))
            {
                byte[] hash = pbkdf2.GetBytes(HashSize);

                byte[] hashBytes = new byte[SaltSize + HashSize];
                Array.Copy(salt, 0, hashBytes, 0,        SaltSize);
                Array.Copy(hash, 0, hashBytes, SaltSize, HashSize);

                return ConvertirBase64(hashBytes);
            }
        }

        public static bool VerificarContrasena(string contrasenaIngresada, string hashAlmacenado)
        {
            byte[] hashBytes = Convert.FromBase64String(hashAlmacenado);

            byte[] salt = new byte[SaltSize];
            Array.Copy(hashBytes, 0, salt, 0, SaltSize);

            using (var pbkdf2 = new Rfc2898DeriveBytes(
                contrasenaIngresada, salt, Iterations, HashAlgorithmName.SHA256))
            {
                byte[] hashCalculado = pbkdf2.GetBytes(HashSize);

                int diferencia = 0;
                for (int i = 0; i < HashSize; i++)
                    diferencia |= hashBytes[i + SaltSize] ^ hashCalculado[i];
                return diferencia == 0;
            }
        }

        private static readonly string _hashSenuelo = Hash("\0senuelo-sin-usuario\0");

        public static bool VerificacionSenuelo(string contrasena)
        {
            return VerificarContrasena(contrasena, _hashSenuelo);
        }

        public static (bool valida, string clave, string mensaje) ValidarContrasena(string contrasena)
        {
            if (string.IsNullOrWhiteSpace(contrasena) || contrasena.Length < 8)
                return (false, "err.bll.usuario.clave_corta", "La contrasena debe tener al menos 8 caracteres.");

            bool tieneNumero   = false;
            bool tieneEspecial = false;
            const string especiales = "!@#$%^&*()_+-=[]{}|;:',.<>?/";

            foreach (char c in contrasena)
            {
                if (char.IsDigit(c))            tieneNumero   = true;
                if (especiales.IndexOf(c) >= 0) tieneEspecial = true;
            }

            if (!tieneNumero)
                return (false, "err.bll.usuario.clave_sinnumero", "La contrasena debe contener al menos un numero.");
            if (!tieneEspecial)
                return (false, "err.bll.usuario.clave_sinespecial", "La contrasena debe contener al menos un caracter especial (!@#$%...).");

            return (true, null, string.Empty);
        }

        private static string ConvertirBase64(byte[] data)
        {
            return Convert.ToBase64String(data);
        }
    }
}
