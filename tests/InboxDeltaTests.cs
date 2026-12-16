using System;
using System.Globalization;
using System.IO;

namespace ShinkuPet
{
    internal static class InboxDeltaTests
    {
        private static readonly DateTime Start = new DateTime(2026,12,16,5,0,0,DateTimeKind.Utc);
        private const string Folders = "https://graph.microsoft.com/v1.0/me/mailFolders";
        private const string Path = Folders+"/inbox/messages/delta";
        private const string Cursor = Path+"?$deltatoken=abc%2Bdef%3D";
        private const string InboxId = "AQMkADNkNAAAgEMAAAA";
        private const string Next = "https://graph.microsoft.com/v1.0/me/mailfolders('"+InboxId+"')/messages/delta?$skiptoken=GwcBoTmPuoTQWfcsAbkYM";

        private static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("Inbox delta: "+message);
        }

        private static string Message(string id, int seconds)
        {
            return "{\"id\":\""+id+"\",\"receivedDateTime\":\""+
                Start.AddSeconds(seconds).ToString("o",CultureInfo.InvariantCulture)+"\"}";
        }

        private static string Page(string link, bool final, params string[] messages)
        {
            return "{\"value\":["+String.Join(",",messages)+"],\"@odata."+
                (final ? "deltaLink" : "nextLink")+"\":\""+link+"\"}";
        }

        private static void NewMailOnly()
        {
            var inbox = new InboxDelta(InboxId);
            int calls = 0;
            Check(!inbox.Poll(url => {
                if (++calls == 1)
                {
                    Check(Uri.UnescapeDataString(url) == Path+"?changeType=created&$select=id,receivedDateTime"+
                        "&$filter=receivedDateTime ge 2026-12-16T04:58:00Z","only basic Inbox metadata");
                    return Page(Next,false,Message("old",-30));
                }
                Check(url == Next,"preserve server pagination URL");
                return Page(Cursor,true,Message("existing",0));
            },Start) && calls==2,"silent initial sync across pages");

            Check(!inbox.Poll(url => {
                Check(url==Cursor,"preserve opaque delta token");
                return Page(Cursor,true,Message("old",-30),Message("existing",0),Message("moved",-500),
                    Message("future",900),"{\"id\":\"gone\",\"@removed\":{}}","{\"id\":\"missing-date\"}");
            },Start.AddSeconds(10)),"ignore preexisting, old, invalid, removed and future messages");
            Check(inbox.Poll(url => Page(Cursor,true,Message("a",-10),Message("a",-10)),Start.AddSeconds(20)),
                "clock skew and batched arrivals");
            Check(!inbox.Poll(url => Page(Cursor,true),Start.AddSeconds(25)),"empty delta");
            Check(!inbox.Poll(url => Page(Cursor,true,Message("a",-10)),Start.AddSeconds(30)),
                "deduplicate even across empty deltas");
            Check(!inbox.Poll(url => url==Cursor ? Page(Next,false,Message("b",32)) :
                Page(Cursor,true,"{\"id\":\"b\",\"@removed\":{\"reason\":\"deleted\"}}"),Start.AddSeconds(40)),
                "do not announce mail removed during pagination");
            Check(inbox.Poll(url => Page(Cursor,true,Message("A",45)),Start.AddSeconds(50)),
                "case sensitive message IDs");
        }

        private static void Retry()
        {
            var inbox = new InboxDelta(InboxId);
            inbox.Poll(url => Page(Cursor,true),Start);
            bool failed=false;
            try
            {
                inbox.Poll(url => {
                    if (url == Cursor) return Page(Next,false,Message("delayed",20));
                    throw new IOException("Offline");
                },Start.AddSeconds(30));
            }
            catch (IOException) { failed=true; }
            Check(failed,"propagate interrupted page");
            string delta = Folders+"(%27AQMkADNkNAAAgEMAAAA%27)/messages/microsoft.graph.delta?%24deltatoken=abc";
            Check(inbox.Poll(url => {
                Check(url==Cursor,"retry previous cursor after failed round");
                return Page(delta,true,Message("delayed",20));
            }, Start.AddHours(1)),"offline interval must not hide new mail");
            Check(!inbox.Poll(url => {
                Check(url==delta,"encoded OData URL");
                return Page(Cursor,true,Message("delayed",20));
            },Start.AddHours(1).AddSeconds(20)),"stale mail after recovery");
        }

        private static void RejectBadLinks()
        {
            foreach (string bad in new[] {
                Next.Replace("https://","http://"),Next.Replace(".com/",".com.example.org/"),
                Next.Replace(".com/",".com@example.org/"),Next.Replace("/me/","/users/other/"),
                Next.Replace(InboxId,"sentitems"),Next.Replace("/messages/","/events/"),
                Next.Replace("/messages/","/messages/../"),Next.Replace("skiptoken","deltatoken"),
                Next+"&$expand=attachments",Next+"#fragment",Next.Replace(InboxId,"AQMkADNkNAAAgEMAAAB")
            })
            {
                var inbox = new InboxDelta(InboxId);
                inbox.Poll(url => Page(Cursor,true),Start);
                int calls=0;
                try
                {
                    inbox.Poll(url => { calls++; return Page(bad,false); },Start.AddSeconds(10));
                    throw new Exception("Accepted invalid nextLink");
                }
                catch (InvalidDataException) { Check(calls==1,"reject invalid link before making a request"); }
            }
        }

        public static void Run()
        {
            var inbox = new InboxDelta("AQMk+ab/c-d_ef=");
            string encoded = Folders+"/AQMk%2Bab%2Fc-d_ef%3D/messages/delta?$deltatoken=a";
            Check(!inbox.Poll(url => Page(encoded,true),Start),"escaped opaque folder ID");
            NewMailOnly();
            Retry();
            RejectBadLinks();
        }
    }
}
