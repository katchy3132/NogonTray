using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

sealed class NogonTray : ApplicationContext {
    ServerSettings server = new ServerSettings(ServerSettings.Defaults.Split('\n'));
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    static readonly string Home = AppDomain.CurrentDomain.BaseDirectory;
    static readonly string Exe = Path.Combine(Home,"nogon.exe");
    static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    static readonly string Config = Path.Combine(Local,@"nogon\config.yml");
    static readonly string Logs = Path.Combine(Local,"NogonTray");
    static readonly string LogFile = Path.Combine(Logs,"tray.log");
    static readonly TrayLog Logger = new TrayLog(Logs,Home);
    readonly NotifyIcon icon = new NotifyIcon();
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 3000 };
    readonly ToolStripMenuItem status, start, stop, restart, login;
    readonly Icon green = Dot(Color.LimeGreen), red = Dot(Color.Red), orange = Dot(Color.DarkOrange);
    Process owned;
    string lastWarning;
    bool busy, checking, closing;
    int generation;

    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
    [DllImport("kernel32.dll")] static extern bool AttachConsole(uint pid);
    [DllImport("kernel32.dll")] static extern bool FreeConsole();
    [DllImport("kernel32.dll")] static extern uint GetConsoleProcessList([Out] uint[] ids,uint size);
    [DllImport("kernel32.dll")] static extern bool SetConsoleCtrlHandler(IntPtr handler, bool ignore);
    [DllImport("kernel32.dll")] static extern bool GenerateConsoleCtrlEvent(uint signal,uint group);

    static Icon Dot(Color color) {
        using(var b = new Bitmap(32,32))
        using(var g = Graphics.FromImage(b))
        using(var brush = new SolidBrush(color))
        using(var stream=typeof(NogonTray).Assembly.GetManifestResourceStream("nogon.png"))
        using(var logo=Image.FromStream(stream)) {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.DrawImage(logo,0,0,30,30);
            g.FillEllipse(Brushes.Black,13,13,19,19);
            g.FillEllipse(Brushes.White,14,14,17,17);
            g.FillEllipse(brush,16,16,13,13);
            IntPtr h = b.GetHicon();
            try { return (Icon)Icon.FromHandle(h).Clone(); } finally { DestroyIcon(h); }
        }
    }
    static void Log(string message) { Logger.Write(message); }
    static Process Find(ServerSettings settings) {
        int session=Process.GetCurrentProcess().SessionId;
        foreach(var p in Process.GetProcessesByName("nogon")) {
            try {
                if(p.SessionId == session && Listener.Owns(settings.Endpoint,p.Id) &&
                   String.Equals(p.MainModule.FileName,Exe,StringComparison.OrdinalIgnoreCase)) return p;
            } catch(InvalidOperationException) {} catch(System.ComponentModel.Win32Exception) {}
            p.Dispose();
        }
        return null;
    }
    bool Ready() {
        try {
            var req = (HttpWebRequest)WebRequest.Create(server.Url);
            req.Proxy = null;
            req.Timeout = 1500;
            req.AllowAutoRedirect = false;
            using(var response = req.GetResponse()) return true;
        } catch(WebException e) { if(e.Response!=null) e.Response.Close(); return false; }
    }
    static void Open(string path) {
        Process.Start(new ProcessStartInfo(path){UseShellExecute=true});
    }
    ToolStripMenuItem Item(string text,Action action) {
        var item = new ToolStripMenuItem(text);
        item.Click += delegate { try { action(); } catch(Exception e) { Error(e); } };
        menu.Items.Add(item);
        return item;
    }
    static void Error(Exception e) {
        Log(e.Message);
        MessageBox.Show(e.Message,"Nogon Tray",MessageBoxButtons.OK,MessageBoxIcon.Warning);
    }
    void ShowState(string text,Icon image) {
        if(status.Text!=text) Log(text);
        status.Text = icon.Text = text;
        icon.Icon = image;
    }
    async void Check() {
        if(busy || checking || closing) return;
        string warning=Logger.Warning;
        if(warning!=null && warning!=lastWarning)
            icon.ShowBalloonTip(8000,"NogonTray logging",warning,ToolTipIcon.Warning);
        lastWarning=warning;
        checking = true;
        int version = generation;
        try {
            using(var p = Find(server)) {
                bool running = p!=null || (owned!=null && !owned.HasExited);
                bool ready = p!=null && await Task.Run((Func<bool>)Ready);
                if(closing || version!=generation) return;
                ShowState(!running ? "Nogon - Stopped" : ready ? "Nogon - Running" : "Nogon - Waiting for server",
                    !running ? red : ready ? green : orange);
                start.Enabled = !running;
                stop.Enabled = restart.Enabled = running;
            }
        } finally { checking=false; }
    }
    void Launch() {
        if(!File.Exists(Exe)) throw new FileNotFoundException("Place NogonTray.exe beside nogon.exe.");
        if(owned!=null) {
            if(!owned.HasExited) throw new InvalidOperationException("A server is still starting.");
            owned.Dispose();
            owned=null;
        }
        var child = new Process { StartInfo = new ProcessStartInfo(Exe,"listen --address "+server.Address) {
            WorkingDirectory=Home, UseShellExecute=false, CreateNoWindow=true,
            RedirectStandardOutput=true, RedirectStandardError=true
        }};
        DataReceivedEventHandler output = (s,e)=> { if(e.Data!=null) Log(e.Data); };
        child.OutputDataReceived+=output;
        child.ErrorDataReceived+=output;
        child.Start();
        owned=child;
        owned.BeginOutputReadLine();
        owned.BeginErrorReadLine();
        Log("Started server PID "+owned.Id);
    }
    static bool RequestStop(Process p) {
        if(!AttachConsole((uint)p.Id)) return false;
        try {
            // Ctrl+C broadcasts to the entire console. Never signal a shared terminal.
            uint[] ids = new uint[2];
            if(GetConsoleProcessList(ids,2)!=2 || Array.IndexOf(ids,(uint)p.Id)<0 ||
               !SetConsoleCtrlHandler(IntPtr.Zero,true) || !GenerateConsoleCtrlEvent(0,0)) return false;
            return p.WaitForExit(10000);
        } finally { FreeConsole(); }
    }
    bool Shutdown(Process p) {
        if(p.HasExited) return true;
        if(p!=owned && !Listener.Owns(server.Endpoint,p.Id)) return false;
        if(RequestStop(p)) return true;
        if(p.HasExited) return true;
        if(MessageBox.Show("Could not stop Nogon gracefully. Force stop it? Active writes may be interrupted.",
            "Nogon Tray",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes) return false;
        p.Kill();
        return p.WaitForExit(5000);
    }
    async Task StartChecked(ServerSettings target) {
        server=target;
        Launch();
        for(int i=0;i<50;i++) {
            await Task.Delay(200);
            if(owned.HasExited) throw new InvalidOperationException("Nogon exited during startup. See View logs.");
            if(Listener.Owns(target.Endpoint,owned.Id)) return;
        }
        if(!owned.HasExited)
            return; // Slow index startup stays orange until the listener is ready.
        throw new TimeoutException("Nogon did not listen on "+target.Address);
    }
    async void Change(bool halt,bool run,bool exit=false) {
        if(busy) return;
        busy=true;
        generation++;
        menu.Enabled=false;
        ShowState(halt ? "Nogon - Stopping" : "Nogon - Starting",orange);
        try {
            var previous=server;
            var next=run ? ServerSettings.Read(Logger.Settings) : previous;
            bool changing=next.Address!=previous.Address;
            using(var external=Find(halt ? previous : next)) {
                var p=owned!=null && !owned.HasExited ? owned : external;
                if(run && p!=null && !halt) { server=next; return; }
                if(run && (p==null || changing)) Listener.CheckAvailable(next.Endpoint);
                if(halt && p!=null && !await Task.Run(()=>Shutdown(p))) return;
                if(run) {
                    Exception startError=null;
                    try { await StartChecked(next); }
                    catch(Exception failure) {
                        if(!changing || p==null || (owned!=null && !owned.HasExited)) throw;
                        startError=failure;
                    }
                    if(startError!=null) {
                        await StartChecked(previous);
                        throw new Exception(startError.Message+" Restored "+previous.Address+". Check NogonTray.ini.");
                    }
                }
            }
            if(exit) { closing=true; ExitThread(); }
        } catch(Exception e) { Error(e); }
        finally { busy=false; if(!closing) { menu.Enabled=true; Check(); } }
    }
    public NogonTray() {
        status=Item("Nogon",()=>{});
        status.Enabled=false;
        menu.Items.Add(new ToolStripSeparator());
        Item("Open Nogon",()=>Open(server.Url));
        start=Item("Start",()=>Change(false,true));
        stop=Item("Stop",()=>Change(true,false));
        restart=Item("Restart",()=>Change(true,true));
        menu.Items.Add(new ToolStripSeparator());
        Item("View logs",()=>Open(LogFile));
        Item("Nogon configuration",()=>Process.Start(Path.Combine(Environment.SystemDirectory,"notepad.exe"),"\""+Config+"\""));
        Item("NogonTray configuration",()=>Process.Start(Path.Combine(Environment.SystemDirectory,"notepad.exe"),"\""+Logger.Settings+"\""));
        login=Item("Start with Windows",ToggleLogin);
        login.Checked=Registry.GetValue(@"HKEY_CURRENT_USER\"+RunKey,"NogonTray",null)!=null;
        menu.Items.Add(new ToolStripSeparator());
        Item("Exit and stop Nogon",()=>Change(true,false,true));
        icon.ContextMenuStrip=menu;
        icon.DoubleClick+=delegate { try { Open(server.Url); } catch(Exception e) { Error(e); } };
        icon.Icon=orange;
        icon.Visible=true;
        timer.Tick+=delegate { Check(); };
        timer.Start();
        Change(false,true);
    }
    void ToggleLogin() {
        using(var key=Registry.CurrentUser.CreateSubKey(RunKey)) {
            if(login.Checked) key.DeleteValue("NogonTray",false);
            else key.SetValue("NogonTray","\""+Application.ExecutablePath+"\"");
            login.Checked=!login.Checked;
        }
    }
    protected override void ExitThreadCore() {
        timer.Dispose();
        icon.Visible=false;
        icon.Dispose();
        menu.Dispose();
        green.Dispose(); red.Dispose(); orange.Dispose();
        base.ExitThreadCore();
    }
    [STAThread] static void Main(string[] args) {
        if(args.Length==1 && args[0]=="--stop-server") {
            try {
                using(var p=Find(ServerSettings.Read(Logger.Settings)))
                    Environment.ExitCode = p!=null && RequestStop(p) ? 0 : 1;
            } catch(Exception e) { Log(e.Message); Environment.ExitCode=1; }
            return;
        }
        bool first;
        using(var mutex=new Mutex(true,@"Local\NogonTray.Single",out first)) {
            if(!first) return;
            Application.EnableVisualStyles();
            Application.Run(new NogonTray());
        }
    }
}
