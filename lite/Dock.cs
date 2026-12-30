// Build with the .NET Framework 4.x C# compiler, no NuGet packages.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

sealed class Dock : Form {
    static readonly string Home = AppDomain.CurrentDomain.BaseDirectory;
    static readonly Color Ink = Color.FromArgb(25,31,44);
    static readonly Color Accent = Color.FromArgb(255,172,111);
    readonly FlowLayoutPanel strip = new FlowLayoutPanel();
    [STAThread]
    static int Main(string[] args) {
        if (args.Length == 1 && args[0] == "--self-test") return Test();
        using (var id = WindowsIdentity.GetCurrent()) {
            if (new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator)) {
                MessageBox.Show("Open Lite from a standard Windows session.", "WinRust Lite");
                return 1;
            }
        }
        Application.EnableVisualStyles();
        Application.Run(new Dock());
        return 0;
    }
    Dock() {
        Text = "WinRust Lite";
        BackColor = Ink;
        Font = new Font("Segoe UI", 10);
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        ShowInTaskbar = true;
        TopMost = true;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        strip.AutoSize = true;
        strip.WrapContents = false;
        strip.Padding = new Padding(6);
        Controls.Add(strip);
        strip.Controls.Add(new Label { Text="LITE", AutoSize=true, ForeColor=Accent, Margin=new Padding(9,12,10,0) });
        Add("Files", () => Run("rust-explorer.exe"));
        Add("Photos", () => {
            using (var dialog = new OpenFileDialog { Filter="Pictures|*.jpg;*.jpeg;*.png;*.gif;*.bmp;*.webp;*.tiff" })
                if (dialog.ShowDialog(this)==DialogResult.OK) Run("photoview.exe", dialog.FileName);
        });
        Add("Find", () => Browse(false));
        Add("Disk", () => Browse(true));
        Add("Processes", Processes);
        Add("Exit", Close);
        Shown += delegate {
            var a = Screen.FromControl(this).WorkingArea;
            Location = new Point(a.Left + Math.Max(0,(a.Width-Width)/2), a.Bottom-Height-12);
        };
        KeyPreview = true;
        KeyDown += (s,e) => { if (e.KeyCode == Keys.Escape) Close(); };
    }
    void Add(string name, Action action) {
        var b = new Button { Text=name, AutoSize=true, Height=36, FlatStyle=FlatStyle.Flat,
            BackColor=Color.FromArgb(44,55,73), ForeColor=Color.White, Cursor=Cursors.Hand };
        b.FlatAppearance.BorderSize = 0;
        b.Click += delegate {
            try { action(); } catch(Exception ex) { MessageBox.Show(this,ex.Message,Text); }
        };
        strip.Controls.Add(b);
    }
    static void Run(string file, string arg=null) {
        var path = Path.Combine(Home,file);
        if (!File.Exists(path)) throw new FileNotFoundException("Missing Lite component: "+file);
        Process.Start(new ProcessStartInfo(path, arg==null ? "" : "\""+arg+"\"") {
            UseShellExecute=false, WorkingDirectory=Home }).Dispose();
    }
    static Form Window(string title, out ListBox list, out Button button) {
        var f = new Form { Text=title, Width=810, Height=480, StartPosition=FormStartPosition.CenterScreen };
        list = new ListBox { Dock=DockStyle.Fill, HorizontalScrollbar=true, Font=new Font("Consolas",10) };
        button = new Button { Text="Refresh", Dock=DockStyle.Bottom, Height=36 };
        f.Controls.Add(list);
        f.Controls.Add(button);
        return f;
    }
    void Processes() {
        ListBox list; Button refresh;
        var view = Window("Processes  /  PID and working set", out list, out refresh);
        Action populate = () => {
            list.Items.Clear();
            foreach (var p in Process.GetProcesses()) using(p) {
                try { list.Items.Add(String.Format("{0,7}   {1,8:N1} MiB   {2}",p.Id,p.WorkingSet64/1048576.0,p.ProcessName)); }
                catch (InvalidOperationException) {}
                catch (System.ComponentModel.Win32Exception) {}
            }
        };
        refresh.Click += delegate { populate(); };
        populate(); view.Show(this);
    }
    void Browse(bool disk) {
        string root;
        using(var choose = new FolderBrowserDialog { ShowNewFolderButton=false, Description="Select a local folder" }) {
            if (choose.ShowDialog(this)!=DialogResult.OK) return;
            root=choose.SelectedPath;
        }
        var drive = new DriveInfo(Path.GetPathRoot(root));
        if (root.StartsWith(@"\\") || drive.DriveType==DriveType.Network ||
            (File.GetAttributes(root)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("Choose a local folder without a junction or symbolic link.");
        ListBox list; Button start;
        var view=Window((disk?"Largest files":"Find by name")+"  /  "+root,out list,out start);
        var query=new TextBox { Dock=DockStyle.Top, Font=Font, Visible=!disk };
        view.Controls.Add(query);
        start.Text=disk?"Scan folder":"Search";
        view.AcceptButton=start;
        var stop=new CancellationTokenSource();
        view.FormClosed += delegate { stop.Cancel(); };
        start.Click += async delegate {
            var term=query.Text.Trim();
            if (!disk && term.Length==0) { query.Focus(); return; }
            start.Enabled=false; query.Enabled=false; list.Items.Clear(); list.Items.Add("Scanning... Close this window to cancel.");
            try {
                var rows=await Task.Run(()=>Scan(root,term,disk,stop.Token));
                if (!view.IsDisposed) { list.Items.Clear(); list.Items.AddRange(rows.ToArray()); }
            } catch(OperationCanceledException) {}
              catch(Exception ex) { if (!view.IsDisposed) list.Items.Add(ex.Message); }
            finally { if (!view.IsDisposed) { start.Enabled=true; query.Enabled=true; } }
        };
        view.Show(this);
        if (disk) start.PerformClick(); else query.Focus();
    }
    static List<string> Scan(string root,string term,bool disk,CancellationToken cancel) {
        var todo=new Stack<string>(); todo.Push(root);
        var hits=new List<string>();
        var largest=new List<FileInfo>();
        long total=0; int count=0, skipped=0;
        while (todo.Count>0) {
            cancel.ThrowIfCancellationRequested();
            try {
                foreach(var entry in new DirectoryInfo(todo.Pop()).EnumerateFileSystemInfos()) {
                    cancel.ThrowIfCancellationRequested();
                    if ((entry.Attributes&FileAttributes.ReparsePoint)!=0) { skipped++; continue; }
                    if (entry is DirectoryInfo) { todo.Push(entry.FullName); continue; }
                    var file=(FileInfo)entry;
                    if (disk) {
                        total+=file.Length; count++; largest.Add(file);
                        if (largest.Count>=400) largest=largest.OrderByDescending(x=>x.Length).Take(100).ToList();
                    } else if (file.Name.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0) {
                        count++; if (hits.Count<500) hits.Add(file.FullName);
                    }
                }
            } catch(UnauthorizedAccessException) { skipped++; }
              catch(IOException) { skipped++; }
        }
        if (disk) hits.AddRange(largest.OrderByDescending(x=>x.Length).Take(100)
            .Select(x=>String.Format("{0,12:N2} MiB   {1}",x.Length/1048576.0,x.FullName)));
        hits.Insert(0,(disk?total+" logical bytes, ":"")+count+" files, showing "+hits.Count+" | skipped links/errors: "+skipped);
        return hits;
    }
    static int Test() {
        string dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
        Directory.CreateDirectory(Path.Combine(dir,"folder"));
        try {
            File.WriteAllBytes(Path.Combine(dir,"folder","a.PNG"),new byte[24]);
            File.WriteAllBytes(Path.Combine(dir,"b.txt"),new byte[3]);
            var files=Scan(dir,"png",false,CancellationToken.None);
            var sizes=Scan(dir,"",true,CancellationToken.None);
            if(files.Count!=2 || !files[1].EndsWith("a.PNG") || sizes.Count!=3 ||
               !sizes[0].StartsWith("27 logical bytes") || !sizes[1].EndsWith("a.PNG")) return 1;
            try { Scan(dir,"",true,new CancellationToken(true)); return 2; }
            catch(OperationCanceledException) { return 0; }
        } finally { Directory.Delete(dir,true); }
    }
}
