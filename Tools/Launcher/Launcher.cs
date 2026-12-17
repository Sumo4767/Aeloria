using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AeloriaLauncher
{
    internal static class Entry
    {
        [STAThread]
        static void Main()
        {
            System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                var store=InstallStore.UserStore();
                using(store.Lock())
                using(var service=new Releases())
                using(var window=new LauncherWindow(store,service,GameRunning,LaunchGame,true))Application.Run(window);
            }
            catch(IOException)
            {
                MessageBox.Show("Another launcher may be open, or Windows blocked access to the game installation folder.",
                    "Aeloria Launcher",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            }
            catch(InvalidDataException){MessageBox.Show("The game installation folder is not a safe local location.","Aeloria Launcher",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
            catch(UnauthorizedAccessException)
            {
                MessageBox.Show("Windows blocked access to the game installation folder.","Aeloria Launcher",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            }
        }

        internal static bool GameRunning()
        {
            var games=Process.GetProcessesByName("Aeloria");
            try{return games.Length!=0;}
            finally{foreach(var game in games)game.Dispose();}
        }
        internal static void LaunchGame(Installed game)
        {
            var config=new ProcessStartInfo(game.Exe){WorkingDirectory=Path.GetDirectoryName(game.Exe),UseShellExecute=false};
            using(var process=Process.Start(config))
            { if(process==null)throw new IOException("Windows did not start the game."); }
        }
    }

    internal sealed class LauncherWindow : Form
    {
        readonly InstallStore store;
        readonly Releases service;
        readonly Func<bool> running;
        readonly Action<Installed> launch;
        readonly Label installed,available,status;
        readonly Button play,update,previous,recheck,cancel;
        readonly ProgressBar progress;
        Installed[] builds=new Installed[0];
        Release release;
        CancellationTokenSource transfer;
        readonly CancellationTokenSource shutdown=new CancellationTokenSource();
        bool checking,downloading,starting,closePending;
        static readonly Color Paper=Color.FromArgb(237,223,198),Muted=Color.FromArgb(183,182,194),
            Ground=Color.FromArgb(24,24,34),Panel=Color.FromArgb(39,37,50),Border=Color.FromArgb(110,95,105),
            Accent=Color.FromArgb(224,179,114),Ink=Color.FromArgb(30,23,36);

        internal LauncherWindow(InstallStore store,Releases service,Func<bool> running,Action<Installed> launch,bool autoCheck)
        {
            this.store=store;this.service=service;this.running=running;this.launch=launch;
            Text="Aeloria Launcher";StartPosition=FormStartPosition.CenterScreen;
            FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
            AutoScaleMode=AutoScaleMode.Dpi;ClientSize=new Size(540,360);
            BackColor=Ground;ForeColor=Paper;Font=new Font("Segoe UI",10);
            var rule=new Panel{BackColor=Accent,Dock=DockStyle.Top,Height=3};
            var title=LabelAt("AELORIA",28,24,480,54,Paper);
            title.Font=new Font("Georgia",29,FontStyle.Bold);
            var subtitle=LabelAt("WINDOWS GAME LAUNCHER",32,82,480,24,Accent);
            subtitle.Font=new Font("Segoe UI",9,FontStyle.Bold);
            var banner=new Panel{Left=32,Top=113,Width=476,Height=72,BackColor=Panel};
            installed=LabelAt("",12,6,446,28,Paper);
            available=LabelAt("",12,32,446,28,Muted);
            banner.Controls.Add(installed);banner.Controls.Add(available);
            status=LabelAt("",32,200,473,52,Muted);
            status.AutoEllipsis=true;
            progress=new ProgressBar{Left=32,Top=259,Width=316,Height=14,Visible=false,Style=ProgressBarStyle.Continuous};
            cancel=MakeButton("Cancel",361,251,147,false);cancel.Visible=false;
            update=MakeButton("Install",32,298,115,true);
            play=MakeButton("Play",157,298,105,true);
            previous=MakeButton("Play previous",272,298,119,false);
            recheck=MakeButton("Check again",401,298,107,false);
            update.Name="InstallUpdate";play.Name="Play";previous.Name="PlayPrevious";recheck.Name="CheckAgain";status.Name="Status";
            play.Click+=(s,e)=>Play(false);previous.Click+=(s,e)=>Play(true);
            recheck.Click+=async (s,e)=>await Check();
            update.Click+=async (s,e)=>await UpdateGame();
            cancel.Click+=(s,e)=>{if(transfer!=null)transfer.Cancel();};
            Controls.AddRange(new Control[]{rule,title,subtitle,banner,status,progress,cancel,update,play,previous,recheck});
            ReadInstalls();
            status.Text=builds.Length==0?"Check for an official release to install the game.":"You can play your installed copy offline.";
            RefreshButtons();
            if(autoCheck)Shown+=async (s,e)=>await Check();
            FormClosing+=(s,e)=>{
                if(downloading)
                {
                    e.Cancel=true;closePending=true;transfer.Cancel();
                    status.Text="Cancelling safely…";
                }
                else shutdown.Cancel();
            };
        }
        static Label LabelAt(string text,int x,int y,int w,int h,Color color)
        {
            return new Label{Text=text,Left=x,Top=y,Width=w,Height=h,ForeColor=color,
                TextAlign=ContentAlignment.MiddleLeft,AutoSize=false};
        }
        static Button MakeButton(string text,int x,int y,int w,bool prominent)
        {
            var button=new Button{Text=text,Left=x,Top=y,Width=w,Height=33,UseVisualStyleBackColor=false,
                FlatStyle=FlatStyle.Flat,BackColor=prominent?Accent:Panel,ForeColor=prominent?Ink:Paper,
                Font=new Font("Segoe UI Semibold",9,FontStyle.Bold)};
            button.FlatAppearance.BorderColor=Border;
            return button;
        }
        void ReadInstalls()
        {
            builds=store.InstalledVersions();
            installed.Text=builds.Length==0?"Installed: none":"Installed: "+builds[0].Tag+
                (builds.Length>1?"     •     Previous: "+builds[1].Tag:"");
        }
        bool HasUpdate()
        {
            return release!=null&&(builds.Length==0||release.Version.CompareTo(builds.Max(i=>i.Version))>0);
        }
        void RefreshButtons()
        {
            bool work=downloading||starting;
            bool has=HasUpdate();
            update.Enabled=!checking&&!work&&has;
            update.Text=builds.Length==0?"Install":"Update";
            play.Enabled=!work&&builds.Length!=0;
            previous.Enabled=!work&&builds.Length>1;
            recheck.Enabled=!checking&&!work;
            AcceptButton=play.Enabled?play:(!checking&&update.Enabled?update:null);
            available.Text=checking?"Checking GitHub for game updates…":
                release==null?"Update channel: official Windows previews":
                "Latest official release: "+release.Tag+(has?" (available)":"");
        }
        internal async Task Check()
        {
            if(checking||downloading)return;
            checking=true;RefreshButtons();
            if(!starting)status.Text="Checking for the newest official Windows build…";
            try
            {
                release=await service.CheckAsync(shutdown.Token);
                if(IsDisposed||shutdown.IsCancellationRequested)return;
                if(release==null)status.Text="No published Windows release with a verified checksum is available.";
                else if(HasUpdate())status.Text=(builds.Length==0?"Install":"Update to")+" "+release.Tag+" ("+
                    (release.Size/(1024.0*1024)).ToString("0.#")+" MB). Nothing downloads until you choose.";
                else status.Text="Your installed game is up to date.";
            }
            catch(Exception ex)
            {
                if(!(ex is IOException||ex is InvalidDataException||ex is System.Net.Http.HttpRequestException||ex is OperationCanceledException||ex is InvalidOperationException||ex is ArgumentException))throw;
                if(IsDisposed||shutdown.IsCancellationRequested)return;
                release=null;
                status.Text=builds.Length==0?"Couldn’t check GitHub. Connect to the internet and choose Check again.":
                    "Couldn’t check GitHub. Play still works with your installed copy.";
            }
            finally{checking=false;if(!IsDisposed&&!shutdown.IsCancellationRequested)RefreshButtons();}
        }

        internal async Task UpdateGame()
        {
            if(checking||downloading||!HasUpdate())return;
            if(running()){status.Text="Close Aeloria before installing or updating.";return;}
            downloading=true;transfer=new CancellationTokenSource();progress.Value=0;progress.Visible=true;
            cancel.Visible=true;RefreshButtons();
            status.Text="Downloading "+release.Tag+" from GitHub…";
            int lastPercent=0;
            var bytes=new Progress<int>(pct=>{
                if(!downloading||IsDisposed)return;
                lastPercent=Math.Max(pct,lastPercent);progress.Value=lastPercent;
                if(lastPercent<100)status.Text="Downloading "+release.Tag+" from GitHub… "+lastPercent+"%";
            });
            var steps=new Progress<string>(step=>{
                if(!downloading||IsDisposed)return;
                if(step.StartsWith("Verifying",StringComparison.Ordinal))progress.Value=100;
                status.Text=step;
            });
            try
            {
                var result=await store.InstallAsync(release,service,running,bytes,steps,transfer.Token);
                ReadInstalls();
                status.Text=result.Tag+" is ready. Choose Play to start Aeloria.";
            }
            catch(OperationCanceledException){status.Text="Install cancelled or timed out. Existing copies were kept.";}
            catch(InvalidDataException ex){status.Text=ex.Message;}
            catch(InvalidOperationException ex){status.Text=ex.Message;}
            catch(Exception ex)
            { if(!(ex is IOException||ex is UnauthorizedAccessException||ex is System.Net.Http.HttpRequestException))throw; status.Text="Install could not finish. Check disk space and connectivity. Existing copies were kept."; }
            finally
            {
                transfer.Dispose();transfer=null;downloading=false;progress.Visible=false;cancel.Visible=false;
                ReadInstalls();RefreshButtons();
                if(closePending)Close();
            }
        }

        internal void Play(bool usePrevious)
        {
            if(downloading||starting)return;
            ReadInstalls();
            int pos=usePrevious?1:0;
            if(builds.Length<=pos){status.Text="That installed copy was not found.";RefreshButtons();return;}
            if(running()){status.Text="Aeloria is already running.";return;}
            starting=true;RefreshButtons();
            try
            {
                launch(builds[pos]);
                status.Text="Started Aeloria "+builds[pos].Tag+".";
            }
            catch(Exception ex)
            {
                if(!(ex is IOException||ex is UnauthorizedAccessException||ex is System.ComponentModel.Win32Exception))throw;
                status.Text=builds.Length>1?"Windows couldn’t start that copy. Try the other installed version.":
                    "Windows couldn’t start Aeloria. Check the installed game files.";
            }
            finally{starting=false;RefreshButtons();}
        }
    }
}
