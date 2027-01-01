using System;
using System.Drawing;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace ShinkuPet
{
    // Only reachable from the explicit menu command. A download is always a
    // separate ZIP. The running installation is neither replaced nor launched.
    internal sealed class UpdateCheck : Form
    {
        private const string Project="Poacr/shinku-pet";
        private const string Package="ShinkuPet-Windows.zip";
        private const long Limit=128L*1024*1024;
        private readonly Label status=new Label();
        private readonly Button save=new Button();
        private readonly CancellationTokenSource stop=new CancellationTokenSource();
        private Release latest;
        internal sealed class Release
        {
            public string tag_name { get; set; }
            public bool prerelease { get; set; }
            public bool draft { get; set; }
            public Asset[] assets { get; set; }
            internal Version Number;
            internal Asset Zip;
        }
        internal sealed class Asset
        {
            public string name { get; set; }
            public string digest { get; set; }
            public long size { get; set; }
        }

        internal static Release Parse(string json)
        {
            var release=new JavaScriptSerializer().Deserialize<Release>(json);
            if(release==null || release.draft || release.prerelease || release.tag_name==null ||
                !release.tag_name.StartsWith("v",StringComparison.Ordinal) ||
                !Version.TryParse(release.tag_name.Substring(1),out release.Number) ||
                release.Number.Build<0 || "v"+release.Number!=release.tag_name || release.assets==null)
                throw new InvalidDataException("无法识别 GitHub 版本。");
            foreach(var a in release.assets)
            {
                if(a==null || a.name!=Package || a.size<1 || a.size>Limit || a.digest==null ||
                    !a.digest.StartsWith("sha256:",StringComparison.Ordinal) || a.digest.Length!=71) continue;
                foreach(char c in a.digest.Substring(7)) if(!Uri.IsHexDigit(c)) return release;
                release.Zip=a;
                break;
            }
            return release;
        }

        private static void Get(string address,Stream target,long limit,CancellationToken token)
        {
            // The legacy csc.exe target can disable system TLS defaults even on .NET 4.8.
            ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
            var req=(HttpWebRequest)WebRequest.Create(address);
            req.UserAgent="ShinkuPet-UpdateCheck";
            req.Timeout=req.ReadWriteTimeout=15000;
            req.MaximumAutomaticRedirections=4;
            using(token.Register(req.Abort))
            using(var response=(HttpWebResponse)req.GetResponse())
            using(var stream=response.GetResponseStream())
            {
                if(response.ResponseUri.Scheme!=Uri.UriSchemeHttps || response.ContentLength>limit)
                    throw new InvalidDataException();
                byte[] buffer=new byte[65536];
                int count;
                while((count=stream.Read(buffer,0,buffer.Length))>0)
                {
                    token.ThrowIfCancellationRequested();
                    if((limit-=count)<0) throw new InvalidDataException();
                    target.Write(buffer,0,count);
                }
            }
        }

        internal static void Verify(Stream file,Asset item)
        {
            file.Position=0;
            using(var sha=SHA256.Create())
            {
                string digest=BitConverter.ToString(sha.ComputeHash(file)).Replace("-","");
                if(file.Length!=item.size || !String.Equals("sha256:"+digest,item.digest,StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("安装包校验失败。");
            }
        }

        private void Download(string path,CancellationToken token)
        {
            string temp=Path.Combine(Path.GetDirectoryName(path),Path.GetRandomFileName());
            try
            {
                using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.ReadWrite))
                {
                    Get("https://github.com/"+Project+"/releases/download/"+latest.tag_name+"/"+Package,output,latest.Zip.size,token);
                    Verify(output,latest.Zip);
                }
                token.ThrowIfCancellationRequested();
                if(File.Exists(path)) File.Replace(temp,path,null);
                else File.Move(temp,path);
            }
            finally { if(File.Exists(temp)) File.Delete(temp); }
        }

        internal UpdateCheck(Icon badge)
        {
            Icon=badge;
            Text="真红桌宠  ·  检查更新";
            Font=new Font("Microsoft YaHei UI",10);
            AutoScaleMode=AutoScaleMode.Font;
            FormBorderStyle=FormBorderStyle.FixedDialog;
            StartPosition=FormStartPosition.CenterScreen;
            MaximizeBox=MinimizeBox=false;
            ClientSize=new Size(400,172);
            BackColor=Color.FromArgb(48,40,58);
            ForeColor=Color.FromArgb(255,237,229);
            status.SetBounds(22,19,362,91);
            status.Text="正在查询 GitHub 上的正式版…";
            save.SetBounds(22,117,156,35);
            save.Text="下载并校验 ZIP…";
            save.BackColor=Color.FromArgb(255,197,153);
            save.ForeColor=BackColor;
            save.FlatStyle=FlatStyle.Flat;
            save.Visible=false;
            save.Click+=SavePackage;
            var close=new Button { Text="关闭",DialogResult=DialogResult.Cancel,FlatStyle=FlatStyle.Flat };
            close.SetBounds(283,117,94,35);
            Controls.AddRange(new Control[]{status,save,close});
            CancelButton=close;
            Shown+=Check;
            FormClosing+=delegate { stop.Cancel(); };
            Disposed+=delegate { stop.Dispose(); };
        }

        private async void Check(object sender,EventArgs args)
        {
            var token=stop.Token;
            try
            {
                latest=await Task.Run(delegate
                {
                    using(var data=new MemoryStream())
                    {
                        Get("https://api.github.com/repos/"+Project+"/releases/latest",data,1024*1024,token);
                        return Parse(Encoding.UTF8.GetString(data.ToArray()));
                    }
                },token);
                if(token.IsCancellationRequested) return;
                var current=Assembly.GetExecutingAssembly().GetName().Version;
                status.Text="当前版本　v"+current.ToString(3)+"\n";
                if(current>=latest.Number) status.Text+="已是最新正式版。";
                else
                {
                    status.Text+="可用版本　"+latest.tag_name+"\n";
                    save.Visible=latest.Zip!=null;
                    status.Text+=save.Visible ? "下载后需自行解压，原程序和设置保持不变。" : "此版本暂无可校验的安装包，请稍后重试。";
                }
            }
            catch(Exception) { if(!token.IsCancellationRequested) status.Text="无法获取 GitHub 版本，请检查网络后再试。"; }
        }

        private async void SavePackage(object sender,EventArgs args)
        {
            string path;
            using(var chooser=new SaveFileDialog { Title="保存完整安装包",Filter="ZIP (*.zip)|*.zip",FileName=Package })
            {
                if(chooser.ShowDialog(this)!=DialogResult.OK) return;
                path=chooser.FileName;
            }
            var token=stop.Token;
            save.Visible=false;
            status.Text="正在下载并核对 SHA-256，关闭窗口可取消。";
            try
            {
                await Task.Run(()=>Download(path,token),token);
                if(!token.IsCancellationRequested) status.Text="安装包已校验并保存。\n请解压后使用。";
            }
            catch(Exception)
            {
                if(token.IsCancellationRequested) return;
                status.Text="下载或校验失败，原文件保持不变。";
                save.Visible=true;
            }
        }
    }
}
