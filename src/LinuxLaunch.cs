// Строка запуска в Steam на SteamOS / Linux — программа вписывает ее сама (02.12.2026, Ваня: «чтоб программа сама вписывала»). В обновление после 1.0.6.
// Ручная вставка (окно: шаги + «Копіювати») остается запасным путем, если вписать не вышло.
//
// Почему Steam закрываем: Steam держит localconfig.vdf в памяти и пишет его, когда сам решит (ПК 02.12: Steam запущен 06:26, файл записан 09:28 —
// пишет и на ходу, и при выходе), — правку при открытом Steam он затрет. Поэтому: Steam закрываем, ждем выхода, копия файла с датой рядом,
// вписываем, сверяем, Steam открываем снова (если был открыт).
// Закрыть / открыть Steam просим лаунчер (steamos/start.sh, сторона Linux): программа под Proton в контейнере Steam Runtime,
// команды steam там нет. Просьба — файл data/host-req («<номер> <команда>»), ответ — data/host-ans. Лаунчера нет / молчит — ручные шаги.
// Аккаунт — последний входивший (config/loginusers.vdf, MostRecent "1"); остальных не трогаем. Один аккаунт — он.
// Чужие параметры человека остаются: к его строке дописываем WINEDLLOVERRIDES (cryptbase) и -dataPath, %command% — один.
// Не вышло на любом шаге — файл как был (копия возвращается), Steam открыт снова, окно показывает ручные шаги.
// Файл читаем и пишем байтами как есть (Latin-1 = байт в знак): имена друзей и т.п. в любой кодировке не портятся.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

static class LxLaunch
{
    const string Base64 = "76561197960265728";   // SteamID64 = это + номер папки userdata
    static readonly Encoding Raw = Encoding.GetEncoding(28591);

    // ---------- окно: запуск в фоне + шаги ----------
    static readonly object gate = new object();
    static Thread th; static volatile string step = ""; static Dictionary<string, object> last;
    public static Dictionary<string, object> Start()
    {
        lock (gate)
        {
            if (th == null || !th.IsAlive)
            {
                last = null; step = "check";
                th = new Thread(() =>
                {
                    Dictionary<string, object> r;
                    try { r = Write(); }
                    catch (Exception e) { App.Log("launch write: " + e); r = Fail(new Dictionary<string, object>(), "noSteam", e.Message); }
                    lock (gate) { last = r; step = "done"; }
                }) { IsBackground = true };
                th.Start();
            }
            return View();
        }
    }
    public static Dictionary<string, object> View()
    {
        lock (gate) return new Dictionary<string, object> { { "busy", th != null && th.IsAlive }, { "step", step }, { "res", last } };
    }

    static Dictionary<string, object> Fail(Dictionary<string, object> r, string why, string info)
    {
        r["ok"] = false; r["why"] = why;
        App.Log("launch write: not done - " + why + (info != null ? " (" + info + ")" : ""));
        return r;
    }

