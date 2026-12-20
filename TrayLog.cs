using System;
using System.IO;
using System.Text;

public sealed class TrayLog {
    readonly string folder, path;
    public readonly string Settings;
    readonly object gate = new object();
    const string Defaults = "# Rotate before the next entry when either limit is reached.\r\n" +
        "# Use whole numbers. 0 disables that limit. Keep at least one enabled.\r\n" +
        "# 2000 KB = 2 MB. 1440 minutes = 24 hours.\r\nMaxSizeKB=2000\r\nMaxAgeMinutes=0\r\n";
    DateTime loaded;
    long maxBytes = 2000000;
    int maxMinutes;

    public TrayLog(string directory) {
        folder = directory;
        path = Path.Combine(folder,"tray.log");
        Settings = Path.Combine(folder,"logging.ini");
    }
    void Reload() {
        if(!File.Exists(Settings)) File.WriteAllText(Settings,Defaults);
        DateTime changed = File.GetLastWriteTimeUtc(Settings);
        if(changed == loaded) return;
        int kb = 2000, minutes = 0;
        foreach(string raw in File.ReadAllLines(Settings)) {
            string line = raw.Trim();
            if(line.Length==0 || line.StartsWith("#")) continue;
            string[] pair = line.Split('=');
            int value;
            if(pair.Length!=2 || !Int32.TryParse(pair[1],out value) || value<0) return;
            switch(pair[0].Trim().ToLowerInvariant()) {
                case "maxsizekb": kb=value; break;
                case "maxageminutes": minutes=value; break;
                default: return;
            }
        }
        if(kb==0 && minutes==0) return;
        maxBytes = kb*1000L;
        maxMinutes = minutes;
        loaded = changed;
    }
    public void Write(string message) {
        lock(gate) try {
            Directory.CreateDirectory(folder);
            try { Reload(); } catch(IOException) {} catch(UnauthorizedAccessException) {}
            string entry = DateTime.Now.ToString("s")+" "+message+Environment.NewLine;
            var file = new FileInfo(path);
            bool fresh = !file.Exists || file.Length==0;
            if(!fresh && ((maxBytes>0 && file.Length+Encoding.UTF8.GetByteCount(entry)>maxBytes) ||
               (maxMinutes>0 && (DateTime.UtcNow-file.CreationTimeUtc).TotalMinutes>=maxMinutes))) {
                File.Copy(path,path+".old",true);
                File.WriteAllText(path,entry);
                fresh = true;
            } else File.AppendAllText(path,entry);
            // Windows can retain the previous creation time after a file is replaced.
            if(fresh) File.SetCreationTimeUtc(path,DateTime.UtcNow);
        } catch(IOException) {} catch(UnauthorizedAccessException) {}
    }
}
