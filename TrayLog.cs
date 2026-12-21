using System;
using System.IO;
using System.Text;

public sealed class TrayLog {
    readonly string folder, path;
    public readonly string Settings;
    readonly object gate = new object();
    public volatile string Warning;
    DateTime loaded;
    long maxBytes = 2000000;
    long maxMinutes;

    public TrayLog(string directory) : this(directory,directory) {}
    public TrayLog(string directory,string configDirectory) {
        folder = directory;
        path = Path.Combine(folder,"tray.log");
        Settings = Path.Combine(configDirectory,"NogonTray.ini");
    }
    bool Reload() {
        if(!File.Exists(Settings)) File.WriteAllText(Settings,ServerSettings.Defaults);
        DateTime changed = File.GetLastWriteTimeUtc(Settings);
        if(changed == loaded) return true;
        long kb = 2000, minutes = 0;
        foreach(string raw in File.ReadAllLines(Settings)) {
            string line = raw.Trim();
            if(line.Length==0 || line.StartsWith("#")) continue;
            string[] pair = line.Split('=');
            string key = pair[0].Trim().ToLowerInvariant();
            if(key=="ip" || key=="port") continue;
            int value;
            if(pair.Length!=2 || !Int32.TryParse(pair[1],out value) || value<0) return false;
            switch(key) {
                case "maxsizemb": kb=value*1000L; break;
                case "maxagehours": minutes=value*60L; break;
                // Retain compatibility with settings from older installations.
                case "maxsizekb": kb=value; break;
                case "maxageminutes": minutes=value; break;
                default: return false;
            }
        }
        if(kb==0 && minutes==0) return false;
        maxBytes = kb*1000L;
        maxMinutes = minutes;
        loaded = changed;
        return true;
    }
    public void Write(string message) {
        lock(gate) try {
            Directory.CreateDirectory(folder);
            try { Warning=Reload() ? null : "Invalid log limits in "+Settings+". Using previous limits."; }
            catch(IOException) { Warning="Cannot read "+Settings; }
            catch(UnauthorizedAccessException) { Warning="Cannot read "+Settings; }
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
        } catch(IOException) { Warning="Cannot write or rotate "+path; }
        catch(UnauthorizedAccessException) { Warning="Cannot write or rotate "+path; }
    }
}
