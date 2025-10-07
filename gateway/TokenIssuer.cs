using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

public class TokenIssuer
{
    private readonly string issuer;
    private readonly string audience;
    private readonly SymmetricSecurityKey key;

    public TokenIssuer(string issuer, string audience, string secret)
    {
        this.issuer = issuer;
        this.audience = audience;
        this.key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
    }

    public string Issue(string serviceName)
    {
        DateTime now = DateTime.UtcNow;
        Claim[] claims =
        [
            new Claim("svc", serviceName),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        ];

        SigningCredentials creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        JwtSecurityToken token = new JwtSecurityToken(
            issuer,
            audience,
            claims,
            now,
            now.AddMinutes(5),
            creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