    // ---------- главное: вписать ----------
    public static Dictionary<string, object> Write()
    {
        var res = new Dictionary<string, object>();
        if (!Lx.Wine) return Fail(res, "noSteam", "not Wine");
        if ((bool)Lx.Launch()["set"]) { res["ok"] = true; res["already"] = true; return res; }
        step = "check";
        string why, f = Target(out why);
        if (f == null) return Fail(res, "noConfig", why);
        string before, after;
        // проба на файле как есть: файл такой, как ждем, и строка сливается — иначе Steam зря не закрываем
        try { Put(Read(f), out before, out after); }
        catch (Exception e) { return Fail(res, "noConfig", f + ": " + e.Message); }
        if (GameRunning()) return Fail(res, "gameRunning", null);
        if (Host("ping", 5) != "pong") return Fail(res, "noSteam", "launcher does not answer");
        step = "stop";
        string a = Host("steam-stop", 100);
        App.Log("launch write: steam-stop -> " + (a ?? "no answer"));
        bool was;
        if (a == "stopped") was = true;
        else if (a == "notrunning") was = false;
        else return Fail(res, a == "fromsteam" ? "fromSteam" : a == "timeout" ? "steamBusy" : "noSteam", a);
        string bak = null;
        try
        {
            step = "write";
            string t = Read(f);   // свежий: Steam записал его при выходе
            string nt = Put(t, out before, out after);
            bak = f + ".before-unbound-soundtrack-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
            File.Copy(f, bak, false);
            // как user.reg в Linux.cs: .tmp → поверх (тот же файл, права и владелец те же), .tmp убрать
            File.WriteAllText(f + ".tmp", nt, Raw); File.Copy(f + ".tmp", f, true); File.Delete(f + ".tmp");
            // сверка: в файле ровно наш текст и Launch() видит строку
            if (Read(f) != nt || !(bool)Lx.Launch()["set"]) throw new IOException("verify");
            res["ok"] = true; res["line"] = after; res["was"] = before; res["backup"] = bak;
            App.Log("launch write: " + f + " LaunchOptions [" + before + "] -> [" + after + "], backup " + bak);
        }
        catch (Exception e)
        {
            if (bak != null && File.Exists(bak)) try { File.Copy(bak, f, true); App.Log("launch write: restored " + f); } catch (Exception e2) { App.Log("launch write: RESTORE FAILED " + e2.Message); }
            try { File.Delete(f + ".tmp"); } catch { }
            res.Clear(); Fail(res, "writeFail", e.Message);
        }
        finally
        {
            if (was) { step = "start"; string s = Host("steam-start", 45); res["steam"] = s ?? "noanswer"; App.Log("launch write: steam-start -> " + (s ?? "no answer")); }
            else res["steam"] = "wasClosed";
        }
        return res;
    }

    static string Read(string f) { return File.ReadAllText(f, Raw); }

    // ---------- просьба к лаунчеру (start.sh): ping / steam-stop / steam-start → ответ; нет ответа за sec — null ----------
    static string Host(string cmd, int sec)
    {
        string req = Path.Combine(App.DataDir, "host-req"), ans = Path.Combine(App.DataDir, "host-ans"), id = DateTime.UtcNow.Ticks.ToString();
        try { File.Delete(ans); } catch { }
        File.WriteAllText(req + ".tmp", id + " " + cmd + "\n", new UTF8Encoding(false));
        if (File.Exists(req)) File.Delete(req);
        File.Move(req + ".tmp", req);
        var until = DateTime.Now.AddSeconds(sec);
        while (DateTime.Now < until)
        {
            try
            {
                if (File.Exists(ans))
                {
                    string[] p = File.ReadAllText(ans).Trim().Split(new[] { ' ' }, 2);
                    if (p.Length == 2 && p[0] == id) { File.Delete(ans); return p[1].Trim(); }
                }
            }
            catch { }
            Thread.Sleep(200);
        }
        try { File.Delete(req); } catch { }   // лаунчер не взял — просьбу убираем, чтобы не выполнилась потом
        return null;
    }

