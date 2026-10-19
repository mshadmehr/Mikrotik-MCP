using System.Net;
using System.Text.RegularExpressions;

namespace MikroTik.Mcp.Helpers;

/// <summary>
/// Validates user input for MCP tool parameters before sending to RouterOS.
/// Returns null on success, or an error message string on validation failure.
/// </summary>
public static partial class InputValidator
{
    /// <summary>
    /// Validates a single IPv4 address (e.g., "192.168.1.1").
    /// </summary>
    public static string? ValidateIpAddress(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty.";

        // Reject if it has a CIDR prefix (check before TryParse which would fail on '/')
        if (value.Contains('/'))
            return $"{paramName} '{value}' should be a plain IP address without prefix length. Use CIDR format parameter for address/prefix.";

        // Must have exactly 4 octets (IPAddress.TryParse is too lenient — accepts "192.168.1")
        if (value.Split('.').Length != 4)
            return $"{paramName} '{value}' is not a valid IPv4 address (expected format: 192.168.1.1).";

        if (!IPAddress.TryParse(value, out var addr) || addr.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
            return $"{paramName} '{value}' is not a valid IPv4 address (expected format: 192.168.1.1).";

        return null;
    }

    /// <summary>
    /// Validates an IPv4 CIDR address (e.g., "192.168.1.0/24").
    /// </summary>
    public static string? ValidateCidr(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty.";

        var parts = value.Split('/');
        if (parts.Length != 2)
            return $"{paramName} '{value}' is not valid CIDR notation (expected format: 192.168.1.0/24).";

        if (!IPAddress.TryParse(parts[0], out var addr) || addr.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
            return $"{paramName} '{value}' has an invalid IP address part.";

        if (!int.TryParse(parts[1], System.Globalization.CultureInfo.InvariantCulture, out var prefix) || prefix < 0 || prefix > 32)
            return $"{paramName} '{value}' has an invalid prefix length (must be 0-32).";

        return null;
    }

    /// <summary>
    /// Validates an IP address that can be either plain or CIDR.
    /// </summary>
    public static string? ValidateIpOrCidr(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty.";

        return value.Contains('/')
            ? ValidateCidr(value, paramName)
            : ValidateIpAddress(value, paramName);
    }

    /// <summary>
    /// Validates a MAC address (e.g., "AA:BB:CC:DD:EE:FF" or "AA-BB-CC-DD-EE-FF").
    /// </summary>
    public static string? ValidateMacAddress(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty.";

        if (!MacAddressRegex().IsMatch(value))
            return $"{paramName} '{value}' is not a valid MAC address (expected format: AA:BB:CC:DD:EE:FF).";

        return null;
    }

    /// <summary>
    /// Validates an interface name (non-empty, reasonable characters).
    /// </summary>
    public static string? ValidateInterfaceName(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty.";

        if (value.Length > 64)
            return $"{paramName} '{value}' is too long (max 64 characters).";

        if (!InterfaceNameRegex().IsMatch(value))
            return $"{paramName} '{value}' contains invalid characters (only letters, digits, hyphens, underscores, and dots allowed).";

        return null;
    }

    /// <summary>
    /// Validates a TCP/UDP port number (1-65535).
    /// </summary>
    public static string? ValidatePortNumber(int value, string paramName)
    {
        if (value < 1 || value > 65535)
            return $"{paramName} {value} is out of range (must be 1-65535).";

        return null;
    }

    /// <summary>
    /// Validates a port or port range string (e.g., "80", "8000-9000", "80,443,8080").
    /// </summary>
    public static string? ValidatePortRange(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty.";

        // RouterOS supports: single port, range (80-443), comma-separated (80,443,8080)
        foreach (var part in value.Split(',', StringSplitOptions.TrimEntries))
        {
            if (part.Contains('-'))
            {
                var range = part.Split('-');
                if (range.Length != 2 ||
                    !int.TryParse(range[0], System.Globalization.CultureInfo.InvariantCulture, out var lo) ||
                    !int.TryParse(range[1], System.Globalization.CultureInfo.InvariantCulture, out var hi) ||
                    lo < 1 || hi > 65535 || lo >= hi)
                {
                    return $"{paramName} '{part}' is not a valid port range (expected format: 1024-65535).";
                }
            }
            else
            {
                if (!int.TryParse(part, System.Globalization.CultureInfo.InvariantCulture, out var port) || port < 1 || port > 65535)
                    return $"{paramName} '{part}' is not a valid port number (must be 1-65535).";
            }
        }

        return null;
    }

    /// <summary>
    /// Validates a RouterOS API command path (e.g., "/ip/address/print").
    /// </summary>
    public static string? ValidateApiCommandPath(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty.";

        if (!value.StartsWith('/'))
            return $"{paramName} '{value}' must start with '/' (e.g., /ip/address/print).";

        if (!ApiCommandPathRegex().IsMatch(value))
            return $"{paramName} '{value}' contains invalid characters (only lowercase letters, digits, hyphens, and '/' separators allowed).";

        return null;
    }

    /// <summary>
    /// Validates a firewall chain name.
    /// </summary>
    public static string? ValidateFirewallChain(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty.";

        // RouterOS allows custom chains, so just check for reasonable characters
        if (!ChainNameRegex().IsMatch(value))
            return $"{paramName} '{value}' contains invalid characters (only letters, digits, hyphens, and underscores allowed).";

        return null;
    }

    /// <summary>
    /// Validates a firewall action.
    /// </summary>
    public static string? ValidateFirewallAction(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty.";

        var validActions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "accept", "drop", "reject", "log", "passthrough", "tarpit",
            "add-dst-to-address-list", "add-src-to-address-list",
            "fasttrack-connection", "jump", "return"
        };

        if (!validActions.Contains(value))
            return $"{paramName} '{value}' is not a recognized firewall action. Valid actions: {string.Join(", ", validActions.Order())}.";

        return null;
    }

    /// <summary>
    /// Validates a NAT action.
    /// </summary>
    public static string? ValidateNatAction(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty.";

        var validActions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "accept", "dst-nat", "jump", "log", "masquerade", "netmap",
            "passthrough", "redirect", "return", "same", "src-nat"
        };

        if (!validActions.Contains(value))
            return $"{paramName} '{value}' is not a recognized NAT action. Valid actions: {string.Join(", ", validActions.Order())}.";

        return null;
    }

