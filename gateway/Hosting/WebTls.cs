using System.Formats.Asn1;
using System.Net;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;

namespace Pageway.Explorer.Hosting;

public sealed class WebTls : IDisposable
{
    private const int CaDays = 3650;
    private const int ServerDays = 825;
    private const int RenewBeforeDays = 30;

    private static readonly string[] PrivateNetworks =
    [
        "10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16", "127.0.0.0/8", "169.254.0.0/16", "100.64.0.0/10",
        "fc00::/7", "fe80::/10", "::1/128",
    ];

    private WebTls(X509Certificate2 serverCertificate, TrustInfo trust)
    {
        ServerCertificate = serverCertificate;
        Trust = trust;
    }

    public X509Certificate2 ServerCertificate { get; }
    public TrustInfo Trust { get; }

    public void Dispose() => ServerCertificate.Dispose();

    public static WebTls LoadOrCreate(string dataDirectory, ILogger logger)
    {
        var directory = Path.Combine(dataDirectory, "tls");
        Directory.CreateDirectory(dataDirectory);
        PrivateStorage.EnsureDirectory(directory);
        var host = Dns.GetHostName();
        var sans = SubjectAltNames(host);

        var caPath = Path.Combine(directory, "ca-cert.pem");
        var caKeyPath = Path.Combine(directory, "ca-key.pem");
        if (!File.Exists(caPath))
        {
            if (File.Exists(caKeyPath))
                throw new InvalidOperationException("CA certificate is missing but its private key exists; restore the certificate instead of replacing the identity.");
            var (pem, key) = CreateCa(host);
            PrivateStorage.WriteNew(caKeyPath, key);
            PrivateStorage.WriteNew(caPath, pem);
            logger.LogInformation("Generated a new Pageway Explorer local CA for {Host}", host);
        }
        var caPem = File.ReadAllText(caPath);
        using var ca = X509Certificate2.CreateFromPem(caPem, File.ReadAllText(caKeyPath));

        var metadataPath = Path.Combine(directory, "server.json");
        var certPath = Path.Combine(directory, "server-cert.pem");
        var keyPath = Path.Combine(directory, "server-key.pem");
        if (!IsReusable(metadataPath, certPath, keyPath, sans))
        {
            var (cert, key, expires) = CreateServerCertificate(host, sans, ca);
            PrivateStorage.Replace(keyPath, key);
            PrivateStorage.Replace(certPath, cert);
            PrivateStorage.Replace(metadataPath, JsonSerializer.Serialize(new CertificateMetadata(sans, expires)));
            logger.LogInformation("Generated a new Pageway Explorer HTTPS certificate for {Host}", host);
        }

        var server = LoadServerCertificate(File.ReadAllText(certPath), File.ReadAllText(keyPath));
        var caDer = ca.RawData;
        var fingerprint = string.Join(':', SHA256.HashData(caDer).Select(value => value.ToString("X2")));
        return new WebTls(server, new TrustInfo(host, fingerprint, caDer, caPem));
    }

    internal static List<string> SubjectAltNames(string host)
    {
        var names = new List<string> { "localhost", "127.0.0.1", "::1" };
        if (IsDnsLabel(host))
        {
            names.Add(host.ToLowerInvariant());
            names.Add($"{host.ToLowerInvariant()}.local");
        }
        foreach (var network in NetworkInterface.GetAllNetworkInterfaces())
        {
            IPInterfaceProperties properties;
            try { properties = network.GetIPProperties(); }
            catch (NetworkInformationException) { continue; }
            foreach (var unicast in properties.UnicastAddresses)
            {
                var address = new IPAddress(unicast.Address.GetAddressBytes());
                if (IsAllowedAddress(address)) names.Add(address.ToString());
            }
        }
        return names.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
    }

    internal static bool IsAllowedAddress(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        return PrivateNetworks.Any(network => IPNetwork.Parse(network).Contains(address));
    }

