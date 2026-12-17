using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace AeloriaLauncher
{
    internal sealed class Release
    {
        internal readonly Version Version;
        internal readonly string Tag, Name, Digest;
        internal readonly long Size;
        internal readonly Uri Download;
        internal Release(string tag, Version version, string name, string digest, long size, Uri download)
        {
            Tag=tag; Version=version; Name=name; Digest=digest; Size=size; Download=download;
        }
    }

    internal sealed class Releases : IDisposable
    {
        internal const string Repo="Sumo4767/Aeloria";
        internal const string ReleasePage="https://github.com/"+Repo+"/releases";
        internal static readonly Uri Index=new Uri("https://api.github.com/repos/"+Repo+"/releases?per_page=30");
        internal const long MaxZip=1024L*1024*1024;
        const int MaxJson=2*1024*1024;
        static readonly Regex TagPattern=new Regex(@"\Av(0|[1-9][0-9]{0,3})\.(0|[1-9][0-9]{0,3})\.(0|[1-9][0-9]{0,3})\z",RegexOptions.CultureInvariant);
        static readonly Regex DigestPattern=new Regex(@"\Asha256:[0-9a-fA-F]{64}\z",RegexOptions.CultureInvariant);
        readonly HttpClient http;
        internal Releases() : this(new HttpClientHandler { AllowAutoRedirect=false, UseCookies=false,
            UseDefaultCredentials=false, AutomaticDecompression=DecompressionMethods.None }) { }
        internal Releases(HttpMessageHandler handler)
        {
            http=new HttpClient(handler){Timeout=Timeout.InfiniteTimeSpan};
            http.DefaultRequestHeaders.UserAgent.ParseAdd("Aeloria-Windows-Launcher/1.0");
        }
        internal static bool TryTag(string tag,out Version version)
        {
            version=null;
            return tag!=null&&TagPattern.IsMatch(tag)&&Version.TryParse(tag.Substring(1),out version);
        }
        static object Value(IDictionary<string,object> obj,string key)
        {
            object found;
            return obj!=null&&obj.TryGetValue(key,out found)?found:null;
        }
        internal static bool Trusted(Uri url,params string[] hosts)
        {
            return url!=null&&url.IsAbsoluteUri&&url.Scheme==Uri.UriSchemeHttps&&url.IsDefaultPort&&
                url.UserInfo==""&&url.Fragment==""&&hosts.Any(host=>url.IdnHost.Equals(host,StringComparison.OrdinalIgnoreCase));
        }
        internal static Release Select(string json)
        {
            var items=new JavaScriptSerializer { MaxJsonLength=MaxJson,RecursionLimit=24 }.DeserializeObject(json) as object[];
            if(items==null)throw new InvalidDataException("GitHub did not return a release list.");
            Release best=null;
            foreach(var item in items)
            {
                var row=item as IDictionary<string,object>;
                var tag=Value(row,"tag_name") as string;
                Version version;
                if(!Equals(Value(row,"draft"),false)||String.IsNullOrEmpty(Value(row,"published_at") as string)||
                    !TryTag(tag,out version))continue;
                var assets=Value(row,"assets") as object[];
                if(assets==null)continue;
                string name="Aeloria-"+tag+"-windows-x64.zip";
                var matches=assets.OfType<IDictionary<string,object>>().Where(a=>Equals(Value(a,"name"),name)).ToArray();
                if(matches.Length!=1)continue;
                var asset=matches[0];
                var digest=Value(asset,"digest") as string;
                var sizeValue=Value(asset,"size");
                long size=sizeValue is int?(int)sizeValue:sizeValue is long?(long)sizeValue:0L;
                var download=Value(asset,"browser_download_url") as string;
                string canonical=ReleasePage+"/download/"+tag+"/"+name;
                if(!Equals(Value(asset,"state"),"uploaded")||size<=0||size>MaxZip||
                    digest==null||!DigestPattern.IsMatch(digest)||!String.Equals(download,canonical,StringComparison.Ordinal))continue;
                if(best==null||version.CompareTo(best.Version)>0)
                    best=new Release(tag,version,name,digest.Substring(7).ToLowerInvariant(),size,new Uri(canonical));
            }
            return best;
        }
        internal async Task<Release> CheckAsync(CancellationToken cancellation)
        {
            using(var timed=CancellationTokenSource.CreateLinkedTokenSource(cancellation))
            {
                timed.CancelAfter(TimeSpan.FromSeconds(12));
                using(var response=await Request(Index,true,timed.Token).ConfigureAwait(false))
                using(timed.Token.Register(()=>response.Dispose()))
                using(var stream=await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                using(var data=new MemoryStream())
                {
                    await CopyBounded(stream,data,MaxJson,null,timed.Token).ConfigureAwait(false);
                    return Select(Encoding.UTF8.GetString(data.ToArray()));
                }
            }
        }

        internal static Uri DownloadRedirect(Uri current,Uri relative)
        {
            Uri next;
            if(relative==null||!Uri.TryCreate(current,relative,out next)||
                !Trusted(next,"release-assets.githubusercontent.com","objects.githubusercontent.com"))
                throw new InvalidDataException("GitHub sent an untrusted download redirect.");
            return next;
        }
        async Task<HttpResponseMessage> Request(Uri start,bool api,CancellationToken token)
        {
            if(!(api?start.Equals(Index):Trusted(start,"github.com")))
                throw new InvalidDataException("Invalid Github request.");
            Uri uri=start;
            for(int redirects=0;redirects<=3;redirects++)
            {
                using(var request=new HttpRequestMessage(HttpMethod.Get,uri))
                {
                    if(api)
                    {
                        request.Headers.Accept.ParseAdd("application/vnd.github+json");
                        request.Headers.Add("X-GitHub-Api-Version","2022-11-28");
                    }
                    else request.Headers.Accept.ParseAdd("application/octet-stream");
                    var response=await http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,token).ConfigureAwait(false);
                    if(response.StatusCode==HttpStatusCode.OK)return response;
                    using(response)
                    {
                        int status=(int)response.StatusCode;
                        if(!api&&status>=300&&status<400&&redirects<3)
                        { uri=DownloadRedirect(uri,response.Headers.Location); continue; }
                        if(status==403||status==429)throw new IOException("GitHub is limiting requests. Try again later.");
                        throw new IOException("GitHub returned HTTP "+status.ToString(CultureInfo.InvariantCulture)+".");
                    }
                }
            }
            throw new IOException("Too many release redirects.");
        }

        internal async Task DownloadAsync(Release release,string file,IProgress<int> progress,CancellationToken cancellation)
        {
            using(var total=CancellationTokenSource.CreateLinkedTokenSource(cancellation))
            {
                total.CancelAfter(TimeSpan.FromMinutes(20));
                using(var response=await Request(release.Download,false,total.Token).ConfigureAwait(false))
                {
                    if(response.Content.Headers.ContentLength.HasValue&&response.Content.Headers.ContentLength.Value!=release.Size)
                        throw new InvalidDataException("GitHub's download size did not match the release.");
                    if(response.Content.Headers.ContentEncoding.Count!=0)
                        throw new InvalidDataException("Unexpected download encoding.");
                    using(total.Token.Register(()=>response.Dispose()))
                    using(var output=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,true))
                    using(var input=await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                    {
                        long actual=await CopyBounded(input,output,release.Size,progress,total.Token).ConfigureAwait(false);
                        if(actual!=release.Size)throw new InvalidDataException("GitHub's download ended early.");
                        output.Flush(true);
                    }
                }
            }
        }

        static async Task<long> CopyBounded(Stream input,Stream output,long cap,IProgress<int> progress,CancellationToken token)
        {
            var buffer=new byte[81920];
            long bytes=0;
            int last=-1;
            while(true)
            {
                using(var read=CancellationTokenSource.CreateLinkedTokenSource(token))
                {
                    read.CancelAfter(TimeSpan.FromSeconds(35));
                    int count;
                    using(read.Token.Register(()=>input.Dispose()))
                    {
                        try{count=await input.ReadAsync(buffer,0,buffer.Length,read.Token).ConfigureAwait(false);}
                        catch(Exception){read.Token.ThrowIfCancellationRequested();throw;}
                    }
                    if(count==0)return bytes;
                    bytes+=count;
                    if(bytes>cap)throw new InvalidDataException("Download exceeded its allowed size.");
                    await output.WriteAsync(buffer,0,count,token).ConfigureAwait(false);
                    int percent=(int)(100*bytes/cap);
                    if(progress!=null&&percent!=last){ last=percent;progress.Report(last); }
                }
            }
        }
        public void Dispose(){http.Dispose();}
    }

    internal sealed class Installed
    {
        internal readonly string Tag,Directory,Exe,Digest;
        internal readonly Version Version;
        internal readonly long Size;
        internal Installed(string tag,Version version,string dir,string exe,string digest,long size)
        { Tag=tag;Version=version;Directory=dir;Exe=exe;Digest=digest;Size=size; }
    }

    internal sealed class InstallStore
    {
        internal const long MaxUnzip=3L*1024*1024*1024;
        const int MaxEntries=24000;
        const string Receipt="verified.txt";
        readonly string root,versions,state;
        internal InstallStore(string directory)
        {
            root=Path.GetFullPath(directory); versions=Path.Combine(root,"versions");state=Path.Combine(root,"active.txt");
            SafeDirectory(root);
            SafeDirectory(versions);
        }
        internal static InstallStore UserStore()
        {
            var directory=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if(String.IsNullOrWhiteSpace(directory))throw new IOException("Windows did not provide an application data folder.");
            return new InstallStore(Path.Combine(directory,"AeloriaLauncher"));
        }
        internal FileStream Lock()
        {
            string path=Path.Combine(root,"launcher.lock");
            RefuseLink(path);
            return new FileStream(path,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        }

        static bool RefuseLink(string path)
        {
            FileAttributes flags;
            try{flags=File.GetAttributes(path);}
            catch(FileNotFoundException){return false;}
            catch(DirectoryNotFoundException){return false;}
            if((flags&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException("A launcher path is a linked Windows location.");
            return true;
        }
        static void SafeDirectory(string path)
        {
            if(!RefuseLink(path))Directory.CreateDirectory(path);
            if((File.GetAttributes(path)&(FileAttributes.Directory|FileAttributes.ReparsePoint))!=FileAttributes.Directory)
                throw new IOException("A launcher folder was not a regular directory.");
        }
        static bool Regular(string path)
        {
            return RefuseLink(path)&&File.Exists(path)&&(File.GetAttributes(path)&FileAttributes.Directory)==0;
        }

        static string ReadSmall(string path,int limit)
        {
            if(!Regular(path))return "";
            using(var source=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                if(source.Length>limit)throw new InvalidDataException("An install record is invalid.");
                using(var reader=new StreamReader(source,Encoding.UTF8))return reader.ReadToEnd();
            }
        }
        static string[] Lines(string value) { return value.Replace("\r","").Split(new[]{'\n'}); }
        static string GameExe(string baseDir)
        {
            if(!RefuseLink(baseDir)||!Directory.Exists(baseDir))return null;
            // Accept the shipping single "Aeloria" container or a flat Unity archive, not another program.
            return ValidGame(baseDir)??ValidGame(Path.Combine(baseDir,"Aeloria"));
        }
        static string ValidGame(string dir)
        {
            if(!RefuseLink(dir)||!Directory.Exists(dir))return null;
            string data=Path.Combine(dir,"Aeloria_Data");
            if(!RefuseLink(data)||!Directory.Exists(data)||!Regular(Path.Combine(data,"globalgamemanagers"))||
                !Regular(Path.Combine(dir,"UnityPlayer.dll")))return null;
            string exe=Path.Combine(dir,"Aeloria.exe");
            return Regular(exe)?exe:null;
        }

        Installed Existing(string tag)
        {
            Version version;
            if(!Releases.TryTag(tag,out version))return null;
            string dir=Path.Combine(versions,tag);
            if(!RefuseLink(dir)||!Directory.Exists(dir))return null;
            var receipt=Lines(ReadSmall(Path.Combine(dir,Receipt),256));
            long size;
            if(receipt.Length!=3||receipt[0]!=tag||
                !Regex.IsMatch(receipt[1],@"\A[0-9a-f]{64}\z")||
                !Int64.TryParse(receipt[2],NumberStyles.None,CultureInfo.InvariantCulture,out size)||size<=0||size>Releases.MaxZip)return null;
            string exe=GameExe(Path.Combine(dir,"game"));
            return exe==null?null:new Installed(tag,version,dir,exe,receipt[1],size);
        }
        Installed TryExisting(string tag)
        {
            try{return Existing(tag);}
            catch(IOException){return null;} catch(InvalidDataException){return null;}
            catch(UnauthorizedAccessException){return null;}
        }

        internal Installed[] InstalledVersions()
        {
            string[] active;
            try{active=Lines(ReadSmall(state,192));}
            catch(IOException){active=new string[0];} catch(InvalidDataException){active=new string[0];}
            catch(UnauthorizedAccessException){active=new string[0];}
            var found=new List<Installed>();
            var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Action<string> add=tag=>{
                if(!seen.Add(tag))return;
                var entry=TryExisting(tag);
                if(entry!=null)found.Add(entry);
            };
            foreach(string tag in active.Take(2))add(tag);
            var activeVersion=found.Count==0?null:found[0].Version;
            foreach(string title in Directory.GetDirectories(versions).Select(Path.GetFileName).Where(tag=>{Version parsed;return Releases.TryTag(tag,out parsed);})
                .OrderByDescending(t=>new Version(t.Substring(1))))
                if(activeVersion==null||new Version(title.Substring(1)).CompareTo(activeVersion)<0)add(title);
            return found.ToArray();
        }

        string NewStage()
        {
            var stage=Path.Combine(root,"stage-"+Guid.NewGuid().ToString("N"));
            SafeDirectory(stage);
            return stage;
        }

        internal async Task<Installed> InstallAsync(Release release,Releases service,Func<bool> isRunning,
            IProgress<int> download,IProgress<string> status,CancellationToken token)
        {
            Version valid;
            if(!Releases.TryTag(release.Tag,out valid))throw new InvalidDataException("Invalid release version.");
            if(isRunning())throw new InvalidOperationException("Close Aeloria before updating.");
            string stage=NewStage();
            try
            {
                var present=Existing(release.Tag);
                if(present!=null)
                {
                    if(present.Digest!=release.Digest||present.Size!=release.Size)
                        throw new InvalidDataException("That version is already installed with a different digest. Use a new release tag.");
                    return Activate(present, isRunning, token);
                }
                string downloadPath=Path.Combine(stage,"download.zip");
                await service.DownloadAsync(release,downloadPath,download,token).ConfigureAwait(false);
                if(status!=null)status.Report("Verifying and unpacking…");
                return await Task.Run(()=>FinishInstall(release,downloadPath,stage,isRunning,token),token).ConfigureAwait(false);
            }
            finally{CleanStage(stage);}
        }

#if LAUNCHER_TEST
        internal Installed InstallFixtureArchive(Release release,string verifiedPath,Func<bool> isRunning,CancellationToken token)
        {
            string stage=NewStage();
            try{return FinishInstall(release,verifiedPath,stage,isRunning,token);}
            finally{CleanStage(stage);}
        }

#endif

        // Bound the central-directory allocation before ZipArchive materializes its entry list.
        // An x64 preview stays below the caps and needs no ZIP64 or split-volume format.
        static void VerifyZipEnvelope(Stream file)
        {
            const uint marker=0x06054b50;
            int tail=(int)Math.Min(file.Length,65557L);
            var end=new byte[tail];
            file.Position=file.Length-tail;
            int have=0;
            while(have<tail)
            {
                int n=file.Read(end,have,tail-have);
                if(n==0)throw new InvalidDataException("ZIP directory is incomplete.");
                have+=n;
            }
            for(int i=tail-22;i>=0;i--)
            {
                if(BitConverter.ToUInt32(end,i)!=marker||i+22+BitConverter.ToUInt16(end,i+20)!=tail)continue;
                int count=BitConverter.ToUInt16(end,i+10);
                long bytes=BitConverter.ToUInt32(end,i+12),offset=BitConverter.ToUInt32(end,i+16);
                if(BitConverter.ToUInt16(end,i+4)!=0||BitConverter.ToUInt16(end,i+6)!=0||
                    BitConverter.ToUInt16(end,i+8)!=count||count<=0||count>MaxEntries||
                    bytes<count*46L||bytes>32L*1024*1024||offset+bytes!=file.Length-tail+i)
                    throw new InvalidDataException("Unsupported or overly large ZIP directory.");
                file.Position=offset;
                var header=new byte[46];
                long limit=offset+bytes;
                for(int entry=0;entry<count;entry++)
                {
                    if(file.Position+46>limit)throw new InvalidDataException("ZIP directory entry count disagrees.");
                    int size=0;
                    while(size<header.Length)
                    {
                        int read=file.Read(header,size,header.Length-size);
                        if(read==0)throw new InvalidDataException("ZIP directory entry ended early.");
                        size+=read;
                    }
                    if(BitConverter.ToUInt32(header,0)!=0x02014b50||BitConverter.ToUInt16(header,34)!=0)
                        throw new InvalidDataException("Unsupported ZIP directory entry.");
                    int remainder=BitConverter.ToUInt16(header,28)+BitConverter.ToUInt16(header,30)+BitConverter.ToUInt16(header,32);
                    if(remainder<1||file.Position+remainder>limit)
                        throw new InvalidDataException("ZIP directory entry exceeds its limit.");
                    file.Position+=remainder;
                }
                if(file.Position!=limit)throw new InvalidDataException("ZIP directory entry count disagrees.");

                file.Position=0;
                return;
            }
            throw new InvalidDataException("No ZIP directory was found.");
        }

        static void CheckArchive(Stream source,Release release,CancellationToken token)
        {
            if(source.Length!=release.Size)throw new InvalidDataException("Archive size did not match GitHub.");
            using(var sha=SHA256.Create())
            {
                var bytes=new byte[81920];
                int n;
                while((n=source.Read(bytes,0,bytes.Length))>0)
                {
                    token.ThrowIfCancellationRequested();
                    sha.TransformBlock(bytes,0,n,bytes,0);
                }
                sha.TransformFinalBlock(new byte[0],0,0);
                if(!String.Equals(BitConverter.ToString(sha.Hash).Replace("-",""),release.Digest,StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Archive checksum did not match GitHub. Nothing was installed.");
            }
            source.Position=0;
        }
        Installed FinishInstall(Release release,string zip,string stage,Func<bool> running,CancellationToken token)
        {
            if(running())throw new InvalidOperationException("Close Aeloria before updating.");
            string layout=Path.Combine(stage,"verified"),game=Path.Combine(layout,"game");
            SafeDirectory(layout);SafeDirectory(game);
            using(var source=new FileStream(zip,FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                CheckArchive(source,release,token);
                VerifyZipEnvelope(source);
                using(var bundle=new ZipArchive(source,ZipArchiveMode.Read,true))Unpack(bundle,game,token);
            }
            if(GameExe(game)==null)throw new InvalidDataException("Archive was not a complete Aeloria Windows build.");
            WriteNew(Path.Combine(layout,Receipt),release.Tag+"\n"+release.Digest+"\n"+release.Size.ToString(CultureInfo.InvariantCulture));
            string versionPath=Path.Combine(versions,release.Tag);
            if(running())throw new InvalidOperationException("Close Aeloria before updating.");
            token.ThrowIfCancellationRequested();
            if(RefuseLink(versionPath))throw new IOException("An install with this tag already exists. No files were overwritten.");
            Directory.Move(layout,versionPath);
            var saved=Existing(release.Tag);
            if(saved==null)throw new IOException("Could not read the new install.");
            return Activate(saved,running,token);
        }

        Installed Activate(Installed saved,Func<bool> running,CancellationToken token)
        {
            if(running())throw new InvalidOperationException("Close Aeloria before updating.");
            token.ThrowIfCancellationRequested();
            var other=InstalledVersions().FirstOrDefault(i=>i.Tag!=saved.Tag);
            var temp=Path.Combine(root,"active-"+Guid.NewGuid().ToString("N")+".tmp");
            try
            {
                WriteNew(temp,saved.Tag+"\n"+(other==null?"":other.Tag));
                if(Regular(state))File.Replace(temp,state,null);
                else File.Move(temp,state);
            }
            finally{if(File.Exists(temp))File.Delete(temp);}
            return saved;
        }
        static void WriteNew(string path,string value)
        {
            using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                var data=Encoding.UTF8.GetBytes(value);
                output.Write(data,0,data.Length);output.Flush(true);
            }
        }

        static readonly Regex Device=new Regex(@"\A(?:CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³]|CONIN\$|CONOUT\$)\z",
            RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        static string EntryPath(string path,out bool directory)
        {
            string value=path.Replace('\\','/');
            directory=value.EndsWith("/",StringComparison.Ordinal);
            var parts=(directory?value.Substring(0,value.Length-1):value).Split('/');
            if(parts.Length>24)throw new InvalidDataException("Archive path is too deep.");
            foreach(string part in parts)
            {
                if(part.Length==0||part.Length>120||part=="."||part==".."||part.EndsWith(".",StringComparison.Ordinal)||
                    part.EndsWith(" ",StringComparison.Ordinal)||part.Any(c=>Char.IsControl(c)||"<>:\"|?*".Contains(c))||
                    Device.IsMatch(part.Split('.')[0].TrimEnd(' ')))
                    throw new InvalidDataException("Archive contained an unsafe Windows path.");
            }
            return String.Join(Path.DirectorySeparatorChar.ToString(),parts);
        }
        internal static void Unpack(ZipArchive archive,string dest,CancellationToken token)
        {
            string prefix=Path.GetFullPath(dest).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
            var paths=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var buffer=new byte[81920];
            long combined=0;
            if(archive.Entries.Count==0||archive.Entries.Count>MaxEntries)throw new InvalidDataException("The archive had too many files.");
            foreach(var entry in archive.Entries)
            {
                token.ThrowIfCancellationRequested();
                bool isDirectory;
                string name=EntryPath(entry.FullName,out isDirectory);
                string path=Path.GetFullPath(Path.Combine(prefix,name));
                int kind=(int)((uint)entry.ExternalAttributes>>28);
                if(path.Length>=259||!path.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)||!paths.Add(path)||
                    (entry.ExternalAttributes&0x400)!=0||(kind!=0&&kind!=(isDirectory?4:8)))
                    throw new InvalidDataException("Archive contained a duplicate, linked, or unsupported file.");
                if(isDirectory){if(entry.Length!=0)throw new InvalidDataException("Archive directory contains data."); SafeDirectory(path);continue;}
                if(entry.Length<0||entry.Length>MaxUnzip-combined)
                    throw new InvalidDataException("Archive exceeds the install size limit.");
                combined+=entry.Length;
                SafeDirectory(Path.GetDirectoryName(path));
                using(var input=entry.Open())
                using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {
                    long copied=0;
                    int n;
                    while((n=input.Read(buffer,0,buffer.Length))!=0)
                    {
                        token.ThrowIfCancellationRequested();
                        copied+=n;
                        if(copied>entry.Length)throw new InvalidDataException("An archive file exceeded its declared size.");
                        output.Write(buffer,0,n);
                    }
                    if(copied!=entry.Length)throw new InvalidDataException("An archive file ended early.");
                }
            }
        }
        void CleanStage(string path)
        {
            // Only clean a direct, GUID-named staging directory created on this call. Never remove versions.
            if(!String.Equals(Path.GetDirectoryName(path),root,StringComparison.OrdinalIgnoreCase)||
                !Regex.IsMatch(Path.GetFileName(path),@"\Astage-[0-9a-f]{32}\z"))return;
            try{if(RefuseLink(path)&&Directory.Exists(path))Directory.Delete(path,true);}
            catch(IOException){} catch(InvalidDataException){}
            catch(UnauthorizedAccessException){}
        }
    }
}