    // ---------- чей localconfig.vdf ----------
    // как Lx.SteamRoots (там private): STEAM_COMPAT_CLIENT_INSTALL_PATH (его ставит start.sh) + обычные места Steam в домашней папке
    static List<string> Roots()
    {
        var r = new List<string>();
        string c = Environment.GetEnvironmentVariable("STEAM_COMPAT_CLIENT_INSTALL_PATH"); if (!string.IsNullOrEmpty(c)) r.Add(c);
        string h = Lx.UnixHome;
        if (h != null) foreach (string s in new[] { "/.local/share/Steam", "/.steam/steam", "/.steam/root", "/.var/app/com.valvesoftware.Steam/.local/share/Steam", "/snap/steam/common/.local/share/Steam" }) r.Add(h + s);
        return r.Select(Lx.FromUnix).Where(d => { try { return Directory.Exists(d); } catch { return false; } }).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
    static string Target(out string why) { return Target(Roots(), out why); }
    // последний входивший (MostRecent "1", при двух — больший Timestamp); не вышло и аккаунт один — он; иначе null
    public static string Target(List<string> roots, out string why)
    {
        why = null;
        string best = null; long bestTs = -1;
        foreach (string root in roots)
        {
            string lu = Path.Combine(root, "config", "loginusers.vdf");
            if (!File.Exists(lu)) continue;
            try
            {
                var users = Parse(Read(lu)).Get("users");
                if (users == null || users.Kids == null) continue;
                foreach (var u in users.Kids)
                {
                    if (u.Kids == null) continue;
                    var mr = u.Get("MostRecent"); if (mr == null || mr.Val != "1") continue;
                    ulong id64, b = ulong.Parse(Base64);
                    if (!ulong.TryParse(u.Key, out id64) || id64 <= b) continue;
                    string f = Path.Combine(root, "userdata", (id64 - b).ToString(), "config", "localconfig.vdf");
                    if (!File.Exists(f)) continue;
                    long ts; var tsk = u.Get("Timestamp"); if (tsk == null || !long.TryParse(tsk.Val, out ts)) ts = 0;
                    if (ts > bestTs) { best = f; bestTs = ts; }
                }
            }
            catch (Exception e) { App.Log("launch write: " + lu + ": " + e.Message); }
        }
        if (best != null) return best;
        // запасной путь: во всех местах Steam один аккаунт (одна и та же папка под разными путями — по номеру аккаунта)
        var all = new Dictionary<string, string>();
        foreach (string root in roots)
        {
            string ud = Path.Combine(root, "userdata");
            try { if (Directory.Exists(ud)) foreach (string acc in Directory.GetDirectories(ud)) { string f = Path.Combine(acc, "config", "localconfig.vdf"); if (File.Exists(f) && !all.ContainsKey(Path.GetFileName(acc))) all[Path.GetFileName(acc)] = f; } }
            catch { }
        }
        if (all.Count == 1) return all.Values.First();
        why = all.Count == 0 ? "no localconfig.vdf" : "accounts " + all.Count + ", no MostRecent";
        return null;
    }

    // ---------- строка: к его параметрам — наши ----------
    // null / пусто → наша строка. Без %command% все его — аргументы игры (как понимает Steam): «наше %command% его -dataPath …».
    // WINEDLLOVERRIDES у него уже есть — cryptbase=n,b добавляем к его значению (свое cryptbase убираем). Чужой -dataPath — меняем на наш.
    // Два и больше %command% — не угадываем (null).
    public static string Merge(string cur)
    {
        cur = (cur ?? "").Trim();
        if (cur.Length == 0) return Lx.LaunchLine;
        int n = Regex.Matches(cur, "%command%").Count;
        if (n > 1) return null;
        string pre = "", post = cur;
        if (n == 1) { int i = cur.IndexOf("%command%", StringComparison.Ordinal); pre = cur.Substring(0, i).Trim(); post = cur.Substring(i + 9).Trim(); }
        var wm = Regex.Match(pre, @"(?<!\S)WINEDLLOVERRIDES=(?:""([^""]*)""|'([^']*)'|(\S*))");
        if (wm.Success)
        {
            string v = wm.Groups[1].Success ? wm.Groups[1].Value : wm.Groups[2].Success ? wm.Groups[2].Value : wm.Groups[3].Value;
            pre = pre.Substring(0, wm.Index) + "WINEDLLOVERRIDES=\"" + Dll(v) + "\"" + pre.Substring(wm.Index + wm.Length);
        }
        else pre = "WINEDLLOVERRIDES=\"cryptbase=n,b\"" + (pre.Length > 0 ? " " + pre : "");
        post = Regex.Replace(post, @"(^|\s+)-dataPath\s+(?:""[^""]*""|'[^']*'|\S+)(?=\s|$)", "", RegexOptions.IgnoreCase).Trim();
        return pre + " %command%" + (post.Length > 0 ? " " + post : "") + " -dataPath ModData/Default";
    }
    // «a,b=n;c=b» → без cryptbase + «cryptbase=n,b» в конце
    static string Dll(string v)
    {
        var parts = new List<string>();
        foreach (string e in (v ?? "").Split(';'))
        {
            string s = e.Trim(); if (s.Length == 0) continue;
            int eq = s.IndexOf('=');
            string names = eq < 0 ? s : s.Substring(0, eq), modes = eq < 0 ? null : s.Substring(eq);
            var keep = names.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0 && !x.Equals("cryptbase", StringComparison.OrdinalIgnoreCase)).ToList();
            if (keep.Count > 0) parts.Add(string.Join(",", keep) + (modes ?? ""));
        }
        parts.Add("cryptbase=n,b");
        return string.Join(";", parts);
    }

