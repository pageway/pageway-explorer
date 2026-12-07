using System.Runtime.Versioning;
using Pageway.Explorer.Files;
using Pageway.Explorer.Windows;

namespace Pageway.Explorer.Tests;

[SupportedOSPlatform("windows")]
public sealed class WindowsPathsTests
{
    private readonly WindowsPaths paths = new([@"C:\ProgramData\Pageway Explorer"]);

    [Theory]
    [InlineData(@"C:\", @"C:\")]
    [InlineData(@"c:/Users/Public/", @"c:\Users\Public")]
    [InlineData(@"C:\Users\..\Windows\.\System32", @"C:\Windows\System32")]
    [InlineData(@"C:\..\..\Windows", @"C:\Windows")]
    [InlineData(@"\\server\share", @"\\server\share")]
    [InlineData(@"\\server\share\folder\", @"\\server\share\folder")]
    [InlineData(@"//server/share/folder", @"\\server\share\folder")]
    [InlineData(@"\\server\share\..\..\other", @"\\server\share\other")]
    [InlineData(@"C:\ProgramData\Pageway Explorer2", @"C:\ProgramData\Pageway Explorer2")]
    public void NormalizesDriveAndUncPaths(string input, string expected) =>
        Assert.Equal(expected, paths.Normalize(input));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("relative")]
    [InlineData(@"\Windows")]
    [InlineData("C:")]
    [InlineData("C:relative")]
    [InlineData(@"C:\file.txt:stream")]
    [InlineData(@"C:\a\b:c")]
    [InlineData(@"\\?\C:\Windows")]
    [InlineData(@"\\.\PhysicalDrive0")]
    [InlineData(@"\??\C:\Windows")]
    [InlineData(@"//?/C:/Windows")]
    [InlineData(@"\\server")]
    [InlineData(@"\\server\")]
    [InlineData(@"\\\share")]
    [InlineData("C:\\a\0b")]
    public void RejectsUnsupportedSyntax(string? input)
    {
        var error = Assert.Throws<FileOperationException>(() => paths.Normalize(input));
        Assert.Equal("invalid-path", error.Code);
    }

    [Fact]
    public void RejectsOverlongPaths()
    {
        var error = Assert.Throws<FileOperationException>(() => paths.Normalize(@"C:\" + new string('a', 32_000)));
        Assert.Equal("invalid-path", error.Code);
    }

    [Theory]
    [InlineData(@"C:\ProgramData\Pageway Explorer")]
    [InlineData(@"c:\programdata\pageway explorer\tls\ca-key.pem")]
    [InlineData(@"C:\ProgramData\Other\..\Pageway Explorer\tls")]
    public void RejectsProtectedData(string input)
    {
        var error = Assert.Throws<FileOperationException>(() => paths.Normalize(input));
        Assert.Equal("protected", error.Code);
    }
}
