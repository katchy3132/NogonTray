using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

public sealed class NogonService {
    [DllImport("advapi32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
    static extern IntPtr OpenSCManager(string machine,string database,uint access);
    [DllImport("advapi32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
    static extern IntPtr OpenService(IntPtr manager,string name,uint access);
    [DllImport("advapi32.dll", SetLastError=true)]
    static extern bool QueryServiceStatusEx(IntPtr service,int level,[Out] uint[] status,int size,out int needed);
    [DllImport("advapi32.dll")]
    static extern bool CloseServiceHandle(IntPtr handle);

    public readonly bool Managed;
    public readonly uint State;
    public readonly int Pid;
    public bool Running { get { return State==4; } }
    public bool Stopped { get { return State==1; } }

    public NogonService(string exe,string command,string description,uint state,int pid) {
        string prefix=command.StartsWith("\"") ? "\""+exe+"\"" : exe;
        Managed=command.StartsWith(prefix+" service run ",StringComparison.OrdinalIgnoreCase)
            && description=="Nogon search server. Managed by nogon service install.";
        State=state;
        Pid=pid;
    }

    public static NogonService Read(string exe) {
        IntPtr manager=OpenSCManager(null,null,1); // SC_MANAGER_CONNECT
        if(manager==IntPtr.Zero) throw new Win32Exception();
        try {
            IntPtr service=OpenService(manager,"Nogon",4); // SERVICE_QUERY_STATUS
            if(service==IntPtr.Zero) {
                int error=Marshal.GetLastWin32Error();
                if(error==1060) return null;
                throw new Win32Exception(error);
            }
            try {
                uint[] status=new uint[9]; // SERVICE_STATUS_PROCESS
                int needed;
                if(!QueryServiceStatusEx(service,0,status,36,out needed)) throw new Win32Exception();
                using(var key=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Nogon")) {
                    if(key==null) throw new InvalidOperationException("Cannot read Nogon service settings.");
                    return new NogonService(exe,(string)key.GetValue("ImagePath",""),
                        (string)key.GetValue("Description",""),status[1],(int)status[7]);
                }
            } finally { CloseServiceHandle(service); }
        } finally { CloseServiceHandle(manager); }
    }

    public static bool CanInstall(string exe) {
        var info=new ProcessStartInfo(exe,"service status") {
            UseShellExecute=false, CreateNoWindow=true, WorkingDirectory=Path.GetDirectoryName(exe)
        };
        using(var process=Process.Start(info)) {
            // Nogon returns 4 for an absent service and 3 for a stopped service.
            return process.WaitForExit(10000) && process.ExitCode==4;
        }
    }

    public static void Run(string exe,string action) {
        var info=new ProcessStartInfo(exe,"service "+action) {
            UseShellExecute=true, Verb="runas", WorkingDirectory=Path.GetDirectoryName(exe)
        };
        using(var process=Process.Start(info)) {
            process.WaitForExit();
            if(process.ExitCode!=0) throw new InvalidOperationException(
                "Nogon service "+action+" failed (exit "+process.ExitCode+"). Run nogon service status and check the service account permissions.");
        }
    }
}