    // ---------- localconfig.vdf: LaunchOptions игры в UserLocalConfigStore / Software / Valve / Steam / apps / 1846380 ----------
    static readonly string[] AppPath = { "UserLocalConfigStore", "Software", "Valve", "Steam", "apps" };
    // новый текст файла; before — что стояло (без экранирования, null — ключа не было), after — что ставим. Не тот файл / не сливается — исключение
    public static string Put(string t, out string before, out string after)
    {
        var root = Parse(t);
        string eol = t.Contains("\r\n") ? "\r\n" : "\n";
        // до самого глубокого узла пути, что есть в файле
        Kv node = root; int depth = 0;   // depth — сколько табов у детей node (дети корня — 0)
        var chain = AppPath.Concat(new[] { Lx.AppId }).ToArray();
        while (depth < chain.Length)
        {
            var k = node.Get(chain[depth]);
            if (k == null) break;
            if (k.Kids == null) throw new FormatException("'" + chain[depth] + "' is not a block");
            node = k; depth++;
        }
        if (depth == 0) throw new FormatException("not a localconfig.vdf (no UserLocalConfigStore)");
        string ind = new string('\t', chain.Length);   // табы LaunchOptions
        if (depth == chain.Length)
        {
            var lo = node.Get("LaunchOptions");
            if (lo != null && lo.Kids != null) throw new FormatException("LaunchOptions is a block");
            if (lo != null)
            {
                string raw = t.Substring(lo.ValAt + 1, lo.ValEnd - lo.ValAt - 2);
                if (t[lo.ValAt] != '"' || Esc(Unesc(raw)) != raw) throw new FormatException("LaunchOptions escapes");   // не круглится — не трогаем
                before = Unesc(raw);
                after = Merge(before); if (after == null) throw new FormatException("several %command%");
                string nt0 = t.Substring(0, lo.ValAt) + "\"" + Esc(after) + "\"" + t.Substring(lo.ValEnd);
                Check(nt0, after); return nt0;
            }
            before = null; after = Merge(null);
            string nt1 = Insert(t, node, ind + "\"LaunchOptions\"\t\t\"" + Esc(after) + "\"" + eol);
            Check(nt1, after); return nt1;
        }
        // нет части пути (игру на этом аккаунте еще не запускали) — дописываем недостающие блоки внутрь самого глубокого
        before = null; after = Merge(null);
        var sb = new StringBuilder();
        for (int i = depth; i < chain.Length; i++) { string d = new string('\t', i); sb.Append(d).Append('"').Append(chain[i]).Append('"').Append(eol).Append(d).Append('{').Append(eol); }
        sb.Append(ind).Append("\"LaunchOptions\"\t\t\"").Append(Esc(after)).Append('"').Append(eol);
        for (int i = chain.Length - 1; i >= depth; i--) sb.Append(new string('\t', i)).Append('}').Append(eol);
        string nt2 = Insert(t, node, sb.ToString());
        Check(nt2, after); return nt2;
    }
    // вставить строки перед закрывающей } блока — с начала ее строки (Steam ставит } на своей строке; иначе — не трогаем)
    static string Insert(string t, Kv node, string lines)
    {
        if (node.Open < 0) throw new FormatException("root");
        int ls = t.LastIndexOf('\n', node.Close - 1) + 1;
        if (ls <= node.Open || t.Substring(ls, node.Close - ls).Trim().Length > 0) throw new FormatException("'}' not on its own line");
        return t.Substring(0, ls) + lines + t.Substring(ls);
    }
    // сверка нового текста: разбирается, по пути — наша строка
    static void Check(string nt, string after)
    {
        Kv n = Parse(nt);
        foreach (string k in AppPath.Concat(new[] { Lx.AppId })) { n = n.Get(k); if (n == null || n.Kids == null) throw new FormatException("check: no " + k); }
        var lo = n.Get("LaunchOptions");
        if (lo == null || lo.Val == null || Unesc(lo.Val) != after) throw new FormatException("check: LaunchOptions");
    }

