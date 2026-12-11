using System.Security.Cryptography;

namespace Repositorio.Seguridad
{
    // Guarda las contraseñas con PBKDF2 (sal + hash), nunca en texto plano
    public static class HashPassword
    {
        public static string Crear(string password)
        {
            byte[] sal = RandomNumberGenerator.GetBytes(16);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, sal, 100_000, HashAlgorithmName.SHA256, 32);
            return $"{Convert.ToBase64String(sal)}:{Convert.ToBase64String(hash)}";
        }

        public static bool Verificar(string password, string guardado)
        {
            var partes = guardado.Split(':');
            if (partes.Length != 2) return false;
            byte[] sal = Convert.FromBase64String(partes[0]);
            byte[] hashGuardado = Convert.FromBase64String(partes[1]);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, sal, 100_000, HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(hash, hashGuardado);
        }
    }
}
