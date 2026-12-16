using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace ShinkuPet
{
    // One instance per signed-in mailbox. No cursor or message ID is written to disk.
    internal sealed class InboxDelta
    {
        private const string Folders = "https://graph.microsoft.com/v1.0/me/mailFolders";
        private static readonly Regex Path = new Regex(
            @"\A(?:/(?<id>[a-z0-9_+/=-]+)|\('(?<id>[a-z0-9_+/=-]+)'\))/messages/(?:microsoft\.graph\.)?delta\z",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private readonly JavaScriptSerializer json = new JavaScriptSerializer();
        private readonly string folderId;
        private string deltaLink;
        private DateTime lastSync;
        private Dictionary<string,DateTime> seen = new Dictionary<string,DateTime>();

        public InboxDelta(string inboxId)
        {
            if (String.IsNullOrWhiteSpace(inboxId)) throw new ArgumentException("Missing Inbox ID","inboxId");
            folderId = inboxId;
        }

        private static string Text(Dictionary<string,object> data, string key)
        {
            object value;
            return data.TryGetValue(key, out value) ? value as string : null;
        }

        // Graph can replace the well-known Inbox alias with its opaque folder ID.
        // Validate the destination before handing it to the authenticated transport.
        // Preserve the original token bytes, including any URL escapes.
        private void Validate(string link, bool last)
        {
            int q = link.IndexOf('?');
            if (q <= Folders.Length || !link.StartsWith(Folders, StringComparison.OrdinalIgnoreCase) ||
                link.IndexOfAny(new[]{'#','\r','\n','\\'}) >= 0)
                throw new InvalidDataException("Outlook 返回的同步地址无效。");
            var path = Path.Match(Uri.UnescapeDataString(link.Substring(Folders.Length, q-Folders.Length)));
            string token = last ? "deltatoken" : "skiptoken";
            if (!path.Success || !Regex.IsMatch(link.Substring(q+1),
                @"\A(?:\$|%24)"+token+@"=[^&\s]+\z",RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                throw new InvalidDataException("Outlook 同步链接格式无效。");
            string id = path.Groups["id"].Value;
            if (!id.Equals("inbox",StringComparison.OrdinalIgnoreCase) && id != folderId)
                throw new InvalidDataException("Outlook 同步范围已改变。");
        }

        public bool Poll(Func<string,string> get, DateTime utcNow)
        {
            // Allow for modest clock skew. Measure from the last successful round,
            // not the current time, so a network outage doesn't lose new messages.
            bool first = deltaLink == null;
            DateTime since = (first ? utcNow : lastSync).AddMinutes(-2);
            DateTime retainFrom = utcNow.AddMinutes(-2);
            DateTime latest = utcNow.AddMinutes(2);
            string url = deltaLink ?? Folders+"/inbox/messages/delta?changeType=created" +
                "&$select=id,receivedDateTime&$filter=receivedDateTime%20ge%20" +
                since.ToString("yyyy-MM-ddTHH:mm:ssZ",CultureInfo.InvariantCulture);
            var visited = new HashSet<string>();
            var added = new HashSet<string>();
            var removed = new HashSet<string>();
            var recent = new Dictionary<string,DateTime>();
            foreach (var item in seen)
                if (item.Value >= retainFrom) recent.Add(item.Key,item.Value);
            while (true)
            {
                if (!visited.Add(url) || visited.Count > 512)
                    throw new InvalidDataException("Outlook 同步分页异常。");
                var page = json.DeserializeObject(get(url)) as Dictionary<string,object>;
                object value;
                if (page == null || !page.TryGetValue("value", out value) || !(value is object[]))
                    throw new InvalidDataException("Outlook 收件箱响应无效。");
                foreach (object entry in (object[])value)
                {
                    var row = entry as Dictionary<string,object>;
                    if (row == null) throw new InvalidDataException("Outlook 收件箱条目无效。");
                    string id = Text(row,"id");
                    if (String.IsNullOrWhiteSpace(id)) continue;
                    if (row.ContainsKey("@removed")) { removed.Add(id); recent[id]=utcNow; continue; }
                    DateTime received;
                    if (!DateTime.TryParse(Text(row,"receivedDateTime"),CultureInfo.InvariantCulture,
                        DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out received) ||
                        received < since || received > latest) continue;
                    if (!first && !seen.ContainsKey(id)) added.Add(id);
                    if (received >= retainFrom) recent[id] = received;
                }
                string next = Text(page,"@odata.nextLink"), delta = Text(page,"@odata.deltaLink");
                if ((next == null) == (delta == null))
                    throw new InvalidDataException("Outlook 未返回有效的后续同步地址。");
                url = next ?? delta;
                Validate(url,delta != null);
                if (delta != null) break;
            }
            // Commit only once every page is valid. A retry must see the same
            // previous cursor and deduplication state, even after a partial round.
            added.ExceptWith(removed);
            deltaLink = url;
            lastSync = utcNow;
            seen = recent;
            return added.Count > 0;
        }
    }
}
