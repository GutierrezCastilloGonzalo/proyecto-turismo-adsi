using Auth.Application.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using TourismHub.Api;

namespace Auth.UnitTests;

public sealed class AuthHardeningTests
{
    [Fact]
    public void LegacySessionBearer_EsFalsoPorDefecto()
    {
        Assert.False(new AuthOptions().AllowLegacySessionBearer);
    }

    [Fact]
    public void LegacySessionBearer_SePuedeActivarSoloExplicito()
    {
        var options = new AuthOptions { AllowLegacySessionBearer = true };
        Assert.True(options.AllowLegacySessionBearer);
    }

    [Fact]
    public void RequireCsrf_FueEliminado_DeAuthOptions()
    {
        // Flag muerto (0 consumidores en C#): no debe reaparecer sin consumidor real.
        Assert.Null(typeof(AuthOptions).GetProperty("RequireCsrf"));
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void Cors_SinOrigenes_EnProdLike_Lanza(string environment)
    {
        var configuration = new ConfigurationBuilder().Build();
        var ex = Assert.Throws<InvalidOperationException>(() =>
            CorsPolicy.ResolveAllowedOrigins(configuration, Env(environment))
        );
        Assert.Contains("Cors:AllowedOrigins", ex.Message);
    }

    [Fact]
    public void Cors_SinOrigenes_EnDevelopment_MantieneFallback()
    {
        var configuration = new ConfigurationBuilder().Build();
        var origins = CorsPolicy.ResolveAllowedOrigins(
            configuration,
            Env(Environments.Development)
        );
        Assert.Empty(origins);
    }

    [Fact]
    public void Cors_ConOrigenes_EnProduction_NoLanza()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Cors:AllowedOrigins:0"] = "https://app.example.com",
                }
            )
            .Build();
        var origins = CorsPolicy.ResolveAllowedOrigins(configuration, Env(Environments.Production));
        Assert.Equal(["https://app.example.com"], origins);
    }

    private static IHostEnvironment Env(string name) => new FakeEnv(name);

    private sealed class FakeEnv(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "Auth.UnitTests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
