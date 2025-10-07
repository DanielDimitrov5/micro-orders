using System.Net.Http.Headers;
using System.Text;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;

public class InternalTokenHandler : DelegatingHandler
{
    private readonly string issuer = "micro.auth";
    private readonly string audience = "micro.services";
    private readonly SymmetricSecurityKey key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("ThisIsA_DEV_Only_Key_ChangeMe_Soon_1234567890"));
    private readonly string svc;

    public InternalTokenHandler(string targetService)
    {
        this.svc = targetService;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        DateTime now = DateTime.UtcNow;
        Claim[] claims = [new Claim("svc", "orders")];
        SigningCredentials creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        JwtSecurityToken token = new JwtSecurityToken(issuer, audience, claims, now, now.AddMinutes(5), creds);
        string jwt = new JwtSecurityTokenHandler().WriteToken(token);

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
        return base.SendAsync(request, cancellationToken);
    }
}