    /// <summary>
    /// Validates a protocol name.
    /// </summary>
    public static string? ValidateProtocol(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty.";

        var validProtocols = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "tcp", "udp", "icmp", "gre", "ipip", "esp", "ah",
            "ospf", "igmp", "ipencap", "ipsec-ah", "ipsec-esp",
            "pim", "vrrp", "sctp", "udp-lite"
        };

        // Also accept numeric protocol numbers (0-255)
        if (int.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, out var num))
        {
            if (num < 0 || num > 255)
                return $"{paramName} protocol number {num} is out of range (must be 0-255).";
            return null;
        }

        if (!validProtocols.Contains(value))
            return $"{paramName} '{value}' is not a recognized protocol. Common protocols: tcp, udp, icmp, gre.";

        return null;
    }

    /// <summary>
    /// Validates a hostname or IP address (for connection/diagnostic targets).
    /// </summary>
    public static string? ValidateHost(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty.";

        // Accept IP addresses
        if (IPAddress.TryParse(value, out _))
            return null;

        // Accept valid hostnames
        if (!HostnameRegex().IsMatch(value))
            return $"{paramName} '{value}' is not a valid hostname or IP address.";

        return null;
    }

    /// <summary>
    /// Validates a firewall mangle action.
    /// </summary>
    public static string? ValidateMangleAction(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty.";

        var validActions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "accept", "add-dst-to-address-list", "add-src-to-address-list",
            "change-dscp", "change-mss", "change-ttl", "clear-df",
            "fasttrack-connection", "jump", "log", "mark-connection",
            "mark-packet", "mark-routing", "passthrough", "return",
            "set-priority", "sniff-pc", "sniff-tzsp", "strip-ipv4-options"
        };

        if (!validActions.Contains(value))
            return $"{paramName} '{value}' is not a recognized mangle action. Valid actions: {string.Join(", ", validActions.Order())}.";

        return null;
    }

    /// <summary>
    /// Validates a firewall address list name (alphanumeric, hyphens, underscores).
    /// </summary>
    public static string? ValidateAddressListName(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty.";

        if (value.Length > 64)
            return $"{paramName} '{value}' is too long (max 64 characters).";

        if (!AddressListNameRegex().IsMatch(value))
            return $"{paramName} '{value}' contains invalid characters (only letters, digits, hyphens, and underscores allowed).";

        return null;
    }

    /// <summary>
    /// Validates a routing mark name (alphanumeric, hyphens, underscores).
    /// </summary>
    public static string? ValidateRoutingMark(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty.";

        if (value.Length > 64)
            return $"{paramName} '{value}' is too long (max 64 characters).";

        if (!RoutingMarkRegex().IsMatch(value))
            return $"{paramName} '{value}' contains invalid characters (only letters, digits, hyphens, and underscores allowed).";

        return null;
    }

    /// <summary>
    /// Validates a BGP autonomous system number (0-4294967295, supports AS-Plain format).
    /// </summary>
    public static string? ValidateAsNumber(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty.";

        if (!uint.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, out _))
            return $"{paramName} '{value}' is not a valid AS number (must be 0-4294967295).";

        return null;
    }

    /// <summary>
    /// Validates a BGP local role.
    /// </summary>
    public static string? ValidateBgpRole(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty.";

        var validRoles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ebgp", "ibgp", "ebgp-customer", "ebgp-peer", "ebgp-provider",
            "ebgp-rs", "ebgp-rs-client", "ibgp-rr"
        };

        if (!validRoles.Contains(value))
            return $"{paramName} '{value}' is not a valid BGP role. Valid roles: {string.Join(", ", validRoles.Order())}.";

        return null;
    }

    /// <summary>
    /// Validates BGP address family identifiers (comma-separated).
    /// </summary>
    public static string? ValidateBgpAfi(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty.";

        var validAfis = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ip", "ipv6", "l2vpn", "l2vpn-cisco", "vpnv4", "vpnv6", "evpn"
        };

        foreach (var afi in value.Split(',', StringSplitOptions.TrimEntries))
        {
            if (!validAfis.Contains(afi))
                return $"{paramName} '{afi}' is not a valid address family. Valid AFIs: {string.Join(", ", validAfis.Order())}.";
        }

        return null;
    }

    /// <summary>
    /// Validates a BGP nexthop-choice value.
    /// </summary>
    public static string? ValidateNexthopChoice(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty.";

        var validChoices = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "default", "force-self", "propagate"
        };

        if (!validChoices.Contains(value))
            return $"{paramName} '{value}' is not a valid nexthop choice. Valid values: {string.Join(", ", validChoices.Order())}.";

        return null;
    }

    /// <summary>
    /// Validates a default-originate value (used by both BGP and OSPF).
    /// </summary>
    public static string? ValidateDefaultOriginate(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty.";

        var validValues = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "never", "always", "if-installed"
        };

        if (!validValues.Contains(value))
            return $"{paramName} '{value}' is not a valid originate-default value. Valid values: {string.Join(", ", validValues.Order())}.";

        return null;
    }

    /// <summary>
    /// Validates an OSPF area ID (IP-like format: "0.0.0.0", "0.0.0.1").
    /// </summary>
    public static string? ValidateOspfAreaId(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty.";

        // Area IDs use IP address format (4 octets)
        if (value.Split('.').Length != 4)
            return $"{paramName} '{value}' is not a valid OSPF area ID (expected IP format: 0.0.0.0).";

        if (!System.Net.IPAddress.TryParse(value, out var addr) || addr.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
            return $"{paramName} '{value}' is not a valid OSPF area ID (expected IP format: 0.0.0.0).";

        return null;
    }

    /// <summary>
    /// Validates an OSPF area type.
    /// </summary>
    public static string? ValidateOspfAreaType(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty.";

        var validTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "default", "stub", "nssa"
        };

        if (!validTypes.Contains(value))
            return $"{paramName} '{value}' is not a valid OSPF area type. Valid types: {string.Join(", ", validTypes.Order())}.";

        return null;
    }

    /// <summary>
    /// Validates an OSPF network type.
    /// </summary>
    public static string? ValidateOspfNetworkType(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty.";

        var validTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "broadcast", "nbma", "ptp", "ptmp", "ptp-unnumbered", "virtual-link"
        };

        if (!validTypes.Contains(value))
            return $"{paramName} '{value}' is not a valid OSPF network type. Valid types: {string.Join(", ", validTypes.Order())}.";

        return null;
    }

    /// <summary>
    /// Validates an OSPF authentication method.
    /// </summary>
    public static string? ValidateOspfAuth(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty.";

        var validMethods = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "simple", "md5", "sha1", "sha256", "sha384", "sha512"
        };

        if (!validMethods.Contains(value))
            return $"{paramName} '{value}' is not a valid OSPF auth method. Valid methods: {string.Join(", ", validMethods.Order())}.";

        return null;
    }

    /// <summary>
    /// Validates an OSPF version (2 or 3).
    /// </summary>
    public static string? ValidateOspfVersion(int value, string paramName)
    {
        if (value != 2 && value != 3)
            return $"{paramName} {value} is not a valid OSPF version (must be 2 or 3).";

        return null;
    }

    /// <summary>Longest free-text comment the tools will send (RouterOS misbehaves with very large comments).</summary>
    public const int MaxCommentLength = 1024;

    /// <summary>
    /// Validates the identifier of an existing item: a RouterOS internal id ("*1A"), or the name/address a
    /// tool accepts instead. Rejects null, empty or blank values so that RouterOS never receives an empty
    /// <c>.id</c> (which it treats as "nothing to do" and answers with success).
    /// </summary>
    public static string? ValidateId(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} is required (the item id, e.g. '*1A', as shown by the corresponding list tool).";

        if (value.Length > 128)
            return $"{paramName} is too long (max 128 characters).";

        if (value.Any(char.IsControl))
            return $"{paramName} contains control characters.";

        return null;
    }

    /// <summary>
    /// Validates the length of a free-text parameter (null is allowed: the parameter is optional).
    /// </summary>
    public static string? ValidateTextLength(string? value, string paramName, int maxLength = MaxCommentLength)
    {
        if (value is not null && value.Length > maxLength)
            return $"{paramName} is too long ({value.Length} characters, max {maxLength}).";

        return null;
    }

    /// <summary>Largest <c>count</c> the ping/traceroute tools accept (a larger or zero count can run for hours).</summary>
    public const int MaxProbeCount = 100;

    /// <summary>
    /// Validates a ping/traceroute packet count: 1 to <see cref="MaxProbeCount"/>. RouterOS treats 0 as "forever", and
    /// replies arriving every second would keep the idle command timeout from ever firing.
    /// </summary>
    public static string? ValidateProbeCount(int value, string paramName)
    {
        if (value < 1 || value > MaxProbeCount)
            return $"{paramName} must be between 1 and {MaxProbeCount} (got {value.ToString(System.Globalization.CultureInfo.InvariantCulture)}).";

        return null;
    }

    /// <summary>Validates a "max entries to return" parameter: must be at least 1.</summary>
    public static string? ValidateLimit(int value, string paramName)
    {
        if (value < 1)
            return $"{paramName} must be at least 1 (got {value.ToString(System.Globalization.CultureInfo.InvariantCulture)}).";

        return null;
    }

    /// <summary>Validates a required free-text value: not null, empty or whitespace-only.</summary>
    public static string? ValidateRequiredText(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{paramName} cannot be empty or whitespace-only.";

        return null;
    }

    /// <summary>
    /// Helper: returns the first non-null error from a sequence of validations.
    /// Usage: ValidateAll(ValidateIp(ip, "ip"), ValidateMac(mac, "mac"))
    /// </summary>
    public static string? ValidateAll(params string?[] results)
    {
        foreach (var result in results)
        {
            if (result is not null)
                return result;
        }
        return null;
    }

    [GeneratedRegex(@"^([0-9A-Fa-f]{2}[:\-]){5}[0-9A-Fa-f]{2}$")]
    private static partial Regex MacAddressRegex();

    [GeneratedRegex(@"^[a-zA-Z0-9][a-zA-Z0-9\-_.]*$")]
    private static partial Regex InterfaceNameRegex();

    [GeneratedRegex(@"^/[a-z0-9][a-z0-9\-/]*[a-z0-9]$")]
    private static partial Regex ApiCommandPathRegex();

    [GeneratedRegex(@"^[a-zA-Z][a-zA-Z0-9\-_]*$")]
    private static partial Regex ChainNameRegex();

    [GeneratedRegex(@"^[a-zA-Z0-9]([a-zA-Z0-9\-]*[a-zA-Z0-9])?(\.[a-zA-Z0-9]([a-zA-Z0-9\-]*[a-zA-Z0-9])?)*$")]
    private static partial Regex HostnameRegex();

    [GeneratedRegex(@"^[a-zA-Z][a-zA-Z0-9\-_]*$")]
    private static partial Regex AddressListNameRegex();

    [GeneratedRegex(@"^[a-zA-Z][a-zA-Z0-9\-_]*$")]
    private static partial Regex RoutingMarkRegex();
}
