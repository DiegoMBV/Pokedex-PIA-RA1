using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BackendController.Configuracion;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BackendController.Services
{
    // Genera los tokens JWT (como el TokenService de los ejemplos de clase, pero con Options)
    public class TokenService
    {
        private readonly JwtOptions _jwt;

        public TokenService(IOptions<JwtOptions> opciones)
        {
            _jwt = opciones.Value;
        }

        public (string token, DateTime expira) GenerarToken(string usuario)
        {
            var clave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key));
            var credenciales = new SigningCredentials(clave, SecurityAlgorithms.HmacSha256);
            DateTime expira = DateTime.UtcNow.AddMinutes(_jwt.MinutosExpiracion);

            var claims = new[]
            {
                new Claim(ClaimTypes.Name, usuario),
                new Claim(JwtRegisteredClaimNames.Sub, usuario),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var token = new JwtSecurityToken(
                issuer: _jwt.Issuer,
                audience: _jwt.Audience,
                claims: claims,
                expires: expira,
                signingCredentials: credenciales);

            return (new JwtSecurityTokenHandler().WriteToken(token), expira);
        }
    }
}
