using System;
using System.IO;
using System.Security.Cryptography;

namespace Seguridad
{
    public enum FormatoArchivoCifrado
    {
        V1SinAutenticacion = 1,

        V2Autenticado = 2
    }

    [Serializable]
    public class ArchivoCifradoAlteradoException : CryptographicException
    {
        public ArchivoCifradoAlteradoException(string mensaje) : base(mensaje) { }
        protected ArchivoCifradoAlteradoException(
            System.Runtime.Serialization.SerializationInfo info,
            System.Runtime.Serialization.StreamingContext context) : base(info, context) { }
    }

    public static class CifradorArchivos
    {
        private static readonly byte[] Magia = { (byte)'W', (byte)'F', (byte)'B', (byte)'K' };
        private const byte VersionAutenticada = 2;
        private const byte VersionClaveEquipo = 3;

        private delegate void Derivador(byte[] salt, out byte[] claveAes, out byte[] claveMac, out byte[] verificador);

        private const int SaltSize        = 16;
        private const int IvSize          = 16;
        private const int KeySize         = 16;
        private const int MacKeySize      = 32;
        private const int VerificadorSize = 16;
        private const int MacSize         = 32;
        private const int Iterations      = 100000;

        private const int CabeceraV2 = 4 + 1 + SaltSize + VerificadorSize + IvSize;

        private static byte[] DerivarClaveV1(string password, byte[] salt)
        {
            using (var kdf = new Rfc2898DeriveBytes(password ?? string.Empty, salt, Iterations, HashAlgorithmName.SHA256))
                return kdf.GetBytes(KeySize);
        }

        private static void DerivarClavesV2(string password, byte[] salt,
                                            out byte[] claveAes, out byte[] claveMac, out byte[] verificador)
        {
            byte[] material;
            using (var kdf = new Rfc2898DeriveBytes(password ?? string.Empty, salt, Iterations, HashAlgorithmName.SHA256))
                material = kdf.GetBytes(KeySize + MacKeySize + VerificadorSize);

            claveAes    = new byte[KeySize];
            claveMac    = new byte[MacKeySize];
            verificador = new byte[VerificadorSize];
            Buffer.BlockCopy(material, 0,                    claveAes,    0, KeySize);
            Buffer.BlockCopy(material, KeySize,              claveMac,    0, MacKeySize);
            Buffer.BlockCopy(material, KeySize + MacKeySize, verificador, 0, VerificadorSize);
            Array.Clear(material, 0, material.Length);
        }

        private static Derivador DerivadorEquipo(byte[] claveEquipo)
        {
            if (claveEquipo == null || claveEquipo.Length < 32)
                throw new ArgumentException("La clave del equipo debe tener al menos 32 bytes.", nameof(claveEquipo));
            return (byte[] salt, out byte[] claveAes, out byte[] claveMac, out byte[] verificador) =>
            {
                byte[] material;
                using (var h = new HMACSHA512(claveEquipo)) material = h.ComputeHash(salt);
                Partir(material, out claveAes, out claveMac, out verificador);
            };
        }

        private static void Partir(byte[] material, out byte[] claveAes, out byte[] claveMac, out byte[] verificador)
        {
            claveAes    = new byte[KeySize];
            claveMac    = new byte[MacKeySize];
            verificador = new byte[VerificadorSize];
            Buffer.BlockCopy(material, 0,                    claveAes,    0, KeySize);
            Buffer.BlockCopy(material, KeySize,              claveMac,    0, MacKeySize);
            Buffer.BlockCopy(material, KeySize + MacKeySize, verificador, 0, VerificadorSize);
            Array.Clear(material, 0, material.Length);
        }

        private static Aes CrearAes(byte[] clave)
        {
            var aes = Aes.Create();
            aes.KeySize = 128;
            aes.Mode    = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.Key     = clave;
            return aes;
        }

        public static void Cifrar(string rutaOrigen, string rutaDestino, string password)
            => CifrarAutenticado(rutaOrigen, rutaDestino, VersionAutenticada,
                   (byte[] s, out byte[] a, out byte[] m, out byte[] v) => DerivarClavesV2(password, s, out a, out m, out v));

