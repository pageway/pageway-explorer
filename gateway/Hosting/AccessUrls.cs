using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Pageway.Explorer.Hosting;

public static class AccessUrls
{
    public static IEnumerable<IPAddress> AccessAddresses()
    {
        var addresses = new List<IPAddress>();
        foreach (var network in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (network.OperationalStatus != OperationalStatus.Up) continue;
            if (network.Name.StartsWith("vEthernet (WSL", StringComparison.Ordinal)) continue;
            if (network.Name == "vEthernet (Default Switch)") continue;
            IPInterfaceProperties properties;
            try { properties = network.GetIPProperties(); }
            catch (NetworkInformationException) { continue; }
            foreach (var unicast in properties.UnicastAddresses)
            {
                var address = new IPAddress(unicast.Address.GetAddressBytes());
                if (address.AddressFamily != AddressFamily.InterNetwork) continue;
                if (IPAddress.IsLoopback(address)) continue;
                if (address.GetAddressBytes()[0] == 169 && address.GetAddressBytes()[1] == 254) continue;
                if (!WebTls.IsAllowedAddress(address)) continue;
                addresses.Add(address);
            }
        }
        var cgnat = (IPAddress address) => address.GetAddressBytes() is [100, >= 64 and <= 127, ..];
        return addresses.Distinct().OrderBy(cgnat).ThenBy(address => address.GetAddressBytes(), ByteArrayComparer.Instance);
    }

    private sealed class ByteArrayComparer : IComparer<byte[]>
    {
        public static readonly ByteArrayComparer Instance = new();
        public int Compare(byte[]? x, byte[]? y)
        {
            if (x is null) return y is null ? 0 : -1;
            if (y is null) return 1;
            for (var i = 0; i < Math.Min(x.Length, y.Length); i++)
            {
                var comparison = x[i].CompareTo(y[i]);
                if (comparison != 0) return comparison;
            }
            return x.Length.CompareTo(y.Length);
        }
    }
}
