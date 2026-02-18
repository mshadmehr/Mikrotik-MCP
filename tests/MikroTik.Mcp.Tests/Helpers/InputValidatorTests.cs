using MikroTik.Mcp.Helpers;

namespace MikroTik.Mcp.Tests.Helpers;

public class InputValidatorTests
{
    // --- ValidateIpAddress ---

    [Theory]
    [InlineData("192.168.1.1")]
    [InlineData("10.0.0.1")]
    [InlineData("255.255.255.255")]
    [InlineData("0.0.0.0")]
    public void ValidateIpAddress_Valid_Returns_Null(string input)
    {
        Assert.Null(InputValidator.ValidateIpAddress(input, "address"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ValidateIpAddress_Empty_Returns_Error(string? input)
    {
        var result = InputValidator.ValidateIpAddress(input, "address");
        Assert.NotNull(result);
        Assert.Contains("cannot be empty", result);
    }

    [Theory]
    [InlineData("999.999.999.999")]
    [InlineData("abc")]
    [InlineData("192.168.1")]
    [InlineData("192.168.1.1.1")]
    public void ValidateIpAddress_Invalid_Returns_Error(string input)
    {
        var result = InputValidator.ValidateIpAddress(input, "address");
        Assert.NotNull(result);
        Assert.Contains("not a valid IPv4", result);
    }

    [Fact]
    public void ValidateIpAddress_Cidr_Returns_Error()
    {
        var result = InputValidator.ValidateIpAddress("192.168.1.0/24", "address");
        Assert.NotNull(result);
        Assert.Contains("without prefix", result);
    }

    // --- ValidateCidr ---

    [Theory]
    [InlineData("192.168.1.0/24")]
    [InlineData("10.0.0.0/8")]
    [InlineData("172.16.0.0/12")]
    [InlineData("0.0.0.0/0")]
    [InlineData("192.168.1.1/32")]
    public void ValidateCidr_Valid_Returns_Null(string input)
    {
        Assert.Null(InputValidator.ValidateCidr(input, "address"));
    }

    [Theory]
    [InlineData("192.168.1.1")]
    [InlineData("10.0.0.0/33")]
    [InlineData("10.0.0.0/-1")]
    [InlineData("999.0.0.0/24")]
    [InlineData("abc/24")]
    public void ValidateCidr_Invalid_Returns_Error(string input)
    {
        var result = InputValidator.ValidateCidr(input, "address");
        Assert.NotNull(result);
    }

    // --- ValidateIpOrCidr ---

    [Theory]
    [InlineData("192.168.1.1")]
    [InlineData("10.0.0.0/8")]
    public void ValidateIpOrCidr_Valid_Returns_Null(string input)
    {
        Assert.Null(InputValidator.ValidateIpOrCidr(input, "address"));
    }

    [Theory]
    [InlineData("not-an-ip")]
    [InlineData("999.0.0.0/99")]
    public void ValidateIpOrCidr_Invalid_Returns_Error(string input)
    {
        Assert.NotNull(InputValidator.ValidateIpOrCidr(input, "address"));
    }

    // --- ValidateMacAddress ---

    [Theory]
    [InlineData("AA:BB:CC:DD:EE:FF")]
    [InlineData("aa:bb:cc:dd:ee:ff")]
    [InlineData("00:11:22:33:44:55")]
    [InlineData("AA-BB-CC-DD-EE-FF")]
    public void ValidateMacAddress_Valid_Returns_Null(string input)
    {
        Assert.Null(InputValidator.ValidateMacAddress(input, "mac-address"));
    }

    [Theory]
    [InlineData("not-a-mac")]
    [InlineData("AA:BB:CC:DD:EE")]
    [InlineData("AA:BB:CC:DD:EE:GG")]
    [InlineData("AABBCCDDEEFF")]
    [InlineData(null)]
    public void ValidateMacAddress_Invalid_Returns_Error(string? input)
    {
        Assert.NotNull(InputValidator.ValidateMacAddress(input, "mac-address"));
    }

    // --- ValidateInterfaceName ---

    [Theory]
    [InlineData("ether1")]
    [InlineData("bridge1")]
    [InlineData("wlan1")]
    [InlineData("sfp-sfpplus1")]
    [InlineData("vlan100")]
    [InlineData("lo0")]
    public void ValidateInterfaceName_Valid_Returns_Null(string input)
    {
        Assert.Null(InputValidator.ValidateInterfaceName(input, "interface"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("has space")]
    [InlineData("has@symbol")]
    public void ValidateInterfaceName_Invalid_Returns_Error(string? input)
    {
        Assert.NotNull(InputValidator.ValidateInterfaceName(input, "interface"));
    }

    [Fact]
    public void ValidateInterfaceName_TooLong_Returns_Error()
    {
        var input = new string('a', 65);
        Assert.NotNull(InputValidator.ValidateInterfaceName(input, "interface"));
    }

    // --- ValidatePortNumber ---

    [Theory]
    [InlineData(1)]
    [InlineData(80)]
    [InlineData(443)]
    [InlineData(8728)]
    [InlineData(65535)]
    public void ValidatePortNumber_Valid_Returns_Null(int input)
    {
        Assert.Null(InputValidator.ValidatePortNumber(input, "port"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(65536)]
    [InlineData(99999)]
    public void ValidatePortNumber_Invalid_Returns_Error(int input)
    {
        Assert.NotNull(InputValidator.ValidatePortNumber(input, "port"));
    }

    // --- ValidatePortRange ---

    [Theory]
    [InlineData("80")]
    [InlineData("443")]
    [InlineData("8000-9000")]
    [InlineData("80,443,8080")]
    [InlineData("1024-65535")]
    public void ValidatePortRange_Valid_Returns_Null(string input)
    {
        Assert.Null(InputValidator.ValidatePortRange(input, "dst-port"));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("65536")]
    [InlineData("abc")]
    [InlineData("9000-8000")]
    [InlineData(null)]
    public void ValidatePortRange_Invalid_Returns_Error(string? input)
    {
        Assert.NotNull(InputValidator.ValidatePortRange(input, "dst-port"));
    }

    // --- ValidateApiCommandPath ---

    [Theory]
    [InlineData("/ip/address/print")]
    [InlineData("/system/identity/print")]
    [InlineData("/ip/firewall/filter/add")]
    [InlineData("/interface/ethernet/print")]
    public void ValidateApiCommandPath_Valid_Returns_Null(string input)
    {
        Assert.Null(InputValidator.ValidateApiCommandPath(input, "command"));
    }

    [Theory]
    [InlineData("ip/address/print")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("/ip/address/PRINT")]
    [InlineData("/ip address/print")]
    public void ValidateApiCommandPath_Invalid_Returns_Error(string? input)
    {
        Assert.NotNull(InputValidator.ValidateApiCommandPath(input, "command"));
    }

    // --- ValidateFirewallChain ---

    [Theory]
    [InlineData("input")]
    [InlineData("forward")]
    [InlineData("output")]
    [InlineData("my-custom-chain")]
    public void ValidateFirewallChain_Valid_Returns_Null(string input)
    {
        Assert.Null(InputValidator.ValidateFirewallChain(input, "chain"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("chain with spaces")]
    public void ValidateFirewallChain_Invalid_Returns_Error(string? input)
    {
        Assert.NotNull(InputValidator.ValidateFirewallChain(input, "chain"));
    }

    // --- ValidateFirewallAction ---

    [Theory]
    [InlineData("accept")]
    [InlineData("drop")]
    [InlineData("reject")]
    [InlineData("log")]
    [InlineData("Accept")]
    public void ValidateFirewallAction_Valid_Returns_Null(string input)
    {
        Assert.Null(InputValidator.ValidateFirewallAction(input, "action"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("invalid-action")]
    public void ValidateFirewallAction_Invalid_Returns_Error(string? input)
    {
        Assert.NotNull(InputValidator.ValidateFirewallAction(input, "action"));
    }

    // --- ValidateNatAction ---

    [Theory]
    [InlineData("masquerade")]
    [InlineData("dst-nat")]
    [InlineData("src-nat")]
    [InlineData("redirect")]
    public void ValidateNatAction_Valid_Returns_Null(string input)
    {
        Assert.Null(InputValidator.ValidateNatAction(input, "action"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("invalid")]
    public void ValidateNatAction_Invalid_Returns_Error(string? input)
    {
        Assert.NotNull(InputValidator.ValidateNatAction(input, "action"));
    }

    // --- ValidateProtocol ---

    [Theory]
    [InlineData("tcp")]
    [InlineData("udp")]
    [InlineData("icmp")]
    [InlineData("gre")]
    [InlineData("6")]
    [InlineData("17")]
    public void ValidateProtocol_Valid_Returns_Null(string input)
    {
        Assert.Null(InputValidator.ValidateProtocol(input, "protocol"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("bogus")]
    [InlineData("256")]
    [InlineData("-1")]
    public void ValidateProtocol_Invalid_Returns_Error(string? input)
    {
        Assert.NotNull(InputValidator.ValidateProtocol(input, "protocol"));
    }

    // --- ValidateHost ---

    [Theory]
    [InlineData("192.168.1.1")]
    [InlineData("10.0.0.1")]
    [InlineData("router1")]
    [InlineData("my-router.local")]
    [InlineData("mikrotik.example.com")]
    public void ValidateHost_Valid_Returns_Null(string input)
    {
        Assert.Null(InputValidator.ValidateHost(input, "host"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("has space")]
    [InlineData("-invalid")]
    public void ValidateHost_Invalid_Returns_Error(string? input)
    {
        Assert.NotNull(InputValidator.ValidateHost(input, "host"));
    }

    // --- ValidateMangleAction ---

    [Theory]
    [InlineData("accept")]
    [InlineData("mark-connection")]
    [InlineData("mark-packet")]
    [InlineData("mark-routing")]
    [InlineData("passthrough")]
    [InlineData("log")]
    [InlineData("jump")]
    [InlineData("Mark-Connection")]
    public void ValidateMangleAction_Valid_Returns_Null(string input)
    {
        Assert.Null(InputValidator.ValidateMangleAction(input, "action"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("invalid-action")]
    [InlineData("drop")]
    public void ValidateMangleAction_Invalid_Returns_Error(string? input)
    {
        Assert.NotNull(InputValidator.ValidateMangleAction(input, "action"));
    }

    // --- ValidateAddressListName ---

    [Theory]
    [InlineData("blocklist")]
    [InlineData("my-list")]
    [InlineData("whitelist_v2")]
    [InlineData("Banned")]
    public void ValidateAddressListName_Valid_Returns_Null(string input)
    {
        Assert.Null(InputValidator.ValidateAddressListName(input, "list"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("has space")]
    [InlineData("123starts-with-number")]
    [InlineData("list@name")]
    public void ValidateAddressListName_Invalid_Returns_Error(string? input)
    {
        Assert.NotNull(InputValidator.ValidateAddressListName(input, "list"));
    }

    [Fact]
    public void ValidateAddressListName_TooLong_Returns_Error()
    {
        var input = "a" + new string('b', 64);
        Assert.NotNull(InputValidator.ValidateAddressListName(input, "list"));
    }

    // --- ValidateRoutingMark ---

    [Theory]
    [InlineData("to_vpn")]
    [InlineData("main")]
    [InlineData("isp-backup")]
    [InlineData("VPN_mark")]
    public void ValidateRoutingMark_Valid_Returns_Null(string input)
    {
        Assert.Null(InputValidator.ValidateRoutingMark(input, "routing-mark"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("has space")]
    [InlineData("123numeric")]
    [InlineData("mark@bad")]
    public void ValidateRoutingMark_Invalid_Returns_Error(string? input)
    {
        Assert.NotNull(InputValidator.ValidateRoutingMark(input, "routing-mark"));
    }

    [Fact]
    public void ValidateRoutingMark_TooLong_Returns_Error()
    {
        var input = "a" + new string('b', 64);
        Assert.NotNull(InputValidator.ValidateRoutingMark(input, "routing-mark"));
    }

    // --- ValidateAll ---

    [Fact]
    public void ValidateAll_All_Null_Returns_Null()
    {
        Assert.Null(InputValidator.ValidateAll(null, null, null));
    }

    [Fact]
    public void ValidateAll_Returns_First_Error()
    {
        var result = InputValidator.ValidateAll(null, "first error", "second error");
        Assert.Equal("first error", result);
    }
}
