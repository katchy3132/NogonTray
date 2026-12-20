using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Globalization;

public sealed class ServerSettings {
    public readonly string Address;
    public readonly string Url;
    public const string Defaults = "# Save, then choose Restart in the tray. Use an IP assigned to this PC.\r\n" +
        "# Keep loopback for private use. This setting does not enable --public.\r\nIP=127.0.0.1\r\nPort=4433\r\n";

    static string Host(IPAddress ip) {
        return ip.AddressFamily==AddressFamily.InterNetworkV6 ? "["+ip+"]" : ip.ToString();
    }
    public ServerSettings(string[] lines) {
        string host=null, number=null;
        foreach(string raw in lines) {
            string line=raw.Trim();
            if(line.Length==0 || line.StartsWith("#")) continue;
            string[] pair=line.Split('=');
            if(pair.Length!=2) throw new FormatException("Expected IP=... or Port=... in server.ini.");
            string key=pair[0].Trim().ToLowerInvariant();
            if(key=="ip" && host==null) host=pair[1].Trim();
            else if(key=="port" && number==null) number=pair[1].Trim();
            else throw new FormatException("Unknown or repeated server.ini setting: "+key);
        }
        IPAddress ip;
        if(String.IsNullOrEmpty(host) || host.Contains("[") || host.Contains("]") ||
           !IPAddress.TryParse(host,out ip) || host.Contains("%") ||
           (ip.AddressFamily==AddressFamily.InterNetwork && ip.ToString()!=host))
            throw new FormatException("Set IP in server.ini to a dotted IPv4 or unbracketed IPv6 address.");
        int port;
        if(!Int32.TryParse(number,NumberStyles.None,CultureInfo.InvariantCulture,out port) || port<1 || port>65535)
            throw new FormatException("Set Port in server.ini to a number from 1 to 65535.");
        Address=Host(ip)+":"+port;
        if(ip.Equals(IPAddress.Any)) ip=IPAddress.Loopback;
        if(ip.Equals(IPAddress.IPv6Any)) ip=IPAddress.IPv6Loopback;
        Url="http://"+Host(ip)+":"+port+"/";
    }
    public static ServerSettings Read(string path) {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        if(!File.Exists(path)) File.WriteAllText(path,Defaults);
        return new ServerSettings(File.ReadAllLines(path));
    }
}
