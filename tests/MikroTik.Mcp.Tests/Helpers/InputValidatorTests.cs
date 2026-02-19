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

    // --- ValidateAsNumber ---

    [Theory]
    [InlineData("0")]
    [InlineData("65000")]
    [InlineData("65535")]
    [InlineData("4294967295")]
    public void ValidateAsNumber_Valid_Returns_Null(string input)
    {
        Assert.Null(InputValidator.ValidateAsNumber(input, "as"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ValidateAsNumber_Empty_Returns_Error(string? input)
    {
        var result = InputValidator.ValidateAsNumber(input, "as");
        Assert.NotNull(result);
        Assert.Contains("cannot be empty", result);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("abc")]
    [InlineData("4294967296")]
    [InlineData("65000.1")]
    public void ValidateAsNumber_Invalid_Returns_Error(string input)
    {
        var result = InputValidator.ValidateAsNumber(input, "as");
        Assert.NotNull(result);
        Assert.Contains("not a valid AS number", result);
    }

    // --- ValidateBgpRole ---

    [Theory]
    [InlineData("ebgp")]
    [InlineData("ibgp")]
    [InlineData("ebgp-customer")]
    [InlineData("ebgp-peer")]
    [InlineData("ebgp-provider")]
    [InlineData("ebgp-rs")]
    [InlineData("ebgp-rs-client")]
    [InlineData("ibgp-rr")]
    public void ValidateBgpRole_Valid_Returns_Null(string input)
    {
        Assert.Null(InputValidator.ValidateBgpRole(input, "role"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void ValidateBgpRole_Empty_Returns_Error(string? input)
    {
        var result = InputValidator.ValidateBgpRole(input, "role");
        Assert.NotNull(result);
        Assert.Contains("cannot be empty", result);
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("bgp")]
    [InlineData("external")]
    public void ValidateBgpRole_Invalid_Returns_Error(string input)
    {
        var result = InputValidator.ValidateBgpRole(input, "role");
        Assert.NotNull(result);
        Assert.Contains("not a valid BGP role", result);
    }

    // --- ValidateBgpAfi ---

    [Theory]
    [InlineData("ip")]
    [InlineData("ipv6")]
    [InlineData("ip,ipv6")]
    [InlineData("vpnv4,vpnv6")]
    [InlineData("evpn")]
    [InlineData("l2vpn")]
    [InlineData("l2vpn-cisco")]
    public void ValidateBgpAfi_Valid_Returns_Null(string input)
    {
        Assert.Null(InputValidator.ValidateBgpAfi(input, "afi"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void ValidateBgpAfi_Empty_Returns_Error(string? input)
    {
        var result = InputValidator.ValidateBgpAfi(input, "afi");
        Assert.NotNull(result);
        Assert.Contains("cannot be empty", result);
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("ip,bad")]
    public void ValidateBgpAfi_Invalid_Returns_Error(string input)
    {
        var result = InputValidator.ValidateBgpAfi(input, "afi");
        Assert.NotNull(result);
        Assert.Contains("not a valid address family", result);
    }

    // --- ValidateNexthopChoice ---

    [Theory]
    [InlineData("default")]
    [InlineData("force-self")]
    [InlineData("propagate")]
    public void ValidateNexthopChoice_Valid_Returns_Null(string input)
    {
        Assert.Null(InputValidator.ValidateNexthopChoice(input, "nexthop"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void ValidateNexthopChoice_Empty_Returns_Error(string? input)
    {
        var result = InputValidator.ValidateNexthopChoice(input, "nexthop");
        Assert.NotNull(result);
        Assert.Contains("cannot be empty", result);
    }

    [Fact]
    public void ValidateNexthopChoice_Invalid_Returns_Error()
    {
        var result = InputValidator.ValidateNexthopChoice("invalid", "nexthop");
        Assert.NotNull(result);
        Assert.Contains("not a valid nexthop choice", result);
    }

    // --- ValidateDefaultOriginate ---

    [Theory]
    [InlineData("never")]
    [InlineData("always")]
    [InlineData("if-installed")]
    public void ValidateDefaultOriginate_Valid_Returns_Null(string input)
    {
        Assert.Null(InputValidator.ValidateDefaultOriginate(input, "originate"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void ValidateDefaultOriginate_Empty_Returns_Error(string? input)
    {
        var result = InputValidator.ValidateDefaultOriginate(input, "originate");
        Assert.NotNull(result);
        Assert.Contains("cannot be empty", result);
    }

    [Fact]
    public void ValidateDefaultOriginate_Invalid_Returns_Error()
    {
        var result = InputValidator.ValidateDefaultOriginate("invalid", "originate");
        Assert.NotNull(result);
        Assert.Contains("not a valid originate-default", result);
    }

    // --- ValidateOspfAreaId ---

    [Theory]
    [InlineData("0.0.0.0")]
    [InlineData("0.0.0.1")]
    [InlineData("10.0.0.0")]
    [InlineData("255.255.255.255")]
    public void ValidateOspfAreaId_Valid_Returns_Null(string input)
    {
        Assert.Null(InputValidator.ValidateOspfAreaId(input, "area-id"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ValidateOspfAreaId_Empty_Returns_Error(string? input)
    {
        var result = InputValidator.ValidateOspfAreaId(input, "area-id");
        Assert.NotNull(result);
        Assert.Contains("cannot be empty", result);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("0.0.0")]
    [InlineData("999.999.999.999")]
    [InlineData("1")]
    public void ValidateOspfAreaId_Invalid_Returns_Error(string input)
    {
        var result = InputValidator.ValidateOspfAreaId(input, "area-id");
        Assert.NotNull(result);
        Assert.Contains("not a valid OSPF area ID", result);
    }

    // --- ValidateOspfAreaType ---

    [Theory]
    [InlineData("default")]
    [InlineData("stub")]
    [InlineData("nssa")]
    [InlineData("Stub")]
    [InlineData("NSSA")]
    public void ValidateOspfAreaType_Valid_Returns_Null(string input)
    {
        Assert.Null(InputValidator.ValidateOspfAreaType(input, "type"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void ValidateOspfAreaType_Empty_Returns_Error(string? input)
    {
        var result = InputValidator.ValidateOspfAreaType(input, "type");
        Assert.NotNull(result);
        Assert.Contains("cannot be empty", result);
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("backbone")]
    [InlineData("totally-stubby")]
    public void ValidateOspfAreaType_Invalid_Returns_Error(string input)
    {
        var result = InputValidator.ValidateOspfAreaType(input, "type");
        Assert.NotNull(result);
        Assert.Contains("not a valid OSPF area type", result);
    }

    // --- ValidateOspfNetworkType ---

    [Theory]
    [InlineData("broadcast")]
    [InlineData("nbma")]
    [InlineData("ptp")]
    [InlineData("ptmp")]
    [InlineData("ptp-unnumbered")]
    [InlineData("virtual-link")]
    [InlineData("Broadcast")]
    public void ValidateOspfNetworkType_Valid_Returns_Null(string input)
    {
        Assert.Null(InputValidator.ValidateOspfNetworkType(input, "type"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void ValidateOspfNetworkType_Empty_Returns_Error(string? input)
    {
        var result = InputValidator.ValidateOspfNetworkType(input, "type");
        Assert.NotNull(result);
        Assert.Contains("cannot be empty", result);
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("point-to-point")]
    [InlineData("multicast")]
    public void ValidateOspfNetworkType_Invalid_Returns_Error(string input)
    {
        var result = InputValidator.ValidateOspfNetworkType(input, "type");
        Assert.NotNull(result);
        Assert.Contains("not a valid OSPF network type", result);
    }

    // --- ValidateOspfAuth ---

    [Theory]
    [InlineData("simple")]
    [InlineData("md5")]
    [InlineData("sha1")]
    [InlineData("sha256")]
    [InlineData("sha384")]
    [InlineData("sha512")]
    [InlineData("MD5")]
    public void ValidateOspfAuth_Valid_Returns_Null(string input)
    {
        Assert.Null(InputValidator.ValidateOspfAuth(input, "auth"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void ValidateOspfAuth_Empty_Returns_Error(string? input)
    {
        var result = InputValidator.ValidateOspfAuth(input, "auth");
        Assert.NotNull(result);
        Assert.Contains("cannot be empty", result);
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("none")]
    [InlineData("hmac")]
    public void ValidateOspfAuth_Invalid_Returns_Error(string input)
    {
        var result = InputValidator.ValidateOspfAuth(input, "auth");
        Assert.NotNull(result);
        Assert.Contains("not a valid OSPF auth method", result);
    }

    // --- ValidateOspfVersion ---

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void ValidateOspfVersion_Valid_Returns_Null(int input)
    {
        Assert.Null(InputValidator.ValidateOspfVersion(input, "version"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(-1)]
    public void ValidateOspfVersion_Invalid_Returns_Error(int input)
    {
        var result = InputValidator.ValidateOspfVersion(input, "version");
        Assert.NotNull(result);
        Assert.Contains("not a valid OSPF version", result);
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
