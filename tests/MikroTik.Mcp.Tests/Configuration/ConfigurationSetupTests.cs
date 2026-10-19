using Microsoft.Extensions.Configuration;
using MikroTik.Mcp.Configuration;

namespace MikroTik.Mcp.Tests.Configuration;

/// <summary>Environment variables are process-wide, so these tests must not run in parallel with each other.</summary>
[Collection("EnvironmentVariables")]
public class ConfigurationSetupTests
{
    private static MikroTikOptions Bind()
    {
        var config = new ConfigurationBuilder().AddMikroTikSources().Build();
        return config.GetSection(MikroTikOptions.SectionName).Get<MikroTikOptions>()!;
    }

    private static void WithEnv(Dictionary<string, string> vars, Action body)
    {
        foreach (var (k, v) in vars) Environment.SetEnvironmentVariable(k, v);
        try { body(); }
        finally { foreach (var k in vars.Keys) Environment.SetEnvironmentVariable(k, null); }
    }

    [Fact]
    public void Documented_Double_Underscore_Variables_Configure_A_Router()
    {
        WithEnv(new()
        {
            ["MIKROTIK__Routers__0__Name"] = "office",
            ["MIKROTIK__Routers__0__Host"] = "192.0.2.10",
            ["MIKROTIK__Routers__0__Port"] = "8728",
            ["MIKROTIK__Routers__0__UseSsl"] = "false",
            ["MIKROTIK__Routers__0__Username"] = "api",
        }, () =>
        {
            var router = Assert.Single(Bind().Routers);
            Assert.Equal("office", router.Name);
            Assert.Equal("192.0.2.10", router.Host);
            Assert.Equal(8728, router.Port);
            Assert.False(router.UseSsl);
            Assert.Equal("api", router.Username);
        });
    }

    [Fact]
    public void Legacy_Prefixed_Variables_Still_Work()
    {
        WithEnv(new()
        {
            ["MIKROTIK_MikroTik__Routers__0__Name"] = "legacy",
            ["MIKROTIK_MikroTik__Routers__0__Host"] = "192.0.2.11",
        }, () =>
        {
            var router = Assert.Single(Bind().Routers);
            Assert.Equal("legacy", router.Name);
            Assert.Equal("192.0.2.11", router.Host);
        });
    }

    [Fact]
    public void Timeouts_Can_Be_Set_From_Environment()
    {
        WithEnv(new()
        {
            ["MIKROTIK__CommandTimeoutMs"] = "1234",
            ["MIKROTIK__ConnectionTimeoutMs"] = "4321",
        }, () =>
        {
            var options = Bind();
            Assert.Equal(1234, options.CommandTimeoutMs);
            Assert.Equal(4321, options.ConnectionTimeoutMs);
        });
    }
}