    // экранирование KeyValues Steam: \" \\ \n \t \r
    public static string Unesc(string raw)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
            if (c == '\\' && i + 1 < raw.Length) { char x = raw[++i]; sb.Append(x == 'n' ? '\n' : x == 't' ? '\t' : x == 'r' ? '\r' : x); }
            else sb.Append(c);
        }
        return sb.ToString();
    }
    public static string Esc(string s) { return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\t", "\\t").Replace("\r", "\\r"); }

    // ---------- разбор текстового VDF с местами в тексте ----------
    public class Kv
    {
        public string Key, Val;     // Val — сырой (как в файле, без кавычек), Kids — у блока
        public List<Kv> Kids;
        public int ValAt, ValEnd, Open = -1, Close;   // ValAt..ValEnd — значение с кавычками; Open / Close — { и }
        public Kv Get(string k) { return Kids == null ? null : Kids.FirstOrDefault(x => string.Equals(x.Key, k, StringComparison.OrdinalIgnoreCase)); }
    }
    struct Tk { public int K; public string S; public int A, B; }   // K: 0 — конец, 1 — строка, 2 — {, 3 — }
    public static Kv Parse(string t)
    {
        var root = new Kv { Kids = new List<Kv>(), Close = t.Length };
        int i = 0; Kids(t, ref i, root, true);
        return root;
    }
    static void Kids(string t, ref int i, Kv obj, bool top)
    {
        while (true)
        {
            var k = Next(t, ref i);
            if (k.K == 0) { if (top) return; throw new FormatException("no '}' for block at " + obj.Open); }
            if (k.K == 3) { if (top) throw new FormatException("extra '}' at " + k.A); obj.Close = k.A; return; }
            if (k.K == 2) throw new FormatException("'{' without key at " + k.A);
            var kv = new Kv { Key = k.S };
            var v = Next(t, ref i);
            if (v.K == 1) { kv.Val = v.S; kv.ValAt = v.A; kv.ValEnd = v.B; }
            else if (v.K == 2) { kv.Kids = new List<Kv>(); kv.Open = v.A; Kids(t, ref i, kv, false); }
            else throw new FormatException("no value for '" + k.S + "' at " + k.A);
            int save = i; var c = Next(t, ref i);
            if (!(c.K == 1 && c.A < t.Length && t[c.A] == '[')) i = save;   // условие вида [$WIN32] после значения — пропускаем
            obj.Kids.Add(kv);
        }
    }
    static Tk Next(string t, ref int i)
    {
        while (i < t.Length)
        {
            if (char.IsWhiteSpace(t[i])) { i++; continue; }
            if (t[i] == '/' && i + 1 < t.Length && t[i + 1] == '/') { while (i < t.Length && t[i] != '\n') i++; continue; }
            break;
        }
        int a = i;
        if (i >= t.Length) return new Tk { K = 0, A = a, B = a };
        if (t[i] == '{') { i++; return new Tk { K = 2, A = a, B = i }; }
        if (t[i] == '}') { i++; return new Tk { K = 3, A = a, B = i }; }
        if (t[i] == '"')
        {
            i++;
            while (true)
            {
                if (i >= t.Length) throw new FormatException("unterminated string at " + a);
                if (t[i] == '\\' && i + 1 < t.Length) { i += 2; continue; }
                if (t[i] == '"') { i++; break; }
                i++;
            }
            return new Tk { K = 1, S = t.Substring(a + 1, i - a - 2), A = a, B = i };
        }
        while (i < t.Length && !char.IsWhiteSpace(t[i]) && t[i] != '{' && t[i] != '}' && t[i] != '"') i++;
        return new Tk { K = 1, S = t.Substring(a, i - a), A = a, B = i };
    }

    // ---------- игра запущена? (как Lx.GameRunning — там private): процесс игры или Wine ее префикса в /proc ----------
    static bool GameRunning()
    {
        try
        {
            foreach (string d in Directory.GetDirectories(@"Z:\proc"))
            {
                string n = Path.GetFileName(d); if (n.Length == 0 || !char.IsDigit(n[0])) continue;
                string cl;
                try { using (var f = new FileStream(Path.Combine(d, "cmdline"), FileMode.Open, FileAccess.Read)) using (var r = new StreamReader(f, Encoding.UTF8)) cl = r.ReadToEnd(); } catch { continue; }
                if (cl.IndexOf("NeedForSpeedUnbound", StringComparison.OrdinalIgnoreCase) >= 0 || cl.Contains("compatdata/" + Lx.AppId + "/")) return true;
            }
        }
        catch { }
        return false;
    }
}
