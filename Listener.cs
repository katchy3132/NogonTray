using System;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;

public static class Listener {
    [DllImport("iphlpapi.dll")]
    static extern uint GetExtendedTcpTable(IntPtr data,ref int length,bool sort,
        int family,int tableClass,int reserved);

    public static void CheckAvailable(IPEndPoint endpoint) {
        var listener = new TcpListener(endpoint);
        try {
            listener.ExclusiveAddressUse=true;
            listener.Start();
        } finally { listener.Stop(); }
    }

    // TCP_TABLE_OWNER_PID_LISTENER returns only listening sockets.
    public static bool Owns(IPEndPoint endpoint,int pid) {
        bool v6=endpoint.AddressFamily==AddressFamily.InterNetworkV6;
        int family=(int)endpoint.AddressFamily, length=0;
        if(GetExtendedTcpTable(IntPtr.Zero,ref length,false,family,3,0)!=122) return false;
        IntPtr data=Marshal.AllocHGlobal(length);
        try {
            if(GetExtendedTcpTable(data,ref length,false,family,3,0)!=0) return false;
            int stride=v6 ? 56 : 24;
            int count=Marshal.ReadInt32(data);
            if(count<0 || count>(length-4)/stride) return false;
            byte[] address=endpoint.Address.GetAddressBytes();
            for(int i=0;i<count;i++) {
                IntPtr row=IntPtr.Add(data,4+i*stride);
                if(Marshal.ReadInt32(row,stride-4)!=pid) continue;
                int port=(ushort)IPAddress.NetworkToHostOrder(Marshal.ReadInt16(row,v6 ? 20 : 8));
                if(port!=endpoint.Port) continue;
                int j=0;
                while(j<address.Length && Marshal.ReadByte(row,(v6 ? 0 : 4)+j)==address[j]) j++;
                if(j==address.Length) return true;
            }
            return false;
        } finally { Marshal.FreeHGlobal(data); }
    }
}
