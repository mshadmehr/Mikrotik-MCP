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
            ["MIKROTIK__Routers__0__ValidateCertificate"] = "false",
            ["MIKROTIK__Routers__0__Username"] = "api",
        }, () =>
        {
            var router = Assert.Single(Bind().Routers);
            Assert.Equal("office", router.Name);
            Assert.Equal("192.0.2.10", router.Host);
            Assert.Equal(8728, router.Port);
            Assert.False(router.UseSsl);
            Assert.False(router.ValidateCertificate);
            Assert.Equal("api", router.Username);
        });
    }

    [Fact]
    public void Routers_Validate_Certificates_Unless_Configured_Otherwise()
    {
        WithEnv(new() { ["MIKROTIK__Routers__0__Host"] = "192.0.2.12" }, () =>
        {
            var router = Assert.Single(Bind().Routers);
            Assert.True(router.UseSsl);
            Assert.True(router.ValidateCertificate);
        });
    }

    private static void WithRoutersFile(string json, Action body)
    {
        var path = Path.Combine(Path.GetTempPath(), $"mikrotik-routers-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, json);
        try
        {
            WithEnv(new() { [ConfigurationSetup.RoutersFileVariable] = path }, body);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Routers_File_Configures_Routers()
    {
        WithRoutersFile("""
            {
              "MikroTik": {
                "CommandTimeoutMs": 5000,
                "Routers": [
                  { "Name": "office", "Host": "192.0.2.20", "Username": "api", "Password": "pw" },
                  { "Name": "lab", "Host": "192.0.2.21", "Port": 8728, "UseSsl": false },
                  { "Name": "selfsigned", "Host": "192.0.2.22", "ValidateCertificate": false }
                ]
              }
            }
            """, () =>
        {
            var options = Bind();
            Assert.Equal(5000, options.CommandTimeoutMs);
            Assert.Collection(options.Routers,
                office =>
                {
                    Assert.Equal(("office", "192.0.2.20", 8729, "api", "pw"),
                        (office.Name, office.Host, office.Port, office.Username, office.Password));
                    Assert.True(office.UseSsl);
                    Assert.True(office.ValidateCertificate);
                },
                lab =>
                {
                    Assert.Equal(("lab", 8728), (lab.Name, lab.Port));
                    Assert.False(lab.UseSsl);
                },
                selfSigned =>
                {
                    Assert.Equal("selfsigned", selfSigned.Name);
                    Assert.True(selfSigned.UseSsl);
                    Assert.False(selfSigned.ValidateCertificate);
                });
        });
    }

    [Fact]
    public void Environment_Variables_Override_The_Routers_File()
    {
        // Lets the mounted file hold everything but the password, which comes from the environment.
        WithRoutersFile("""{ "MikroTik": { "Routers": [ { "Name": "office", "Host": "192.0.2.20", "Password": "from-file" } ] } }""", () =>
            WithEnv(new() { ["MIKROTIK__Routers__0__Password"] = "from-env" }, () =>
            {
                var router = Assert.Single(Bind().Routers);
                Assert.Equal("office", router.Name);
                Assert.Equal("from-env", router.Password);
            }));
    }

    [Fact]
    public void Missing_Routers_File_Is_Ignored()
    {
        WithEnv(new()
        {
            [ConfigurationSetup.RoutersFileVariable] = Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}", "routers.json"),
        }, () => Assert.Empty(Bind().Routers));
    }

    [Fact]
    public void Routers_File_Defaults_To_The_Application_Directory_And_Resolves_Relative_Paths_There()
    {
        WithEnv(new() { [ConfigurationSetup.RoutersFileVariable] = "" }, () =>
            Assert.Equal(Path.Combine(AppContext.BaseDirectory, "routers.json"), ConfigurationSetup.GetRoutersFilePath()));

        WithEnv(new() { [ConfigurationSetup.RoutersFileVariable] = "conf/my-routers.json" }, () =>
            Assert.Equal(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "conf", "my-routers.json")),
                ConfigurationSetup.GetRoutersFilePath()));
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
