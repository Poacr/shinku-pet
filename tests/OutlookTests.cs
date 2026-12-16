using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace ShinkuPet
{
    internal static class OutlookTests
    {
        private const string Id="e77c5089-a7a8-4254-8ae1-afdc062fb8ce";
        private const string Folder="AQMkADNkNAAAgEMAAAA";
        private const string Url="https://graph.microsoft.com/v1.0/me/mailFolders/inbox/messages/delta";
        private static void Check(bool ok,string why)
        {
            if(!ok) throw new Exception("Outlook: "+why);
        }

        private static void Protocol()
        {
            const string v="dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk";
            Check(OutlookClient.Challenge(v)=="E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM","PKCE vector");
            foreach(string tenant in new[]{"common","consumers","organizations",Id})
            {
                string link=new OutlookClient(Id,tenant).LoginUrl("http://localhost:55501/","nonce",v);
                Check(link.StartsWith("https://login.microsoftonline.com/"+tenant+"/oauth2/v2.0/authorize?") &&
                    link.Contains("code_challenge_method=S256") && !link.Contains(v) && link.Contains("state=nonce") &&
                    Uri.UnescapeDataString(link).Contains("scope=offline_access https://graph.microsoft.com/Mail.ReadBasic&") &&
                    link.Contains("prompt=select_account"),"scope, state and account picker");
            }
            try { new OutlookClient(Id,"common/other"); throw new Exception("Bad tenant accepted"); }
            catch(MailFailure) {}
            int tokens=0,calls=0;
            var client=new OutlookClient(Id,"common","offline-token",null,(url,auth,form,cancel)=>{
                if(form!=null)
                {
                    Check(auth==null && url=="https://login.microsoftonline.com/common/oauth2/v2.0/token" &&
                        form.Contains("grant_type=refresh_token") && form.Contains(tokens==0?"offline-token":"rotated1"),"refresh request");
                    tokens++;
                    return "{\"access_token\":\"access"+tokens+"\",\"refresh_token\":\"rotated"+tokens+"\",\"expires_in\":3600}";
                }
                Check(auth=="access"+tokens && !url.Contains("token=rotated"),"scoped bearer");
                if(url.EndsWith("/inbox?$select=id")) return "{\"id\":\""+Folder+"\"}";
                Check(url.StartsWith(Url+"?"),"Inbox only");
                calls++;
                if(calls==2) throw new MailFailure("expired",401);
                if(calls==5) throw new MailFailure("reset",410);
                string row="{\"id\":\"item\",\"receivedDateTime\":\""+DateTime.UtcNow.ToString("o")+"\"}";
                return "{\"@odata.deltaLink\":\""+Url+"?$deltatoken=one\",\"value\":["+(calls==1?"":row)+"]}";
            });
            Check(!client.Poll(CancellationToken.None) && client.InboxId==Folder,"baseline");
            Check(client.Poll(CancellationToken.None) && client.Refresh=="rotated2","reauthorize and report new mail");
            Check(!client.Poll(CancellationToken.None),"no repeat on next poll");
            Check(!client.Poll(CancellationToken.None) && calls==6,"expired cursor re-baselines silently");
        }

        // Only a local callback is exercised. The browser and token endpoint are fakes.
        private static void Loopback()
        {
            string challenge=null;
            var client=new OutlookClient(Id,"common",null,null,(url,bearer,form,ct)=>{
                string verifier=form.Split('&').Single(p=>p.StartsWith("code_verifier=")).Split('=')[1];
                Check(form.Contains("code=sample") && OutlookClient.Challenge(verifier)==challenge &&
                    !form.Contains("client_secret") && bearer==null,"exchange authorization code with PKCE");
                return "{\"access_token\":\"test\",\"refresh_token\":\"test-refresh\"}";
            });
            Task browser=null;
            using(var timeout=new CancellationTokenSource(12000))
            {
                client.SignIn(timeout.Token,link=>{
                    var fields=new Uri(link).Query.Substring(1).Split('&')
                        .Select(p=>p.Split('=')).ToDictionary(p=>p[0],p=>Uri.UnescapeDataString(p[1]));
                    challenge=fields["code_challenge"];
                    string redirect=fields["redirect_uri"];
                    Check(new Uri(redirect).Host=="localhost","loopback only");
                    browser=Task.Run(delegate {
                        using(var http=new WebClient { Proxy=null })
                        {
                            try
                            {
                                http.DownloadString(redirect+"?state=wrong&code=bad");
                                throw new Exception("Callback accepted wrong state");
                            }
                            catch(WebException e)
                            {
                                using(var response=(HttpWebResponse)e.Response)
                                    Check(response!=null && response.StatusCode==HttpStatusCode.BadRequest,"reject foreign callbacks");
                            }
                            http.DownloadString(redirect+"?state="+fields["state"]+"&code=sample");
                        }
                    });
                });
                browser.GetAwaiter().GetResult();
                Check(client.Refresh=="test-refresh","loopback completion");
            }
        }

        private static void Accounts()
        {
            string dir=Path.Combine(Path.GetTempPath(),"Shinku-test-"+Guid.NewGuid().ToString("N"));
            try
            {
                using(var watch=new OutlookWatch(dir))
                {
                    Check(!watch.Tick(0,true) && !Directory.Exists(dir),"disabled without opt-in");
                    foreach(string label in new[]{"personal","school"})
                    {
                        var a=new OutlookAccount(label,new OutlookClient(Id,"common","offline-marker-"+label,Folder+label));
                        watch.Save(a);
                        watch.Save(a);
                        Check(!System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(a.Path)).Contains("offline-marker"),"encrypted on disk");
                    }
                }
                using(var watch=new OutlookWatch(dir))
                {
                    Check(watch.Accounts.Count==2 && watch.Tick(100,false)==false,"separate saved accounts");
                    foreach(var a in watch.Accounts) Check(a.Client.Refresh=="offline-marker-"+a.Label && !a.Busy,"isolated pause");
                    watch.Disconnect(watch.Accounts.First(a=>a.Label=="personal"));
                    Check(watch.Accounts.Count==1 && watch.Accounts[0].Label=="school","independent disconnect");
                }
                using(var watch=new OutlookWatch(dir))
                {
                    Check(watch.Accounts.Count==1,"disconnect survives restart");
                    watch.Disconnect(watch.Accounts[0]);
                    Check(Directory.GetFiles(dir).Length==0,"local token removed");
                }
            }
            finally
            {
                if(Directory.Exists(dir))
                {
                    foreach(string f in Directory.GetFiles(dir)) File.Delete(f);
                    Directory.Delete(dir);
                }
            }
        }

        private static void Reactions()
        {
            using(var art=new Art())
            foreach(int size in Preferences.Sizes)
            {
                var m=new Motion();
                using(var r=new Renderer(art,m,size))
                {
                    foreach(int outfit in new[]{0,1,2,4})
                    {
                        m.Mouse("middle",0);
                        r.Draw(outfit,122);
                        using(var before=(Bitmap)r.Frame.Clone())
                        {
                            m.Mouse("wheelUp",0);
                            r.Draw(outfit,122);
                            int changed=0;
                            for(int y=0;y<r.Frame.Height;y++)
                            for(int x=0;x<r.Frame.Width;x++)
                            {
                                if(before.GetPixel(x,y)==r.Frame.GetPixel(x,y)) continue;
                                Check(outfit==0 && y<r.Frame.Height*.56 && y>0,"ears must not touch face or other outfits");
                                changed++;
                            }
                            Check(outfit!=0 || changed>50,"missing ears");
                        }
                        m.Play("mail",500,3500);
                        r.Draw(outfit,1000);
                        Check(m.Pose(3999,outfit)=="mail" && m.Pose(4000,outfit)=="idle","short mail notification");
                        if(size==256 && outfit==0) r.Frame.Save("build/letter.png",System.Drawing.Imaging.ImageFormat.Png);
                    }
                }
            }
        }

        internal static void Run() { Protocol(); Loopback(); Accounts(); Reactions(); }
    }
}
