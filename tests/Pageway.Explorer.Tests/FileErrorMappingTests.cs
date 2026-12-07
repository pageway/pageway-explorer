using System.Runtime.Versioning;
using Pageway.Explorer.Files;
using Pageway.Explorer.Windows;

namespace Pageway.Explorer.Tests;

[SupportedOSPlatform("windows")]
public sealed class FileErrorMappingTests
{
    [Theory]
    [InlineData(0x80070002, "not-found")]
    [InlineData(0x80070003, "not-found")]
    [InlineData(0x8007000f, "not-found")]
    [InlineData(0x80070005, "access-denied")]
    [InlineData(0x80070780, "access-denied")]
    [InlineData(0x8007007b, "invalid-path")]
    [InlineData(0x800700a1, "invalid-path")]
    [InlineData(0x8007010b, "not-directory")]
    [InlineData(0x80070057, "not-directory")]
    [InlineData(0x80070015, "device-not-ready")]
    [InlineData(0x80070020, "in-use")]
    [InlineData(0x80070021, "in-use")]
    [InlineData(0x80070035, "network-unavailable")]
    [InlineData(0x800704c6, "network-unavailable")]
    [InlineData(0x800704c3, "credential-conflict")]
    [InlineData(0x80070056, "network-auth")]
    [InlineData(0x8007052e, "network-auth")]
    [InlineData(0x80070000, "io-error")]
    public void MapsWin32ErrorsToCodes(uint hresult, string code)
    {
        var error = WindowsFileSystemSession.Map(new IOException("x", (int)hresult));
        Assert.NotNull(error);
        Assert.Equal(code, error!.Code);
    }

    [Fact]
    public void MapsNetExceptionsDirectly()
    {
        Assert.Equal("access-denied", WindowsFileSystemSession.Map(new UnauthorizedAccessException())!.Code);
        Assert.Equal("not-found", WindowsFileSystemSession.Map(new DirectoryNotFoundException())!.Code);
        Assert.Equal("not-found", WindowsFileSystemSession.Map(new FileNotFoundException())!.Code);
        Assert.Equal("not-found", WindowsFileSystemSession.Map(new DriveNotFoundException())!.Code);
        Assert.Equal("invalid-path", WindowsFileSystemSession.Map(new PathTooLongException())!.Code);
        Assert.Null(WindowsFileSystemSession.Map(new InvalidOperationException()));
    }

    [Theory]
    [InlineData(2, "not-found")]
    [InlineData(5, "access-denied")]
    [InlineData(53, "network-unavailable")]
    [InlineData(67, "network-unavailable")]
    [InlineData(1219, "credential-conflict")]
    [InlineData(1326, "network-auth")]
    [InlineData(86, "network-auth")]
    [InlineData(0, "io-error")]
    public void MapsWNetErrorCodesToCodes(int code, string expected)
    {
        Assert.Equal(expected, WindowsFileSystemSession.MapCode(code).Code);
    }
}
