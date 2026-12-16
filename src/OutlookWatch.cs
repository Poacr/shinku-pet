using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace ShinkuPet
{
    internal sealed class OutlookAccount
    {
        internal readonly string Label;
        internal string Status="正在同步…";
        internal readonly OutlookClient Client;
        internal string Path, SavedRefresh;
        internal long Next;
        internal int Failures;
        private CancellationTokenSource cancel;
        private Task<bool> work;

        internal OutlookAccount(string label,OutlookClient client)
        {
            Label=label;
            Client=client;
        }

        internal bool Busy { get { return work!=null; } }
        internal void Start(bool login)
        {
            cancel=new CancellationTokenSource();
            if(login) cancel.CancelAfter(TimeSpan.FromMinutes(5));
            var token=cancel.Token;
            work=Task.Run(delegate {
                if(login) Client.SignIn(token);
                return Client.Poll(token);
            },token);
        }

        internal void Stop()
        {
            if(work==null) return;
            cancel.Cancel();
            var source=cancel;
            work.ContinueWith(t=>{
                if(t.IsFaulted) t.Exception.Handle(e=>true);
                source.Dispose();
            },TaskScheduler.Default);
            work=null;
        }

        internal bool Finish(long time,out bool arrived)
        {
            arrived=false;
            if(work==null || !work.IsCompleted) return false;
            try
            {
                arrived=work.GetAwaiter().GetResult();
                Failures=0;
                Status="已连接 · "+DateTime.Now.ToString("HH:mm:ss")+" 已检查";
                Next=time+30000;
            }
            catch(Exception e)
            {
                var error=e as MailFailure;
                Status=cancel.IsCancellationRequested ? "登录超时，请重试。" :
                    error!=null ? error.Message : "连接失败，请检查网络和应用设置。";
                Failures++;
                bool blocked=error!=null && (error.Code==401 || error.Code==403 || error.Code==404);
                int backoff=Math.Max(30<<Math.Min(4,Failures),error==null?0:error.RetrySeconds);
                Next=blocked ? long.MaxValue : time+1000L*backoff;
            }
            finally { work=null; cancel.Dispose(); }
            return true;
        }
    }

    // Each account has an independent refresh token, delta cursor and retry timer.
    // Only the UI thread commits credentials or adds/removes accounts. A cancelled
    // login or a late request can never recreate a disconnected account.
    internal sealed class OutlookWatch : IDisposable
    {
        private readonly string folder;
        private readonly List<OutlookAccount> accounts=new List<OutlookAccount>();
        private OutlookAccount login;
        internal IReadOnlyList<OutlookAccount> Accounts { get {return accounts;} }
        internal string Status { get; private set; }
        internal string ClientId {get {return accounts.Count==0?"":accounts[accounts.Count-1].Client.ClientId;} }
        internal string Tenant {get {return accounts.Count==0?"":accounts[accounts.Count-1].Client.Tenant;} }
        internal bool SigningIn {get {return login!=null;} }

        internal OutlookWatch(string folder)
        {
            this.folder=folder;
            if(!Directory.Exists(folder)) return;
            string[] files;
            try { files=Directory.GetFiles(folder,"*.mail"); }
            catch(IOException) { Status="无法读取本机授权目录。";return; }
            catch(UnauthorizedAccessException) { Status="没有权限读取本机授权目录。";return; }
            foreach(string path in files)
            {
                try
                {
                    var bytes=ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser);
                    var data=new JavaScriptSerializer().Deserialize<string[]>(Encoding.UTF8.GetString(bytes));
                    if(data.Length!=5 || String.IsNullOrWhiteSpace(data[3]) || String.IsNullOrWhiteSpace(data[4]))
                        throw new InvalidDataException();
                    var client=new OutlookClient(data[1],data[2],data[3],data[4]);
                    accounts.Add(new OutlookAccount(data[0],client){Path=path,SavedRefresh=client.Refresh});
                }
                catch(Exception) { Status="有本机授权无法解密，请重新添加对应邮箱。"; }
            }
        }

        internal void Save(OutlookAccount account)
        {
            var client=account.Client;
            string json=new JavaScriptSerializer().Serialize(new[]{account.Label,client.ClientId,client.Tenant,client.Refresh,client.InboxId});
            byte[] bytes=ProtectedData.Protect(Encoding.UTF8.GetBytes(json),null,DataProtectionScope.CurrentUser);
            Directory.CreateDirectory(folder);
            string path=account.Path ?? Path.Combine(folder,Guid.NewGuid().ToString("N")+".mail");
            string temp=path+".new";
            File.WriteAllBytes(temp,bytes);
            if(File.Exists(path)) File.Replace(temp,path,null);
            else File.Move(temp,path);
            account.Path=path;
            account.SavedRefresh=client.Refresh;
        }

        internal void Connect(string label,string id,string tenant)
        {
            if(SigningIn) return;
            try
            {
                if(String.IsNullOrWhiteSpace(label)) throw new MailFailure("请填写邮箱昵称。");
                login=new OutlookAccount(label,new OutlookClient(id,tenant));
                login.Start(true);
                Status="请在浏览器中选择对应的微软账号并授权，5 分钟内有效。";
            }
            catch(MailFailure e) { Status=e.Message; }
        }

        internal void CancelLogin()
        {
            if(login==null) return;
            login.Stop(); login=null;
            Status="已取消本次登录。";
        }

        internal void Disconnect(OutlookAccount account)
        {
            if(account==null || !accounts.Contains(account)) return;
            try
            {
                File.Delete(account.Path);
                if(File.Exists(account.Path+".new")) File.Delete(account.Path+".new");
                account.Stop();
                accounts.Remove(account);
                Status="已断开并清除这个邮箱的本机授权。";
            }
            catch(IOException) { Status="未能清除本机授权，请重试。"; }
            catch(UnauthorizedAccessException) { Status="没有权限清除本机授权。"; }
        }

        private void AddLogin()
        {
            if(login.Failures!=0) { Status=login.Status; return; }
            var previous=accounts.Find(a=>a.Client.InboxId==login.Client.InboxId);
            if(previous!=null) login.Path=previous.Path;
            try { Save(login); }
            catch(Exception) { Status="无法加密保存授权，未连接新邮箱。";return; }
            if(previous!=null) { previous.Stop(); accounts.Remove(previous); }
            accounts.Add(login);
            Status=login.Label+(previous==null?" 已连接，将从现在开始提醒。":" 的授权已更新。");
        }

        internal bool Tick(long time,bool poll)
        {
            bool changed,any=false;
            if(login!=null && login.Finish(time,out changed)) { AddLogin(); login=null; }
            foreach(var account in accounts)
            {
                if(account.Finish(time,out changed))
                {
                    any|=changed;
                    if(account.Client.Refresh!=account.SavedRefresh)
                    {
                        try { Save(account); }
                        catch(Exception) { account.Status="未保存新授权，下次可能需要重新登录。"; }
                    }
                }
                if(poll && !account.Busy && time>=account.Next) account.Start(false);
            }
            return any;
        }

        public void Dispose()
        {
            CancelLogin();
            foreach(var account in accounts) account.Stop();
        }
    }
}
