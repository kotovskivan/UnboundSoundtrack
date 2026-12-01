using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

// Песни по ссылке Deezer (24.11, идея my0ldfr13nd с Nexus Heat; разведка — tasks/2026-11-24-deezer.md): песня / альбом / плейлист.
// Как Spotify: звук из Deezer НЕ берем — только список «исполнитель — название — длина», каждую песню ищет Spot.Find на YT Music, качает Yt.Get.
// Список — публичный API api.deezer.com без ключа и без входа (JSON). Предела 100, как у Spotify embed, нет: страницы по 500 через next.
// По условиям Deezer API — для одобренных разработчиков; закроют ключом — dzFail / dzNet, остальная программа работает. Ничего не храним, кроме названий.
// Ссылки: www.deezer.com/(xx/)track|album|playlist/<id>; короткие link.deezer.com/s/<код> (301, id в параметре dest)
// и deezer.page.link/<код> (302 на www.deezer.com). В лог — только тип и id (в короткой ссылке есть host= — id того, кто поделился: не пишем).
static class Dz
{
    const string API = "https://api.deezer.com/";
    const int Max = 3000;   // больше песен из одной ссылки не берем (поиск на YT Music — по одной, это часы)
    static readonly JavaScriptSerializer J = new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 100 };

    public static bool Is(string url)
    {
        Uri u; url = (url ?? "").Trim();
        if (!Uri.TryCreate(url, UriKind.Absolute, out u) || (u.Scheme != "https" && u.Scheme != "http")) return false;
        string h = u.Host.ToLowerInvariant();
        return h == "deezer.com" || h == "www.deezer.com" || h == "link.deezer.com" || h == "deezer.page.link";
    }

    // www.deezer.com/(xx/)<тип>/<id> -> тип, id; короткую ссылку — раскрыть (без перехода по ней дальше deezer.com)
    static bool Parse(string url, out string kind, out string id, int hop = 0)
    {
        kind = id = null;
        Uri u; url = (url ?? "").Trim();
        if (url.Length == 0 || url.Length > 1000 || !Uri.TryCreate(url, UriKind.Absolute, out u)) return false;
        string h = u.Host.ToLowerInvariant();
        if (h == "link.deezer.com" || h == "deezer.page.link")
        {
            if (hop >= 3) return false;
            string dest = Q(u, "dest");   // link.deezer.com/s/…?dest=… бывает и в самой ссылке
            if (!string.IsNullOrEmpty(dest) && Is(dest)) return Parse(dest, out kind, out id, hop + 1);
            string to = Location(url);
            return to != null && Is(to) && Parse(to, out kind, out id, hop + 1);
        }
        if (h != "deezer.com" && h != "www.deezer.com") return false;
        var seg = u.AbsolutePath.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries).ToList();
        if (seg.Count > 0 && Regex.IsMatch(seg[0], @"^[a-z]{2}(-[a-z]{2})?$", RegexOptions.IgnoreCase)) seg.RemoveAt(0);   // /en/, /fr/, /pt-br/
        if (seg.Count < 2 || !Regex.IsMatch(seg[1], @"^\d{1,20}$")) return false;
        kind = seg[0].ToLowerInvariant(); id = seg[1];
        return true;
    }

    // короткая ссылка -> куда ведет (Location первого ответа; dest из него, если он есть)
    static string Location(string url)
    {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        try
        {
            var rq = (HttpWebRequest)WebRequest.Create(url);
            rq.AllowAutoRedirect = false; rq.Timeout = 15000; rq.ReadWriteTimeout = 15000; rq.UserAgent = "Mozilla/5.0";
            using (var rs = (HttpWebResponse)rq.GetResponse())
            {
                string loc = rs.Headers["Location"];
                if (string.IsNullOrEmpty(loc)) { App.Log("Deezer short link: no redirect (HTTP " + (int)rs.StatusCode + ")"); return null; }
                Uri to; if (!Uri.TryCreate(new Uri(url), loc, out to)) return null;
                string dest = Q(to, "dest");
                return !string.IsNullOrEmpty(dest) ? dest : to.GetLeftPart(UriPartial.Path);   // без ?host=… и прочего
            }
        }
        catch (WebException x)
        {
            var hr = x.Response as HttpWebResponse;
            App.Log("Deezer short link -> " + (hr != null ? "HTTP " + (int)hr.StatusCode : x.Status.ToString()));
            if (hr == null) throw new UserError("dzNet");
            return null;
        }
    }

    // ссылка -> {kind, title, by, items: [{sp, url, title, artist, dur, hidden}], cut, free} — как Spot.List (окно то же)
    public static Dictionary<string, object> List(string url)
    {
        string kind, id;
        if (!Parse(url, out kind, out id)) throw new UserError("dzGone");   // 24.11 песочница 1.0.6: как у Spotify — было «Це не посилання YouTube»
        if (kind != "track" && kind != "album" && kind != "playlist") throw new UserError("dzKind");
        var items = new List<object>(); string title = "", by = ""; bool cut = false;
        if (kind == "track")
        {
            var t = Get("track/" + id);
            items.Add(Item(t));
            title = Str(t, "title") ?? ""; by = Str(At(t, "artist"), "name") ?? "";
        }
        else
        {
            var meta = Get(kind + "/" + id);
            title = Str(meta, "title") ?? "";
            by = kind == "album" ? Str(At(meta, "artist"), "name") ?? "" : Str(At(meta, "creator"), "name") ?? "";
            string next = API + kind + "/" + id + "/tracks?limit=500";
            for (int page = 0; next != null && page < 20; page++)
            {
                var r = GetUrl(next);
                foreach (var t in ((r.ContainsKey("data") ? r["data"] as IEnumerable : null) ?? new object[0]).OfType<Dictionary<string, object>>())
                {
                    if (Str(t, "type") != null && Str(t, "type") != "track") continue;   // в плейлисте бывают эпизоды подкастов
                    if (items.Count >= Max) { cut = true; break; }
                    items.Add(Item(t));
                }
                if (cut) break;
                next = Str(r, "next");
                if (next != null && !next.StartsWith(API, StringComparison.OrdinalIgnoreCase)) next = null;   // дальше — только api.deezer.com
            }
        }
        App.Log("Deezer " + kind + " " + id + " «" + title + "»: " + items.Count + " songs" + (cut ? " (cut at " + Max + ")" : ""));
        long free = -1;
        try { free = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(App.Root))).AvailableFreeSpace; } catch { }
        return new Dictionary<string, object> { { "kind", kind }, { "title", title }, { "by", by }, { "items", items }, { "cut", cut }, { "free", free }, { "src", "deezer" } };
    }

    // песня Deezer: title — с версией («Hey Jude (Remastered 2015)»; Spot.Find сам ищет и без нее), artist — главный исполнитель
    static Dictionary<string, object> Item(Dictionary<string, object> t)
    {
        string tid = Num(t, "id").ToString("0", CultureInfo.InvariantCulture);
        string title = Str(t, "title") ?? Str(t, "title_short") ?? "";
        string artist = (Str(At(t, "artist"), "name") ?? "").Replace(' ', ' ').Trim();
        return new Dictionary<string, object> { { "sp", "dz" + tid }, { "url", "https://www.deezer.com/track/" + tid }, { "title", title }, { "artist", artist },
                                                { "dur", Math.Round(Num(t, "duration")) }, { "hidden", title == "" } };
    }

    static Dictionary<string, object> Get(string path) { return GetUrl(API + path); }
    // ответ API: ошибка приходит JSON-ом при HTTP 200 — {"error":{"code":800,"message":"no data"}}; 4 / 700 — квота: пауза 5 с и повтор
    static Dictionary<string, object> GetUrl(string url)
    {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        for (int attempt = 0; ; attempt++)
        {
            string body;
            try
            {
                var rq = (HttpWebRequest)WebRequest.Create(url);
                rq.Timeout = 20000; rq.ReadWriteTimeout = 20000; rq.UserAgent = "Mozilla/5.0";
                rq.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                using (var rs = (HttpWebResponse)rq.GetResponse())
                using (var sr = new StreamReader(rs.GetResponseStream(), Encoding.UTF8)) body = sr.ReadToEnd();
            }
            catch (WebException x)
            {
                var hr = x.Response as HttpWebResponse; int code = hr != null ? (int)hr.StatusCode : 0;
                App.Log("Deezer API -> " + (code > 0 ? "HTTP " + code : x.Status.ToString()));
                if (attempt == 0 && (code == 0 || code == 429 || code >= 500)) { Thread.Sleep(code == 429 ? 5000 : 1000); continue; }
                if (code == 0) throw new UserError("dzNet");
                if (code == 404) throw new UserError("dzGone");
                throw new UserError("dzFail", "HTTP " + code);
            }
            Dictionary<string, object> d;
            try { d = J.Deserialize<Dictionary<string, object>>(body); }
            catch (Exception x) { App.Log("Deezer API: not JSON (" + body.Length + " chars) " + x.GetType().Name); throw new UserError("dzFail", "json"); }
            var err = At(d, "error");
            if (err == null) return d;
            int ec = (int)Num(err, "code");
            App.Log("Deezer API error " + ec + " " + Str(err, "type") + " " + Str(err, "message"));
            if ((ec == 4 || ec == 700) && attempt < 2) { Thread.Sleep(5000); continue; }
            if (ec == 800) throw new UserError("dzGone");   // нет такой / приватный плейлист
            throw new UserError("dzFail", "code " + ec);
        }
    }

    // параметр запроса ссылки (раскодированный) или null
    static string Q(Uri u, string name)
    {
        foreach (string p in u.Query.TrimStart('?').Split('&'))
        {
            int k = p.IndexOf('=');
            if (k > 0 && p.Substring(0, k) == name) { try { return Uri.UnescapeDataString(p.Substring(k + 1).Replace('+', ' ')); } catch { return null; } }
        }
        return null;
    }
    static Dictionary<string, object> At(Dictionary<string, object> d, string k)
    {
        object v; return d != null && d.TryGetValue(k, out v) ? v as Dictionary<string, object> : null;
    }
    static string Str(Dictionary<string, object> d, string k)
    {
        object v; string s = d != null && d.TryGetValue(k, out v) ? v as string : null;
        return string.IsNullOrWhiteSpace(s) ? null : s.Trim();
    }
    static double Num(Dictionary<string, object> d, string k)
    {
        object v; if (d == null || !d.TryGetValue(k, out v) || v == null) return 0;
        try { return Convert.ToDouble(v, CultureInfo.InvariantCulture); } catch { return 0; }
    }
}