        public static void CifrarConClaveEquipo(string rutaOrigen, string rutaDestino, byte[] claveEquipo)
            => CifrarAutenticado(rutaOrigen, rutaDestino, VersionClaveEquipo, DerivadorEquipo(claveEquipo));

        private static void CifrarAutenticado(string rutaOrigen, string rutaDestino, byte version, Derivador derivar)
        {
            byte[] salt = new byte[SaltSize];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(salt);

            derivar(salt, out byte[] claveAes, out byte[] claveMac, out byte[] verificador);
            try
            {
                using (var aes = CrearAes(claveAes))
                {
                    aes.GenerateIV();
                    using (var fsOut = new FileStream(rutaDestino, FileMode.Create, FileAccess.Write))
                    {
                        fsOut.Write(Magia, 0, Magia.Length);
                        fsOut.WriteByte(version);
                        fsOut.Write(salt,        0, salt.Length);
                        fsOut.Write(verificador, 0, verificador.Length);
                        fsOut.Write(aes.IV,      0, aes.IV.Length);
                        using (var encryptor = aes.CreateEncryptor())
                        using (var cs = new CryptoStream(fsOut, encryptor, CryptoStreamMode.Write))
                        using (var fsIn = new FileStream(rutaOrigen, FileMode.Open, FileAccess.Read))
                            fsIn.CopyTo(cs);
                    }
                }

                using (var fs = new FileStream(rutaDestino, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                using (var hmac = new HMACSHA256(claveMac))
                {
                    byte[] tag = hmac.ComputeHash(fs);
                    fs.Write(tag, 0, tag.Length);
                }
            }
            catch
            {
                BorrarSiExiste(rutaDestino);
                throw;
            }
            finally
            {
                Array.Clear(claveAes, 0, claveAes.Length);
                Array.Clear(claveMac, 0, claveMac.Length);
            }
        }

        public static FormatoArchivoCifrado Descifrar(string rutaOrigen, string rutaDestino, string password)
        {
            try
            {
                using (var fsIn = new FileStream(rutaOrigen, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    byte version = LeerVersion(fsIn);
                    if (version == VersionClaveEquipo)
                        throw new CryptographicException(
                            "Este backup se cifró con la clave del equipo (backup automático): se restaura sin contraseña.");
                    if (version == VersionAutenticada)
                    {
                        DescifrarAutenticado(fsIn, rutaDestino,
                            (byte[] s, out byte[] a, out byte[] m, out byte[] v) => DerivarClavesV2(password, s, out a, out m, out v),
                            "La contraseña del backup es incorrecta.");
                        return FormatoArchivoCifrado.V2Autenticado;
                    }

                    fsIn.Position = 0;
                    DescifrarV1(fsIn, rutaDestino, password);
                    return FormatoArchivoCifrado.V1SinAutenticacion;
                }
            }
            catch
            {
                BorrarSiExiste(rutaDestino);
                throw;
            }
        }

        public static void DescifrarConClaveEquipo(string rutaOrigen, string rutaDestino, byte[] claveEquipo)
        {
            try
            {
                using (var fsIn = new FileStream(rutaOrigen, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (LeerVersion(fsIn) != VersionClaveEquipo)
                        throw new CryptographicException("El archivo no es un backup cifrado con la clave del equipo.");
                    DescifrarAutenticado(fsIn, rutaDestino, DerivadorEquipo(claveEquipo),
                        "El backup se cifró con la clave de otro equipo: en este no se puede descifrar.");
                }
            }
            catch
            {
                BorrarSiExiste(rutaDestino);
                throw;
            }
        }

        public static bool UsaClaveEquipo(string ruta)
        {
            try
            {
                using (var fs = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    return LeerVersion(fs) == VersionClaveEquipo;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        private static byte LeerVersion(Stream s)
        {
            if (s.Length < Magia.Length + 1) return 0;
            byte[] cab = new byte[Magia.Length + 1];
            s.Position = 0;
            if (s.Read(cab, 0, cab.Length) != cab.Length) return 0;
            for (int i = 0; i < Magia.Length; i++)
                if (cab[i] != Magia[i]) return 0;
            byte v = cab[Magia.Length];
            return v == VersionAutenticada || v == VersionClaveEquipo ? v : (byte)0;
        }

        private static void DescifrarAutenticado(FileStream fsIn, string rutaDestino, Derivador derivar, string mensajeVerificador)
        {
            long largoCifrado = fsIn.Length - CabeceraV2 - MacSize;
            if (largoCifrado < 16 || largoCifrado % 16 != 0)
                throw new ArchivoCifradoAlteradoException("El archivo de backup está truncado o fue alterado.");

            fsIn.Position = Magia.Length + 1;
            byte[] salt        = LeerExacto(fsIn, SaltSize);
            byte[] verifLeido  = LeerExacto(fsIn, VerificadorSize);
            byte[] iv          = LeerExacto(fsIn, IvSize);

            derivar(salt, out byte[] claveAes, out byte[] claveMac, out byte[] verifEsperado);
            try
            {
                if (!IgualesTiempoConstante(verifLeido, verifEsperado))
                    throw new CryptographicException(mensajeVerificador);

                byte[] tagCalculado;
                fsIn.Position = 0;
                using (var hmac = new HMACSHA256(claveMac))
                {
                    long restante = fsIn.Length - MacSize;
                    byte[] buf = new byte[81920];
                    while (restante > 0)
                    {
                        int n = fsIn.Read(buf, 0, (int)Math.Min(buf.Length, restante));
                        if (n <= 0) throw new ArchivoCifradoAlteradoException("El archivo de backup está truncado.");
                        hmac.TransformBlock(buf, 0, n, null, 0);
                        restante -= n;
                    }
                    hmac.TransformFinalBlock(new byte[0], 0, 0);
                    tagCalculado = hmac.Hash;
                }
                byte[] tagLeido = LeerExacto(fsIn, MacSize);
                if (!IgualesTiempoConstante(tagLeido, tagCalculado))
                    throw new ArchivoCifradoAlteradoException(
                        "El archivo de backup fue alterado: la verificación de integridad (HMAC) no coincide.");

                using (var aes = CrearAes(claveAes))
                {
                    aes.IV = iv;
                    fsIn.Position = CabeceraV2;
                    using (var fsOut = new FileStream(rutaDestino, FileMode.Create, FileAccess.Write))
                    using (var decryptor = aes.CreateDecryptor())
                    using (var cs = new CryptoStream(fsOut, decryptor, CryptoStreamMode.Write))
                    {
                        long restante = largoCifrado;
                        byte[] buf = new byte[81920];
                        while (restante > 0)
                        {
                            int n = fsIn.Read(buf, 0, (int)Math.Min(buf.Length, restante));
                            if (n <= 0) throw new ArchivoCifradoAlteradoException("El archivo de backup está truncado.");
                            cs.Write(buf, 0, n);
                            restante -= n;
                        }
                        cs.FlushFinalBlock();
                    }
                }
            }
            finally
            {
                Array.Clear(claveAes, 0, claveAes.Length);
                Array.Clear(claveMac, 0, claveMac.Length);
            }
        }

        private static void DescifrarV1(Stream fsIn, string rutaDestino, string password)
        {
            byte[] salt = LeerExacto(fsIn, SaltSize);
            byte[] iv   = LeerExacto(fsIn, IvSize);

            using (var aes = CrearAes(DerivarClaveV1(password, salt)))
            {
                aes.IV = iv;
                using (var decryptor = aes.CreateDecryptor())
                using (var cs = new CryptoStream(fsIn, decryptor, CryptoStreamMode.Read))
                using (var fsOut = new FileStream(rutaDestino, FileMode.Create, FileAccess.Write))
                    cs.CopyTo(fsOut);
            }
        }

        private static bool IgualesTiempoConstante(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int dif = 0;
            for (int i = 0; i < a.Length; i++) dif |= a[i] ^ b[i];
            return dif == 0;
        }

        private static void BorrarSiExiste(string ruta)
        {
            try { if (File.Exists(ruta)) File.Delete(ruta); }
            catch { }
        }

        private static byte[] LeerExacto(Stream s, int n)
        {
            byte[] buf = new byte[n];
            int off = 0;
            while (off < n)
            {
                int r = s.Read(buf, off, n - off);
                if (r == 0) throw new CryptographicException("El archivo de backup es inválido o está dañado.");
                off += r;
            }
            return buf;
        }
    }
}
