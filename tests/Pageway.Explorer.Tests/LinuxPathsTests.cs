using Pageway.Explorer.Files;
using Pageway.Explorer.Linux;

namespace Pageway.Explorer.Tests;

public sealed class LinuxPathsTests
{
    [Theory]
    [InlineData("/", "/")]
    [InlineData("/home/well", "/home/well")]
    [InlineData("/home/well/", "/home/well")]
    [InlineData("/home//well", "/home/well")]
    [InlineData("/home/./well", "/home/well")]
    [InlineData("/home/well/../other", "/home/other")]
    [InlineData("/home/../../etc", "/etc")]
    [InlineData("/..", "/")]
    [InlineData("///", "/")]
    public void NormalizesAbsolutePaths(string input, string expected)
    {
        Assert.Equal(expected, new LinuxPaths().Normalize(input));
    }

    [Theory]
    [InlineData("")]
    [InlineData("relative/path")]
    [InlineData("..")]
    [InlineData("home")]
    [InlineData("C:\\Windows")]
    public void RejectsNonAbsolutePaths(string input)
    {
        var error = Assert.Throws<FileOperationException>(() => new LinuxPaths().Normalize(input));
        Assert.Equal("invalid-path", error.Code);
    }

    [Fact]
    public void RejectsNullBytesAndOversizedPaths()
    {
        var paths = new LinuxPaths();
        Assert.Throws<FileOperationException>(() => paths.Normalize("/etc/\0passwd"));
        Assert.Throws<FileOperationException>(() => paths.Normalize("/" + new string('a', LinuxPaths.MaxLength)));
    }

    [Theory]
    [InlineData("/home/well", "/home")]
    [InlineData("/home", "/")]
    [InlineData("/", null)]
    public void ComputesParent(string path, string? expected)
    {
        Assert.Equal(expected, LinuxPaths.Parent(path));
    }
}
