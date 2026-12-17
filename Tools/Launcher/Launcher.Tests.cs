using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace AeloriaLauncher
{
    internal static class LauncherTests
    {
        static int passing;
        static void Check(bool pass,string message)
        {
            if(!pass)throw new Exception("FAIL: "+message);
            passing++;
            Console.WriteLine("PASS "+message);
        }
        static void Reject(Action action,string reason)
        {
            try{action();}
            catch(Exception ex)
            {
                if(!(ex is IOException||ex is InvalidDataException||ex is InvalidOperationException||ex is OperationCanceledException))throw;
                Check(true,reason);return;
            }
            Check(false,reason);
        }
        static string Hash(byte[] bytes)
        {
            using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
        }
        static Release Info(string tag,byte[] payload)
        {
            Version version;
            Releases.TryTag(tag,out version);
            string file="Aeloria-"+tag+"-windows-x64.zip";
            return new Release(tag,version,file,Hash(payload),payload.LongLength,new Uri(Releases.ReleasePage+"/download/"+tag+"/"+file));
        }
        static object Item(Release release,bool draft=false,string digest=null,string link=null)
        {
            return new Dictionary<string,object>{
                {"tag_name",release.Tag},{"draft",draft},{"prerelease",true},{"published_at","2026-12-17T10:18:09Z"},
                {"assets",new[]{new Dictionary<string,object>{
                    {"name",release.Name},{"size",release.Size},{"digest",digest??"sha256:"+release.Digest},
                    {"state","uploaded"},{"browser_download_url",link??release.Download.AbsoluteUri}
                }}}
            };
        }
        static string Json(params object[] releases){return new JavaScriptSerializer().Serialize(releases);}
        static void Add(ZipArchive archive,string path,string text,int attributes=0)
        {
            var entry=archive.CreateEntry(path);
            if(attributes!=0)entry.ExternalAttributes=attributes;
            using(var writer=new StreamWriter(entry.Open()))writer.Write(text);
        }
        static byte[] Zip(string label,Action<ZipArchive> add=null)
        {
            using(var data=new MemoryStream())
            {
                using(var zip=new ZipArchive(data,ZipArchiveMode.Create,true))
                {
                    Add(zip,"Aeloria/Aeloria.exe","test fixture, not executable "+label);
                    Add(zip,"Aeloria/UnityPlayer.dll","fixture Unity zip layout");
                    Add(zip,"Aeloria/Aeloria_Data/globalgamemanagers","different game version "+label);
                    if(add!=null)add(zip);
                }
                return data.ToArray();
            }
        }
        static string StageFile(string root,byte[] payload)
        {
            string path=Path.Combine(root,"fixture-"+Guid.NewGuid().ToString("N")+".zip");
            File.WriteAllBytes(path,payload);return path;
        }
        sealed class FakeGithub : HttpMessageHandler
        {
            internal readonly List<Uri> Requests=new List<Uri>();
            internal string Index;
            internal byte[] Blob;
            internal bool Offline,BadRedirect,ShortResponse;
            internal Uri Canonical;
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage ask,CancellationToken token)
            {
                Requests.Add(ask.RequestUri);
                if(Offline)throw new HttpRequestException("Test network unplugged.");
                var result=new HttpResponseMessage(HttpStatusCode.OK);
                if(ask.RequestUri==Releases.Index)result.Content=new StringContent(Index);
                else if(ask.RequestUri==Canonical)
                {
                    result.StatusCode=HttpStatusCode.Found;
                    result.Headers.Location=new Uri(BadRedirect?"https://github.com.offsite.example/asset":
                        "https://release-assets.githubusercontent.com/github-production-release-asset/preview");
                }
                else result.Content=new ByteArrayContent(ShortResponse?Blob.Take(Blob.Length/2).ToArray():Blob);
                return Task.FromResult(result);
            }
        }

        static T Field<T>(object target,string name)
        {
            return (T)target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(target);
        }
        static void Click(LauncherWindow screen,string field)
        {
            var click=typeof(Button).GetMethod("OnClick",BindingFlags.Instance|BindingFlags.NonPublic);
            click.Invoke(Field<Button>(screen,field),new object[]{EventArgs.Empty});
            WaitForWindow(screen);
        }
        static void WaitForWindow(LauncherWindow screen)
        {
            var timeout=DateTime.UtcNow.AddSeconds(15);
            while(Field<bool>(screen,"checking")||Field<bool>(screen,"downloading"))
            {
                if(DateTime.UtcNow>=timeout)throw new TimeoutException("Launcher UI did not finish quickly.");
                Application.DoEvents();Thread.Sleep(12);
            }
            Application.DoEvents();
        }

        [STAThread]
        static int Main(string[] args)
        {
            string root=Path.Combine(Path.GetTempPath(),"AeloriaLauncherTest-"+Guid.NewGuid().ToString("N").Substring(0,16));
            Directory.CreateDirectory(root);
            try
            {
                Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
                string marker=Path.Combine(root,"separate-saves-marker.txt");
                File.WriteAllText(marker,"untouched");
                var store=new InstallStore(Path.Combine(root,"Install"));
                var v1=Zip("previous");
                var v2=Zip("next");
                var old=Info("v0.1.0",v1);
                var next=Info("v0.2.0",v2);
                var draft=Info("v0.3.0",v2);
                var spoof=Info("v0.4.0",v2);
                var missing=Info("v0.5.0",v2);
                var releaseJson=Json(Item(draft,true),Item(spoof,false,null,"https://github.com.example.org/a"),Item(old),
                    Item(missing,false,"missing"),Item(next));
                var selected=Releases.Select(releaseJson);
                Check(selected!=null&&selected.Tag==next.Tag&&selected.Digest==next.Digest,
                    "select the newest canonical published version, including previews, no drafts or spoofed/digestless assets");
                Version invalid;
                Check(!Releases.TryTag("v00.2.0",out invalid)&&!Releases.TryTag("v1.2.3-beta",out invalid)&&
                    !Releases.TryTag("v1.2.3/../../a",out invalid),"reject noncanonical versions and install path names");
                Check(!Releases.Trusted(new Uri("https://github.com:8123"),"github.com")&&
                    !Releases.Trusted(new Uri("http://github.com"),"github.com")&&
                    !Releases.Trusted(new Uri("https://user@github.com"),"github.com"),"require HTTPS default port and no credentials");
                Check(Releases.DownloadRedirect(next.Download,new Uri("https://objects.githubusercontent.com/anything")).Host==
                    "objects.githubusercontent.com","allow only the known standalone release CDN origins");

                using(store.Lock())Reject(()=>{using(var duplicate=store.Lock()){}}, "one updater can own each install");
                var fake=new FakeGithub{Index=releaseJson,Blob=v2,Canonical=next.Download};
                using(var service=new Releases(fake))
                {
                    var output=Path.Combine(root,"stream.zip");
                    fake.BadRedirect=true;
                    Reject(()=>service.DownloadAsync(next,output,null,CancellationToken.None).GetAwaiter().GetResult(),"reject an untrusted redirect before contacting it");
                    Check(!fake.Requests.Any(r=>r.Host.Contains("offsite")),"no request reached the spoofed host");
                    fake.BadRedirect=false;fake.ShortResponse=true;
                    Reject(()=>service.DownloadAsync(next,output,null,CancellationToken.None).GetAwaiter().GetResult(),"reject an HTTP length differing from the official metadata");
                    fake.ShortResponse=false;
                    service.DownloadAsync(next,output,null,CancellationToken.None).GetAwaiter().GetResult();
                    Check(File.ReadAllBytes(output).SequenceEqual(v2),"stream exact ZIP bytes through the official redirect chain");
                    var first=store.InstallFixtureArchive(old,StageFile(root,v1),()=>false,CancellationToken.None);
                    Check(first.Tag==old.Tag&&store.InstalledVersions()[0].Tag==old.Tag,"atomic first install on a clean root");

                    var recorded=new List<string>();
                    bool gameRunning=false;
                    using(var screen=new LauncherWindow(store,service,()=>gameRunning,build=>recorded.Add(build.Tag),false))
                    {
                        int req=fake.Requests.Count;
                        Click(screen,"recheck");
                        Check(fake.Requests.Count==req+1&&store.InstalledVersions().Length==1&&Field<Button>(screen,"update").Enabled,
                            "the real Check Again control reports an update without downloading or installing");
                        gameRunning=true;
                        Click(screen,"update");
                        Check(fake.Requests.Count==req+1&&Field<Label>(screen,"status").Text.Contains("Close Aeloria"),
                            "the real Update button refuses to run while the game is already open");
                        gameRunning=false;
                        Click(screen,"update");
                        Check(store.InstalledVersions().Select(v=>v.Tag).SequenceEqual(new[]{next.Tag,old.Tag})&&
                            recorded.Count==0,"the real Update control swaps the active version, keeps the old copy, and never auto-launches");
                        fake.Offline=true;
                        Click(screen,"recheck");
                        Check(Field<Button>(screen,"play").Enabled&&Field<Label>(screen,"status").Text.Contains("installed copy"),
                            "a failed GitHub check leaves Play available");
                        Click(screen,"play");Click(screen,"previous");
                        Check(recorded.SequenceEqual(new[]{next.Tag,old.Tag}),"the real Play and Play Previous controls select exact installed versions offline");
                    }

                    File.Delete(store.InstalledVersions()[0].Exe); // only a synthetic temporary fixture
                    Check(store.InstalledVersions()[0].Tag==old.Tag,"missing current executable falls back to the previous install");
                    string noChange=File.ReadAllText(Path.Combine(root,"Install","active.txt"));
                    var attacked=Info("v0.6.0",v2);
                    Reject(()=>store.InstallFixtureArchive(attacked,StageFile(root,v1),()=>false,CancellationToken.None),
                        "digest and/or size mismatch stops before install");
                    foreach(var path in new[]{"../escaped.txt","/absolute.txt","C:/absolute.txt","x.txt:alternate","out/NUL .txt","dir./bad","x//empty"})
                    {
                        var bad=Zip(path,zip=>Add(zip,path,"no"));
                        Reject(()=>store.InstallFixtureArchive(Info("v1.0.0",bad),StageFile(root,bad),()=>false,CancellationToken.None),
                            "unsafe ZIP path denied: "+path);
                    }
                    var dup=Zip("duplicate",zip=>Add(zip,"aeloria/aeloria.EXE","duplicate"));
                    Reject(()=>store.InstallFixtureArchive(Info("v1.0.0",dup),StageFile(root,dup),()=>false,CancellationToken.None),
                        "case-insensitive duplicated ZIP path refused");
                    var link=Zip("link",zip=>Add(zip,"Aeloria/Link","../goal",unchecked((int)0xa0000000)));
                    Reject(()=>store.InstallFixtureArchive(Info("v1.0.0",link),StageFile(root,link),()=>false,CancellationToken.None),
                        "symlink refused even with an otherwise matching digest");
                    var badCount=(byte[])v1.Clone();badCount[badCount.Length-12]=255;badCount[badCount.Length-11]=255;
                    Reject(()=>store.InstallFixtureArchive(Info("v1.0.0",badCount),StageFile(root,badCount),()=>false,CancellationToken.None),
                        "oversized/malformed central directory is denied before extraction");
                    var cancelled=new CancellationToken(true);
                    Reject(()=>store.InstallFixtureArchive(Info("v1.0.0",v2),StageFile(root,v2),()=>false,cancelled),"cancelled update leaves active version intact");
                    Check(File.ReadAllText(Path.Combine(root,"Install","active.txt"))==noChange&&
                        store.InstalledVersions()[0].Tag==old.Tag&&!Directory.EnumerateDirectories(Path.Combine(root,"Install"),"stage-*").Any()&&
                        File.ReadAllText(marker)=="untouched","failed installs clean only their own staging; prior install and separate data unchanged");
                }

                if(args.Length==1)
                {
                    byte[] archive=File.ReadAllBytes(args[0]);
                    const string published="bc3d8efd0aca1f8ccf457a654d21c0b71fa5c92a624e920f7fd592957d454fa3";
                    var ship=Info("v0.2.0",archive);
                    Check(ship.Size==40981473&&ship.Digest==published,"real v0.2.0 ZIP matches published GitHub digest and byte size");
                    var real=new InstallStore(Path.Combine(root,"Real"));
                    var install=real.InstallFixtureArchive(ship,args[0],()=>false,CancellationToken.None);
                    Check(File.Exists(install.Exe)&&File.Exists(Path.Combine(Path.GetDirectoryName(install.Exe),"Aeloria_Data","level0")),
                        "real v0.2.0 Unity archive verifies and stages; the game was not launched");
                }
                Console.WriteLine("LAUNCHER_PASS "+passing.ToString(CultureInfo.InvariantCulture)+" checks");
                return 0;
            }
            catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
            finally
            {
                if(Path.GetDirectoryName(root)==Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar)&&
                    Path.GetFileName(root).StartsWith("AeloriaLauncherTest-",StringComparison.Ordinal)&&Directory.Exists(root))
                    Directory.Delete(root,true);
            }
        }
    }
}
