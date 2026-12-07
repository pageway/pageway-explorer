using System.Formats.Asn1;
using System.Net;
using System.Numerics;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Logging.Abstractions;
using Pageway.Explorer.Hosting;

namespace Pageway.Explorer.Tests;

public sealed class WebTlsTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "pageway-explorer-tests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(directory)) Directory.Delete(directory, true);
    }

    [Fact]
    public void NameConstraintsPermitOnlyLocalNamesAndPrivateNetworks()
    {
        var reader = new AsnReader(WebTls.NameConstraints("My-PC"), AsnEncodingRules.DER);
        var constraints = reader.ReadSequence();
        reader.ThrowIfNotEmpty();
        var permitted = constraints.ReadSequence(new Asn1Tag(TagClass.ContextSpecific, 0, isConstructed: true));
        Assert.False(constraints.HasData);

        var dns = new List<string>();
        var networks = new List<string>();
        while (permitted.HasData)
        {
            var subtree = permitted.ReadSequence();
            var tag = subtree.PeekTag();
            if (tag.HasSameClassAndValue(new Asn1Tag(TagClass.ContextSpecific, 2)))
                dns.Add(subtree.ReadCharacterString(UniversalTagNumber.IA5String, tag));
            else
            {
                var bytes = subtree.ReadOctetString(new Asn1Tag(TagClass.ContextSpecific, 7));
                var half = bytes.Length / 2;
                var prefix = bytes[half..].Sum(value => BitOperations.PopCount((uint)value));
                networks.Add($"{new IPAddress(bytes[..half])}/{prefix}");
            }
            Assert.False(subtree.HasData);
        }

        Assert.Equal(["localhost", "my-pc", "my-pc.local"], dns);
        Assert.Equal(
            ["10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16", "127.0.0.0/8", "169.254.0.0/16", "100.64.0.0/10", "fc00::/7", "fe80::/10", "::1/128"],
            networks);
    }

    [Fact]
    public void NameConstraintsSkipHostsThatAreNotDnsNames()
    {
        var reader = new AsnReader(WebTls.NameConstraints("主机"), AsnEncodingRules.DER).ReadSequence()
            .ReadSequence(new Asn1Tag(TagClass.ContextSpecific, 0, isConstructed: true));
        var first = reader.ReadSequence();
        Assert.Equal("localhost", first.ReadCharacterString(UniversalTagNumber.IA5String, new Asn1Tag(TagClass.ContextSpecific, 2)));
        Assert.True(reader.ReadSequence().PeekTag().HasSameClassAndValue(new Asn1Tag(TagClass.ContextSpecific, 7)));
    }

    [Theory]
    [InlineData("192.168.20.177", true)]
    [InlineData("10.1.2.3", true)]
    [InlineData("172.31.255.1", true)]
    [InlineData("100.100.1.1", true)]
    [InlineData("fe80::1", true)]
    [InlineData("::ffff:192.168.1.1", true)]
    [InlineData("172.32.0.1", false)]
    [InlineData("8.8.8.8", false)]
    [InlineData("2001:db8::1", false)]
    public void OnlyPrivateAddressesEnterTheCertificate(string address, bool allowed) =>
        Assert.Equal(allowed, WebTls.IsAllowedAddress(IPAddress.Parse(address)));

    [Fact]
    public void IssuedCertificateChainsToTheLocalRoot()
    {
        using var tls = WebTls.LoadOrCreate(directory, NullLogger.Instance);
        using var root = X509CertificateLoader.LoadCertificate(tls.Trust.CaDer);
        using var chain = Chain(root);
        Assert.True(chain.Build(tls.ServerCertificate), string.Join(", ", chain.ChainStatus.Select(status => status.Status)));
        Assert.Equal(string.Join(':', SHA256.HashData(tls.Trust.CaDer).Select(value => value.ToString("X2"))), tls.Trust.Fingerprint);
        var names = tls.ServerCertificate.Extensions.OfType<X509SubjectAlternativeNameExtension>().Single();
        Assert.Contains("localhost", names.EnumerateDnsNames());
        Assert.Contains(IPAddress.Loopback, names.EnumerateIPAddresses());
    }

    [Fact]
    public void LocalRootCannotVouchForPublicNames()
    {
        using (WebTls.LoadOrCreate(directory, NullLogger.Instance)) { }
        var tlsDirectory = Path.Combine(directory, "tls");
        using var root = X509Certificate2.CreateFromPem(
            File.ReadAllText(Path.Combine(tlsDirectory, "ca-cert.pem")), File.ReadAllText(Path.Combine(tlsDirectory, "ca-key.pem")));
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest("CN=example.com", key, HashAlgorithmName.SHA256);
        var names = new SubjectAlternativeNameBuilder();
        names.AddDnsName("example.com");
        request.CertificateExtensions.Add(names.Build());
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.1")], false));
        using var rogue = request.Create(root, DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1), [1, 2, 3, 4]);
        using var publicRoot = X509CertificateLoader.LoadCertificate(root.RawData);
        using var chain = Chain(publicRoot);
        Assert.False(chain.Build(rogue));
        Assert.Contains(chain.ChainStatus, status => status.Status.HasFlag(X509ChainStatusFlags.HasNotPermittedNameConstraint));
    }

    [Fact]
    public void ReloadKeepsTheSameIdentity()
    {
        string first;
        using (var tls = WebTls.LoadOrCreate(directory, NullLogger.Instance)) first = tls.ServerCertificate.Thumbprint;
        using var again = WebTls.LoadOrCreate(directory, NullLogger.Instance);
        Assert.Equal(first, again.ServerCertificate.Thumbprint);
    }

    [Fact]
    public void RefusesToReplaceAnIdentityWithAMissingCertificate()
    {
        using (WebTls.LoadOrCreate(directory, NullLogger.Instance)) { }
        File.Delete(Path.Combine(directory, "tls", "ca-cert.pem"));
        Assert.Throws<InvalidOperationException>(() => WebTls.LoadOrCreate(directory, NullLogger.Instance));
    }

    private static X509Chain Chain(X509Certificate2 root)
    {
        var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(root);
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        chain.ChainPolicy.ApplicationPolicy.Add(new Oid("1.3.6.1.5.5.7.3.1"));
        return chain;
    }
}