    private static bool IsDnsLabel(string host) =>
        host.Length > 0 && host.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '.');

    private static bool IsReusable(string metadataPath, string certPath, string keyPath, List<string> sans)
    {
        if (!File.Exists(certPath) || !File.Exists(keyPath) || !File.Exists(metadataPath)) return false;
        try
        {
            var metadata = JsonSerializer.Deserialize<CertificateMetadata>(File.ReadAllText(metadataPath));
            return metadata is not null && metadata.Sans.SequenceEqual(sans)
                && metadata.Expires > DateTimeOffset.UtcNow.AddDays(RenewBeforeDays).ToUnixTimeSeconds();
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static (string Certificate, string Key) CreateCa(string host)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest(Name($"Pageway Explorer {host} Local CA"), key, HashAlgorithmName.SHA256);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, true, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
        request.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(request.PublicKey, false));
        request.CertificateExtensions.Add(new X509Extension("2.5.29.30", NameConstraints(host), true));
        var now = DateTimeOffset.UtcNow;
        using var certificate = request.CreateSelfSigned(now.AddDays(-1), now.AddDays(CaDays));
        return (certificate.ExportCertificatePem(), key.ExportPkcs8PrivateKeyPem());
    }

    private static (string Certificate, string Key, long Expires) CreateServerCertificate(string host, List<string> sans, X509Certificate2 ca)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest(Name($"Pageway Explorer {host}"), key, HashAlgorithmName.SHA256);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.1")], false));
        request.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(request.PublicKey, false));
        request.CertificateExtensions.Add(X509AuthorityKeyIdentifierExtension.CreateFromCertificate(ca, true, false));
        var alternativeNames = new SubjectAlternativeNameBuilder();
        foreach (var name in sans)
        {
            if (IPAddress.TryParse(name, out var address)) alternativeNames.AddIpAddress(address);
            else alternativeNames.AddDnsName(name);
        }
        request.CertificateExtensions.Add(alternativeNames.Build());
        var now = DateTimeOffset.UtcNow;
        var notAfter = now.AddDays(ServerDays);
        if (notAfter > ca.NotAfter) notAfter = new DateTimeOffset(ca.NotAfter.ToUniversalTime());
        var serial = RandomNumberGenerator.GetBytes(16);
        serial[0] &= 0x7f;
        using var certificate = request.Create(ca, now.AddDays(-1), notAfter, serial);
        return (certificate.ExportCertificatePem(), key.ExportPkcs8PrivateKeyPem(), notAfter.ToUnixTimeSeconds());
    }

    private static X509Certificate2 LoadServerCertificate(string certificatePem, string keyPem)
    {
        var certificate = X509Certificate2.CreateFromPem(certificatePem, keyPem);
        if (!OperatingSystem.IsWindows()) return certificate;
        // SChannel cannot use the ephemeral key produced by CreateFromPem.
        using (certificate)
            return X509CertificateLoader.LoadPkcs12(certificate.Export(X509ContentType.Pkcs12), null);
    }

    private static X500DistinguishedName Name(string commonName)
    {
        var builder = new X500DistinguishedNameBuilder();
        builder.AddCommonName(commonName);
        builder.AddOrganizationName("Pageway");
        return builder.Build();
    }

    internal static byte[] NameConstraints(string host)
    {
        var writer = new AsnWriter(AsnEncodingRules.DER);
        using (writer.PushSequence())
        using (writer.PushSequence(new Asn1Tag(TagClass.ContextSpecific, 0, isConstructed: true)))
        {
            var dnsNames = new List<string> { "localhost" };
            if (IsDnsLabel(host)) dnsNames.AddRange([host.ToLowerInvariant(), $"{host.ToLowerInvariant()}.local"]);
            foreach (var name in dnsNames)
                using (writer.PushSequence())
                    writer.WriteCharacterString(UniversalTagNumber.IA5String, name, new Asn1Tag(TagClass.ContextSpecific, 2));
            foreach (var network in PrivateNetworks)
            {
                var parsed = IPNetwork.Parse(network);
                var address = parsed.BaseAddress.GetAddressBytes();
                var mask = new byte[address.Length];
                for (var bit = 0; bit < parsed.PrefixLength; bit++) mask[bit / 8] |= (byte)(0x80 >> (bit % 8));
                using (writer.PushSequence())
                    writer.WriteOctetString([.. address, .. mask], new Asn1Tag(TagClass.ContextSpecific, 7));
            }
        }
        return writer.Encode();
    }

    private sealed record CertificateMetadata(List<string> Sans, long Expires);
}

public sealed record TrustInfo(string Host, string Fingerprint, byte[] CaDer, string CaPem)
{
    public string MobileConfig()
    {
        var id = Fingerprint.Replace(":", "", StringComparison.Ordinal);
        var uuid = $"{id[..8]}-{id[8..12]}-{id[12..16]}-{id[16..20]}-{id[20..32]}";
        var host = System.Security.SecurityElement.Escape(Host);
        return $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
            <plist version="1.0"><dict>
            <key>PayloadContent</key><array><dict>
            <key>PayloadCertificateFileName</key><string>Pageway-Explorer-{host}.cer</string>
            <key>PayloadContent</key><data>{Convert.ToBase64String(CaDer)}</data>
            <key>PayloadDescription</key><string>Pageway Explorer local CA</string>
            <key>PayloadDisplayName</key><string>Pageway Explorer {host}</string>
            <key>PayloadIdentifier</key><string>local.pageway.explorer.{uuid}.certificate</string>
            <key>PayloadType</key><string>com.apple.security.root</string>
            <key>PayloadUUID</key><string>{uuid}</string>
            <key>PayloadVersion</key><integer>1</integer>
            </dict></array>
            <key>PayloadDisplayName</key><string>Pageway Explorer {host}</string>
            <key>PayloadIdentifier</key><string>local.pageway.explorer.{uuid}</string>
            <key>PayloadRemovalDisallowed</key><false/>
            <key>PayloadType</key><string>Configuration</string>
            <key>PayloadUUID</key><string>{uuid}</string>
            <key>PayloadVersion</key><integer>1</integer>
            </dict></plist>
            """;
    }

    public string WindowsCommand()
    {
        var encoded = Convert.ToBase64String(System.Text.Encoding.ASCII.GetBytes(CaPem));
        return string.Join("\r\n",
            "@echo off",
            "setlocal",
            "set \"B64=%TEMP%\\pageway-explorer-ca-base64.txt\"",
            "set \"CERT=%TEMP%\\pageway-explorer-ca.cer\"",
            $"> \"%B64%\" echo {encoded}",
            "certutil.exe -decode \"%B64%\" \"%CERT%\"",
            "if errorlevel 1 goto failed",
            "certutil.exe -user -addstore Root \"%CERT%\"",
            "if errorlevel 1 goto failed",
            "del \"%B64%\" \"%CERT%\"",
            "echo.",
            "echo Pageway Explorer certificate installed. Return to the Pageway Explorer tab.",
            "pause",
            "exit /b 0",
            ":failed",
            "echo Certificate import failed. Download the CER file and use Windows certificate import instead.",
            "pause",
            "exit /b 1",
            "");
    }
}
