using Yarp.ReverseProxy;
using Yarp.ReverseProxy.Transforms;
using System.Threading.Tasks;  
using System.Net.Http.Headers;


WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

string issuer = "micro.auth";
string audience = "micro.services";
string key = "ThisIsA_DEV_Only_Key_ChangeMe_Soon_1234567890";

builder.Services.AddSingleton(new TokenIssuer(issuer, audience, key));

builder.Services
    .AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddTransforms(context =>
    {
        TokenIssuer issuerSvc = context.Services.GetRequiredService<TokenIssuer>();
        string svc = context.Cluster?.ClusterId switch
        {
            "products-cluster" => "products",
            "customers-cluster" => "customers",
            "orders-cluster" => "orders",
            "inventory-cluster" => "inventory",
            _ => "unknown"
        };

        context.AddRequestTransform(transformContext =>
        {
            string token = issuerSvc.Issue(svc);

            Console.WriteLine(token);

            transformContext.ProxyRequest.Headers.Remove("Authorization");
            transformContext.ProxyRequest.Headers.Add("Authorization", $"Bearer {token}");
            return ValueTask.CompletedTask;
        });
    });

WebApplication app = builder.Build();

app.MapGet("/", () => Results.Ok(new { ok = true }));

app.MapGet("/healthz", () => Results.Ok("ok"));


app.MapReverseProxy();

app.Run();
