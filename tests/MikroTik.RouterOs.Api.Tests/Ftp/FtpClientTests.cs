using AwesomeAssertions;
using MikroTik.RouterOs.Api.Ftp;

namespace MikroTik.RouterOs.Api.Tests.Ftp;

public class FtpClientTests
{
    // --- FtpOptions defaults ---

    [Fact]
    public void FtpOptions_Default_Port_Is_21()
    {
        var options = new FtpOptions { Host = "192.168.1.1" };
        options.Port.Should().Be(21);
    }

    [Fact]
    public void FtpOptions_Default_Username_Is_Admin()
    {
        var options = new FtpOptions { Host = "192.168.1.1" };
        options.Username.Should().Be("admin");
    }

    [Fact]
    public void FtpOptions_Default_Password_Is_Empty()
    {
        var options = new FtpOptions { Host = "192.168.1.1" };
        options.Password.Should().BeEmpty();
    }

    [Fact]
    public void FtpOptions_Default_Timeout_Is_30Seconds()
    {
        var options = new FtpOptions { Host = "192.168.1.1" };
        options.Timeout.Should().Be(TimeSpan.FromSeconds(30));
    }

    [Fact]
    public void FtpOptions_Custom_Values_Are_Applied()
    {
        var options = new FtpOptions
        {
            Host = "10.0.0.1",
            Port = 2121,
            Username = "testuser",
            Password = "testpass",
            Timeout = TimeSpan.FromMinutes(2),
        };

        options.Host.Should().Be("10.0.0.1");
        options.Port.Should().Be(2121);
        options.Username.Should().Be("testuser");
        options.Password.Should().Be("testpass");
        options.Timeout.Should().Be(TimeSpan.FromMinutes(2));
    }

    // --- FtpClient implements IFtpClient ---

    [Fact]
    public void FtpClient_Implements_IFtpClient()
    {
        var options = new FtpOptions { Host = "192.168.1.1" };
        var client = new FtpClient(options);
        client.Should().BeAssignableTo<IFtpClient>();
    }

    // --- ParsePasvResponse ---

    [Fact]
    public void ParsePasvResponse_Standard_Response_Returns_Correct_HostPort()
    {
        var response = "227 Entering Passive Mode (192,168,1,1,19,136)";
        var (host, port) = FtpClient.ParsePasvResponse(response);

        host.Should().Be("192.168.1.1");
        port.Should().Be(19 * 256 + 136); // 5000
    }

    [Fact]
    public void ParsePasvResponse_Port_Zero_Returns_Correct_Port()
    {
        var response = "227 Entering Passive Mode (10,0,0,1,0,21)";
        var (host, port) = FtpClient.ParsePasvResponse(response);

        host.Should().Be("10.0.0.1");
        port.Should().Be(21);
    }

    [Fact]
    public void ParsePasvResponse_High_Port_Returns_Correct_Value()
    {
        // Port 65535 = 255 * 256 + 255
        var response = "227 Entering Passive Mode (172,16,0,1,255,255)";
        var (host, port) = FtpClient.ParsePasvResponse(response);

        host.Should().Be("172.16.0.1");
        port.Should().Be(65535);
    }

    [Fact]
    public void ParsePasvResponse_Missing_Parentheses_Throws()
    {
        var response = "227 Entering Passive Mode 192,168,1,1,19,136";
        var act = () => FtpClient.ParsePasvResponse(response);
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void ParsePasvResponse_Wrong_Part_Count_Throws()
    {
        var response = "227 Entering Passive Mode (192,168,1,1,19)";
        var act = () => FtpClient.ParsePasvResponse(response);
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void ParsePasvResponse_Empty_Parentheses_Throws()
    {
        var response = "227 Entering Passive Mode ()";
        var act = () => FtpClient.ParsePasvResponse(response);
        act.Should().Throw<InvalidOperationException>();
    }

    // --- GetResponseCode ---

    [Theory]
    [InlineData("220 Welcome to MikroTik FTP", 220)]
    [InlineData("227 Entering Passive Mode (1,2,3,4,5,6)", 227)]
    [InlineData("230 User logged in", 230)]
    [InlineData("331 Password required", 331)]
    [InlineData("150 Opening data connection", 150)]
    [InlineData("226 Transfer complete", 226)]
    [InlineData("250 File deleted", 250)]
    [InlineData("125 Data connection already open", 125)]
    [InlineData("200 Type set to I", 200)]
    [InlineData("550 File not found", 550)]
    public void GetResponseCode_Returns_Correct_Code(string response, int expectedCode)
    {
        var code = FtpClient.GetResponseCode(response);
        code.Should().Be(expectedCode);
    }

    [Fact]
    public void GetResponseCode_Short_Response_Throws()
    {
        var act = () => FtpClient.GetResponseCode("22");
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void GetResponseCode_NonNumeric_Throws()
    {
        var act = () => FtpClient.GetResponseCode("ABC Not a code");
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void GetResponseCode_Empty_Throws()
    {
        var act = () => FtpClient.GetResponseCode("");
        act.Should().Throw<InvalidOperationException>();
    }

    // --- UploadAsync validates local file ---

    [Fact]
    public async Task UploadAsync_NonExistent_File_Throws_FileNotFoundException()
    {
        var options = new FtpOptions { Host = "192.168.1.1" };
        var client = new FtpClient(options);

        var act = () => client.UploadAsync("/nonexistent/path/file.txt", "remote.txt");

        await act.Should().ThrowAsync<FileNotFoundException>();
    }
}
