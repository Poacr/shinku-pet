using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Cache;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace ShinkuPet
{
    // Only fixed, non-sensitive diagnostics are passed to the UI.
    internal sealed class MailFailure : Exception
    {
        internal readonly int Code, RetrySeconds;
        internal MailFailure(string message,int code=0,int retry=0) : base(message)
        { Code=code; RetrySeconds=retry; }
    }

    // Desktop public client. No client secret, embedded webview or mailbox password.
    internal sealed class OutlookClient
    {
        internal const string Scope="offline_access https://graph.microsoft.com/Mail.ReadBasic";
        internal readonly string ClientId,Tenant;
        internal string Refresh { get; private set; }
        internal string InboxId { get; private set; }
        private string access;
        private DateTime expires;
        private InboxDelta inbox;
        private string Authority { get {return "https://login.microsoftonline.com/"+Tenant+"/oauth2/v2.0/";} }
        internal delegate string Send(string url,string bearer,string form,CancellationToken cancel);
        private readonly Send send;

        internal OutlookClient(string id,string tenant,string refresh=null,string inboxId=null,Send transport=null)
        {
            Guid value;
            if(!Guid.TryParseExact(id,"D",out value) || value==Guid.Empty)
                throw new MailFailure("请填写应用程序（客户端）ID。");
            ClientId=value.ToString("D");
            Tenant=String.IsNullOrWhiteSpace(tenant)?"common":tenant.Trim().ToLowerInvariant();
            if(Tenant!="common" && Tenant!="consumers" && Tenant!="organizations" &&
               (!Guid.TryParseExact(Tenant,"D",out value) || value==Guid.Empty))
                throw new MailFailure("请检查目录（租户）ID，使用多租户应用时可留空。");
            Refresh=refresh; InboxId=inboxId;
            send=transport ?? Request;
        }

        private static string Encode(byte[] value)
        {
            return Convert.ToBase64String(value).TrimEnd('=').Replace('+','-').Replace('/','_');
        }

        private static string RandomValue()
        {
            byte[] bytes=new byte[32];
            using(var rng=RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            return Encode(bytes);
        }

        internal static string Challenge(string verifier)
        {
            using(var sha=SHA256.Create()) return Encode(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier)));
        }

        private static string Form(params string[] values)
        {
            var parts=new List<string>();
            for(int i=0;i<values.Length;i+=2) parts.Add(values[i]+"="+Uri.EscapeDataString(values[i+1]));
            return String.Join("&",parts);
        }

        internal string LoginUrl(string redirect,string state,string verifier)
        {
            return Authority+"authorize?"+Form("client_id",ClientId,"response_type","code","response_mode","query",
                "redirect_uri",redirect,"scope",Scope,"state",state,"prompt","select_account",
                "code_challenge",Challenge(verifier),"code_challenge_method","S256");
        }

        private static HttpListener Listen()
        {
            var ports=new Random();
            for(int i=0;i<8;i++)
            {
                var listener=new HttpListener();
                listener.Prefixes.Add("http://localhost:"+ports.Next(49152,65536)+"/");
                try { listener.Start(); return listener; }
                catch(HttpListenerException) { listener.Close(); }
            }
            throw new MailFailure("无法启动本机登录回调，请检查是否允许访问 localhost。");
        }

        private static void Reply(HttpListenerResponse response,bool ok)
        {
            string message=ok?"已收到微软登录结果，请回到真红桌宠确认连接状态。":"未完成授权，请回到真红桌宠。";
            byte[] html=Encoding.UTF8.GetBytes("<!doctype html><meta charset=utf-8><title>真红桌宠</title>"+
                "<style>body{margin:12% auto;max-width:36em;background:#fffbf7;font:18px system-ui;color:#593545}h2{color:#b03d60}</style>"+
                "<h2>真红桌宠 · Outlook</h2><p>"+message+"</p><p>可以关闭此页面。</p>");
            response.Headers["Cache-Control"]="no-store";
            response.Headers["Referrer-Policy"]="no-referrer";
            response.ContentType="text/html; charset=utf-8";
            response.Close(html,false);
        }

        internal void SignIn(CancellationToken cancel,Action<string> openBrowser=null)
        {
            string state=RandomValue(), verifier=RandomValue(), code, redirect;
            cancel.ThrowIfCancellationRequested();
            using(var listener=Listen())
            using(cancel.Register(listener.Close))
            {
                redirect=System.Linq.Enumerable.Single(listener.Prefixes);
                string link=LoginUrl(redirect,state,verifier);
                if(openBrowser==null) Process.Start(new ProcessStartInfo(link){UseShellExecute=true});
                else openBrowser(link);
                while(true)
                {
                    var context=listener.GetContext();
                    var request=context.Request;
                    if(!IPAddress.IsLoopback(request.RemoteEndPoint.Address) || request.HttpMethod!="GET" ||
                       request.Url.GetLeftPart(UriPartial.Path)!=redirect || request.QueryString["state"]!=state)
                    {
                        context.Response.StatusCode=400;
                        context.Response.Close();
                        continue;
                    }
                    code=request.QueryString["code"];
                    bool ok=!String.IsNullOrEmpty(code) && request.QueryString["error"]==null;
                    Reply(context.Response,ok);
                    if(!ok) throw new MailFailure("未获得授权。学校邮箱可能需要管理员批准，请查看微软登录页的提示。");
                    break;
                }
            }
            Token(Form("client_id",ClientId,"grant_type","authorization_code","redirect_uri",redirect,
                "code",code,"code_verifier",verifier,"scope",Scope),cancel);
        }

        private static string Field(Dictionary<string,object> result,string key)
        {
            object value;
            return result!=null && result.TryGetValue(key,out value) ? value as string : null;
        }

        private void Token(string form,CancellationToken cancel)
        {
            var json=send(Authority+"token",null,form,cancel);
            var obj=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(json);
            access=Field(obj,"access_token");
            string next=Field(obj,"refresh_token");
            if(!String.IsNullOrEmpty(next)) Refresh=next;
            if(String.IsNullOrEmpty(access) || String.IsNullOrEmpty(Refresh))
                throw new MailFailure("未取得离线授权，请重新连接该邮箱。",401);
            object life;
            int seconds;
            if(!obj.TryGetValue("expires_in",out life) || !Int32.TryParse(Convert.ToString(life),out seconds)) seconds=3600;
            expires=DateTime.UtcNow.AddSeconds(Math.Max(10,Math.Min(86400,seconds)-120));
        }

        private string Get(string url,CancellationToken cancel)
        {
            var uri=new Uri(url,UriKind.Absolute);
            if(uri.Scheme!="https" || uri.Host!="graph.microsoft.com" || !uri.IsDefaultPort || uri.UserInfo.Length!=0 ||
                !uri.AbsolutePath.StartsWith("/v1.0/me/mailFolders",StringComparison.OrdinalIgnoreCase))
                throw new MailFailure("收件箱同步地址异常，已停止请求。",403);
            for(int attempt=0;;attempt++)
            {
                cancel.ThrowIfCancellationRequested();
                if(access==null || DateTime.UtcNow>=expires)
                    Token(Form("client_id",ClientId,"grant_type","refresh_token","refresh_token",Refresh,"scope",Scope),cancel);
                try { return send(url,access,null,cancel); }
                catch(MailFailure e)
                {
                    if(e.Code!=401 || attempt!=0) throw;
                    access=null;
                }
            }
        }

        internal bool Poll(CancellationToken cancel)
        {
            if(String.IsNullOrEmpty(InboxId))
            {
                string json=Get("https://graph.microsoft.com/v1.0/me/mailFolders/inbox?$select=id",cancel);
                InboxId=Field(new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(json),"id");
                if(String.IsNullOrEmpty(InboxId)) throw new MailFailure("未找到此账号的 Microsoft 收件箱。",404);
            }
            Func<string,string> get=url=>Get(url,cancel);
            if(inbox==null) inbox=new InboxDelta(InboxId);
            try { return inbox.Poll(get,DateTime.UtcNow); }
            catch(MailFailure ex)
            {
                if(ex.Code!=410) throw;
                inbox=new InboxDelta(InboxId);
                return inbox.Poll(get,DateTime.UtcNow);
            }
        }

        private static string Request(string url,string bearer,string form,CancellationToken cancel)
        {
            cancel.ThrowIfCancellationRequested();
            // The standalone .NET Framework build must use the same TLS setting as UpdateCheck.
            ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
            var req=(HttpWebRequest)WebRequest.Create(url);
            req.AllowAutoRedirect=false;
            req.CachePolicy=new RequestCachePolicy(RequestCacheLevel.NoCacheNoStore);
            req.Timeout=req.ReadWriteTimeout=20000;
            req.Accept="application/json";
            if(bearer!=null) req.Headers[HttpRequestHeader.Authorization]="Bearer "+bearer;
            using(cancel.Register(req.Abort))
            try
            {
                if(form!=null)
                {
                    req.Method="POST";
                    req.ContentType="application/x-www-form-urlencoded";
                    var data=Encoding.UTF8.GetBytes(form);
                    req.ContentLength=data.Length;
                    using(var stream=req.GetRequestStream()) stream.Write(data,0,data.Length);
                }
                using(var response=(HttpWebResponse)req.GetResponse())
                {
                    if(response.StatusCode!=HttpStatusCode.OK) throw new MailFailure("微软服务暂时不可用，将重试。");
                    using(var input=new StreamReader(response.GetResponseStream(),Encoding.UTF8)) return input.ReadToEnd();
                }
            }
            catch(WebException e)
            {
                cancel.ThrowIfCancellationRequested();
                using(var response=e.Response as HttpWebResponse)
                {
                    int status=response==null ? 0 : (int)response.StatusCode;
                    int delay;
                    if(status==429 || status==503)
                    {
                        Int32.TryParse(response.Headers["Retry-After"],out delay);
                        throw new MailFailure("微软服务繁忙，将稍后重试。",status,Math.Max(60,delay));
                    }
                    if(status==401 || (form!=null && status==400))
                        throw new MailFailure("请检查应用注册信息或重新授权此账号。",401);
                    if(status==403) throw new MailFailure("无邮件读取权限，请检查 Mail.ReadBasic 或联系学校管理员。",403);
                    if(status==404) throw new MailFailure("找不到收件箱，请确认该账号已开通微软邮箱。",404);
                    throw new MailFailure("暂时无法同步，稍后自动重试。",status);
                }
            }
        }
    }
}
