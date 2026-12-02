// Unbound Soundtrack на SteamOS / Linux — программа под Proton (Wine). 24.11.2026, 1.0.6.
// Frosty Mod Manager под Proton не работает (22.11 на Deck: закрывается после выбора игры), поэтому под Wine программа делает все сама:
//   ключ шифрования — свой: data\modmanager\nfsunbound.key (человек вставляет ключ с Nexus или выбирает файл);
//   мод — в data\modmanager\Mods\NeedForSpeedUnbound\ (вместо папки Mods у FMM);
//   установка — FrostyModSupport (тот же код, что Launch в FMM), но без запуска игры → ModData\Default в папке игры;
//   ссылки Frosty под Proton 11 получаются «Wine-ссылками» (файл «имя?» + xattr user.WINEREPARSE — их понимает только такой же Wine) →
//   переделываем в настоящие ссылки Linux (ln -s, как в рабочем варианте 22.11);
//   CryptBase.dll (Frosty, снимает проверку подписи данных — без нее игра выходит с кодом 42) — в папку игры;
//   DllOverride cryptbase=native — в реестре префикса игры (pfx\user.reg) + то же в строке запуска (WINEDLLOVERRIDES).
// Строку запуска (-dataPath ModData/Default) человек один раз вставляет в Steam: окно дает «Копіювати» (localconfig.vdf пишем только читаем).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using FrostySdk.Interfaces;

static class Lx
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandleW(string n);
    [DllImport("kernel32.dll", CharSet = CharSet.Ansi, BestFitMapping = false)] static extern IntPtr GetProcAddress(IntPtr m, string n);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "wine_get_unix_file_name")] static extern IntPtr wine_get_unix_file_name(string dos);
    [DllImport("kernel32.dll")] static extern IntPtr GetProcessHeap();
    [DllImport("kernel32.dll")] static extern bool HeapFree(IntPtr h, int f, IntPtr p);
    [DllImport("ntdll.dll", EntryPoint = "wine_get_version", CallingConvention = CallingConvention.Cdecl)] static extern IntPtr wine_get_version();
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateFileW(string n, uint access, uint share, IntPtr sa, uint disp, uint flags, IntPtr t);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool DeviceIoControl(IntPtr h, uint code, IntPtr inb, int inl, byte[] outb, int outl, out int ret, IntPtr ov);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);

    public const string AppId = "1846380";   // NFS Unbound в Steam
    // строка запуска в Steam: cryptbase — DLL Frosty из папки игры (а не встроенная Wine), -dataPath — данные с модом (как у Frosty на ПК)
    public const string LaunchLine = "WINEDLLOVERRIDES=\"cryptbase=n,b\" %command% -dataPath ModData/Default";

    public static readonly bool Wine = Detect();
    static bool Detect()
    {
        try { IntPtr nt = GetModuleHandleW("ntdll.dll"); return nt != IntPtr.Zero && GetProcAddress(nt, "wine_get_version") != IntPtr.Zero; }
        catch { return false; }
    }
    public static string WineVersion() { try { return Marshal.PtrToStringAnsi(wine_get_version()); } catch { return "?"; } }

    // ---------- пути Linux <-> Wine ----------
    // Z: в Proton — корень Linux (/). Свой путь человек может ввести и как /home/deck/..., и как ~/...
    public static string FromUnix(string u)
    {
        if (string.IsNullOrEmpty(u)) return u;
        if (u == "~" || u.StartsWith("~/")) { string h = UnixHome; if (h != null) u = h + u.Substring(1); }
        return u.StartsWith("/") ? "Z:" + u.Replace('/', '\\') : u;
    }
    public static string ToUnix(string dos)
    {
        if (string.IsNullOrEmpty(dos)) return dos;
        try
        {
            IntPtr p = wine_get_unix_file_name(dos);
            if (p != IntPtr.Zero)
            {
                int n = 0; while (Marshal.ReadByte(p, n) != 0) n++;
                var b = new byte[n]; Marshal.Copy(p, b, 0, n); HeapFree(GetProcessHeap(), 0, p);
                return Encoding.UTF8.GetString(b);   // имена с кириллицей: Linux — UTF-8
            }
        }
        catch { }
        return dos.StartsWith("Z:", StringComparison.OrdinalIgnoreCase) ? dos.Substring(2).Replace('\\', '/') : null;
    }
    // домашняя папка Linux (/home/deck): Proton кладет ее в WINE_HOST_HOME, Wine — в WINEHOMEDIR (\??\Z:\home\deck)
    public static string UnixHome
    {
        get
        {
            string h = Environment.GetEnvironmentVariable("WINE_HOST_HOME");
            if (!string.IsNullOrEmpty(h) && h.StartsWith("/")) return h.TrimEnd('/');
            string w = Environment.GetEnvironmentVariable("WINEHOMEDIR");
            if (!string.IsNullOrEmpty(w)) { string u = ToUnix(w.Replace(@"\??\", "")); if (u != null) return u.TrimEnd('/'); }
            return null;
        }
    }
    public static string Home { get { string u = UnixHome; return u == null ? null : FromUnix(u); } }

    // ---------- Steam на Linux ----------
    static List<string> SteamRoots()
    {
        var r = new List<string>();
        string c = Environment.GetEnvironmentVariable("STEAM_COMPAT_CLIENT_INSTALL_PATH"); if (!string.IsNullOrEmpty(c)) r.Add(c);
        string h = UnixHome;
        if (h != null) foreach (string s in new[] { "/.local/share/Steam", "/.steam/steam", "/.steam/root", "/.var/app/com.valvesoftware.Steam/.local/share/Steam", "/snap/steam/common/.local/share/Steam" }) r.Add(h + s);
        return r.Select(FromUnix).Where(d => { try { return Directory.Exists(d); } catch { return false; } }).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
    public static List<string> SteamLibraries()
    {
        var libs = new List<string>();
        foreach (string root in SteamRoots())
        {
            libs.Add(root);
            string vdf = Path.Combine(root, "steamapps", "libraryfolders.vdf");
            try
            {
                if (File.Exists(vdf))
                    foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s*\"([^\"]+)\""))
                    { string p = m.Groups[1].Value.Replace("\\\\", "\\"); libs.Add(p.StartsWith("/") ? FromUnix(p) : p); }
            }
            catch { }
        }
        foreach (string mnt in Mounts()) { libs.Add(mnt); libs.Add(Path.Combine(mnt, "SteamLibrary")); }
        return Unique(libs.Distinct(StringComparer.OrdinalIgnoreCase).ToList());
    }
    // SD-карта и другие диски: /run/media/<пользователь>/<диск> (SteamOS), /media/<пользователь>/<диск>
    public static List<string> Mounts()
    {
        var res = new List<string>();
        foreach (string top in new[] { "/run/media", "/media", "/mnt" })
            try
            {
                string d = FromUnix(top); if (!Directory.Exists(d)) continue;
                foreach (string u in Directory.GetDirectories(d))
                {
                    if (File.Exists(Path.Combine(u, "steamapps", "libraryfolders.vdf")) || Directory.Exists(Path.Combine(u, "steamapps"))) { res.Add(u); continue; }
                    try { foreach (string disk in Directory.GetDirectories(u)) res.Add(disk); } catch { }
                }
            }
            catch { }
        return Unique(res);
    }
    // 29.11 (дубли мест в выборе папки на Deck): одна папка Linux под разными путями — ссылки ~/.steam/steam, ~/.steam/root → ~/.local/share/Steam,
    // SD-карта /run/media/<метка> → /run/media/deck/<метка>. Остается первый путь, порядок тот же. Сверяем «устройство:inode» (stat -L идет по ссылкам,
    // bind-mount тоже ловит) — одной командой Linux на весь список. Не ответил Linux за 5 с / ошибка — сверяем только по пути Linux (не ответил — больше не спрашиваем).
    static int uniqueN; static bool uniqueOff;
    static List<string> Unique(List<string> dirs)
    {
        if (!Wine || dirs.Count < 2) return dirs;
        try
        {
            var unix = dirs.Select(d => Directory.Exists(d) ? ToUnix(d) : null).ToList();   // нет папки — не сверяем, оставляем
            var ask = unix.Where(u => u != null).Distinct().ToList(); var id = new Dictionary<string, string>();
            if (ask.Count > 1 && !uniqueOff)
            {
                string outp = null, name = "unique-" + Interlocked.Increment(ref uniqueN);
                var th = new Thread(() => { try { outp = Sh(name, "for p in " + string.Join(" ", ask.Select(Q)) + "; do stat -L -c %d:%i -- \"$p\" 2>/dev/null || echo; done"); } catch (Exception e) { App.Log("same folders: " + e.Message); } }) { IsBackground = true };
                th.Start();
                if (!th.Join(5000)) { uniqueOff = true; App.Log("same folders: no answer from Linux"); }
                else if (outp != null)
                {
                    string[] ids = outp.Split('\n');
                    for (int i = 0; i < ask.Count && i < ids.Length; i++) if (ids[i].Trim().Length > 0) id[ask[i]] = ids[i].Trim();
                }
            }
            // один и тот же путь Linux — та же папка и без stat: по ссылке /run/media/<метка> Wine проходит сам, оба пути дают /run/media/deck/<метка>
            var seen = new HashSet<string>(); var res = new List<string>(); string v;
            for (int i = 0; i < dirs.Count; i++) if (unix[i] == null || seen.Add(id.TryGetValue(unix[i], out v) ? v : unix[i])) res.Add(dirs[i]);
            return res;
        }
        catch (Exception e) { App.Log("same folders: " + e.Message); return dirs; }
    }
    // префикс Proton игры: <библиотека>\steamapps\compatdata\1846380\pfx (Steam кладет его в ту же библиотеку, что и игру)
    public static string GamePrefix(string game)
    {
        try
        {
            var common = Directory.GetParent(game); var steamapps = common == null ? null : common.Parent;
            if (steamapps != null && steamapps.Name.Equals("steamapps", StringComparison.OrdinalIgnoreCase))
            {
                string p = Path.Combine(steamapps.FullName, "compatdata", AppId, "pfx");
                if (Directory.Exists(p)) return p;
            }
            foreach (string root in SteamRoots()) { string p = Path.Combine(root, "steamapps", "compatdata", AppId, "pfx"); if (Directory.Exists(p)) return p; }
        }
        catch { }
        return null;
    }

    // ---------- свой «Mod Manager»: ключ + папка модов ----------
    public static string MmDir { get { return Path.Combine(App.DataDir, "modmanager"); } }
    public static bool IsMm(string d)
    {
        if (!Wine || string.IsNullOrEmpty(d)) return false;
        try { return string.Equals(Path.GetFullPath(d).TrimEnd('\\'), Path.GetFullPath(MmDir).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase); } catch { return false; }
    }
    public static string EnsureMm()
    {
        Directory.CreateDirectory(Find.ModsDir(MmDir));
        if (!File.Exists(Find.KeyPath(MmDir))) ImportKey();
        return MmDir;
    }
    // ключ уже скачан (файл nfsunbound.key в Загрузках / на Рабочем столе / рядом с программой, или Frosty Mod Manager распакован) — берем сами
    static void ImportKey()
    {
        try
        {
            var starts = new List<string>();
            string h = Home;
            if (h != null) foreach (string s in new[] { "Downloads", "Desktop", "Documents", "Завантаження", "Загрузки", "" }) starts.Add(Path.Combine(h, s));
            starts.Add(Path.GetDirectoryName(App.Root) ?? App.Root);
            foreach (string s in starts.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase))
                foreach (string f in Files(s, 3))
                {
                    string n = Path.GetFileName(f).ToLowerInvariant();
                    if (n != "nfsunbound.key") continue;
                    byte[] k = Key(File.ReadAllBytes(f), null);
                    if (k == null) continue;
                    Directory.CreateDirectory(MmDir); File.WriteAllBytes(Find.KeyPath(MmDir), k);
                    KeyFrom = f;   // 29.11 (Ваня: «почему ключ уже стоит, я не ставил») — окно «Гра і ключ» пишет, откуда взяли
                    App.Log("key found: " + f + " (" + k.Length + " B)"); return;
                }
        }
        catch (Exception e) { App.Log("key search: " + e.Message); }
    }
    static IEnumerable<string> Files(string d, int depth)
    {
        string[] fs = new string[0], ds = new string[0];
        try { fs = Directory.GetFiles(d); ds = depth > 0 ? Directory.GetDirectories(d) : new string[0]; } catch { }
        foreach (string f in fs) yield return f;
        foreach (string s in ds)
        {
            string n = Path.GetFileName(s);
            if (n.StartsWith(".") || n.Equals("data", StringComparison.OrdinalIgnoreCase) || n.Equals("steamapps", StringComparison.OrdinalIgnoreCase)) continue;
            foreach (string f in Files(s, depth - 1)) yield return f;
        }
    }
    // ключ с Nexus: строка из 32 знаков hex (как вводят в Frosty Mod Manager) или файл nfsunbound.key (16 Б; бывает длинный — 16 416 Б)
    // 29.11 (дебаг SteamOS Н7): текстовый файл (BOM UTF-8 / UTF-16, или печатный UTF-8, в т.ч. кириллица) — только как текст: ключ из текста или «не ключ».
    // Раньше файл с BOM / UTF-16 / «Key: …» / сохраненная страница шел «двоичным ключом» → «✓», потом «Ключ не підходить»
    public static byte[] Key(byte[] file, string text)
    {
        if (file != null)
        {
            string asText = KeyFileText(file);
            if (asText != null) return KeyText(asText);
            return file.Length >= 16 ? file : null;
        }
        return KeyText(text);
    }
    // файл — текст? BOM снимаем (UTF-8, UTF-16 LE / BE), без BOM — строгий UTF-8; текст = только печатные знаки, табуляция и переносы. Иначе null (двоичный)
    static string KeyFileText(byte[] f)
    {
        Encoding e = new UTF8Encoding(false, true); int skip = 0;
        if (f.Length >= 3 && f[0] == 0xEF && f[1] == 0xBB && f[2] == 0xBF) skip = 3;
        else if (f.Length >= 2 && f[0] == 0xFF && f[1] == 0xFE) { e = new UnicodeEncoding(false, false, true); skip = 2; }
        else if (f.Length >= 2 && f[0] == 0xFE && f[1] == 0xFF) { e = new UnicodeEncoding(true, false, true); skip = 2; }
        string s; try { s = e.GetString(f, skip, f.Length - skip); } catch { return null; }
        return s.All(c => c == '\t' || c == '\n' || c == '\r' || (c >= ' ' && c != '\x7f' && (c < '\x80' || c >= '\xa0'))) ? s : null;
    }
    // ключ в тексте: весь текст — hex (как было), иначе ровно один отдельно стоящий ключ из 32 hex среди слов («Key: …», «Ключ: …», страница),
    // в т.ч. парами через пробел / «0x..,». Ни одного или два разных — не ключ (не угадываем)
    static readonly Regex Hex32 = new Regex(@"(?<![0-9A-Fa-f])[0-9A-Fa-f]{32}(?![0-9A-Fa-f])"),
        HexPairs = new Regex(@"(?<![0-9A-Za-z])(?:0[xX])?[0-9A-Fa-f]{2}(?:[\s,;:\-""'{}\[\]]+(?:0[xX])?[0-9A-Fa-f]{2}(?![0-9A-Za-z]))*(?![0-9A-Za-z])");
    static byte[] KeyText(string s)
    {
        var hx = Hex(s); if (hx != null) return hx;
        byte[] one = null;
        foreach (Match m in Hex32.Matches(s ?? "").Cast<Match>().Concat(HexPairs.Matches(s ?? "").Cast<Match>()))
        {
            var b = Hex(m.Value); if (b == null || b.Length != 16) continue;
            if (one == null) one = b; else if (!one.SequenceEqual(b)) return null;
        }
        return one;
    }
    static byte[] Hex(string s)
    {
        s = Regex.Replace(s ?? "", @"0x|[\s,;:\-""'{}\[\]]", "");
        if (s.Length < 32 || s.Length % 2 != 0 || !Regex.IsMatch(s, "^[0-9a-fA-F]+$")) return null;
        var b = new byte[s.Length / 2];
        for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(s.Substring(2 * i, 2), 16);
        return b;
    }
    public static void SaveKey(byte[] k) { Directory.CreateDirectory(MmDir); File.WriteAllBytes(Find.KeyPath(MmDir), k); KeyFrom = null; App.Log("key saved (" + k.Length + " B)"); }
    public static string KeyFrom;   // ключ нашелся сам (ImportKey) — откуда; вставил человек — null

    // диски Wine → папки Linux (кроме Z: = «/»): программа на SD-карте видит себя как D:\… — окну для показа нужен /run/media/… (29.11, песочница SteamOS п.8)
    public static Dictionary<string, string> Drives()
    {
        var r = new Dictionary<string, string>();
        try
        {
            foreach (var d in DriveInfo.GetDrives())
            {
                string l = d.Name.Substring(0, 1).ToUpperInvariant();
                if (l == "Z") continue;
                string u = ToUnix(l + @":\");
                if (!string.IsNullOrEmpty(u) && u.StartsWith("/")) r[l] = u.TrimEnd('/');
            }
        }
        catch (Exception e) { App.Log("drives: " + e.Message); }
        return r;
    }

    // ---------- папки — в файловом менеджере Linux (Dolphin), не в Проводнике Wine ----------
    public static void Open(string path)
    {
        if (File.Exists(path)) path = Path.GetDirectoryName(path);
        // winebrowser ждет file:// с путем Windows (file:///Z:/home/...) и сам переводит его в путь Linux для xdg-open (24.11: file:///home/... — «Failed to convert»)
        string url = new Uri(Path.GetFullPath(path)).AbsoluteUri;
        App.Log("open folder: " + url);
        Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "winebrowser.exe"), "\"" + url + "\"") { UseShellExecute = false, CreateNoWindow = true });
    }

    // ---------- строка запуска в Steam (только читаем localconfig.vdf: Steam пишет его сам и не при каждом изменении) ----------
    public static Dictionary<string, object> Launch()
    {
        bool found = false, set = false; string cur = null;
        try
        {
            foreach (string root in SteamRoots())
            {
                string ud = Path.Combine(root, "userdata"); if (!Directory.Exists(ud)) continue;
                foreach (string acc in Directory.GetDirectories(ud))
                {
                    string f = Path.Combine(acc, "config", "localconfig.vdf"); if (!File.Exists(f)) continue;
                    string t = File.ReadAllText(f, Encoding.UTF8);
                    foreach (Match m in Regex.Matches(t, "\"" + AppId + "\"\\s*\\{"))
                    {
                        int end = Block(t, m.Index + m.Length - 1); if (end < 0) continue;
                        var lo = Regex.Match(t.Substring(m.Index, end - m.Index), "\"LaunchOptions\"\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
                        if (!lo.Success) continue;
                        found = true; string v = lo.Groups[1].Value.Replace("\\\"", "\"").Replace("\\\\", "\\");
                        if (Regex.IsMatch(v, @"-dataPath\s+""?ModData[/\\]Default", RegexOptions.IgnoreCase) && v.Contains("%command%")) { set = true; cur = v; }
                        else if (cur == null) cur = v;
                    }
                }
            }
        }
        catch (Exception e) { App.Log("launch options: " + e.Message); }
        return new Dictionary<string, object> { { "set", set }, { "cur", found ? cur : null }, { "line", LaunchLine } };
    }
    static int Block(string t, int open)   // индекс за закрывающей } блока, открытого на t[open] == '{'
    {
        int d = 0; bool q = false;
        for (int i = open; i < t.Length; i++)
        {
            char c = t[i];
            if (q) { if (c == '\\') i++; else if (c == '"') q = false; continue; }
            if (c == '"') q = true; else if (c == '{') d++; else if (c == '}' && --d == 0) return i + 1;
        }
        return -1;
    }

    // ---------- установка мода в игру (рабочий процесс, после записи .fbmod) ----------
    // Свой логгер: Frosty пишет «Applied Mods in …» (или «Launching with previously generated data.», если ModData уже такая) — отменяем токен:
    // следующая строка Run — ThrowIfCancellationRequested (IL 0x29BB), до CryptBase и запуска игры. ModData и mods.json к этому моменту записаны.
    class ApplyLog : ILogger
    {
        readonly CancellationTokenSource cts; int lastPct = -1;
        public bool Done;
        public ApplyLog(CancellationTokenSource c) { cts = c; }
        public void Log(string t, params object[] v)
        {
            string s; try { s = v == null || v.Length == 0 ? t : string.Format(t, v); } catch { s = t; }
            if (s.StartsWith("progress:"))
            {
                double d; if (double.TryParse(s.Substring(9).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d))
                { int p = (int)d; if (p != lastPct) { lastPct = p; Worker.Say("PCT " + p); } }
                return;
            }
            App.Log("frosty apply: " + s);
            if (s.StartsWith("Applied Mods in") || s.StartsWith("Launching with previously generated data")) { Done = true; cts.Cancel(); }
            if (s.StartsWith("Launching Game")) cts.Cancel();   // сюда дойти не должны (отмена раньше) — на всякий случай
        }
        public void LogWarning(string t, params object[] v) { App.Log("frosty apply WARN " + t); }
        public void LogError(string t, params object[] v) { App.Log("frosty apply ERR " + t); }
    }

    // ---------- защита файлов игры на время установки ----------
    // 24.11 на Deck Вани: Frosty «Cleaning Up ModData» под Wine прошел по ссылкам Linux старой ModData и стер данные игры (36 ГБ).
    // Поэтому: (1) старую ModData удаляем сами средствами Linux (rm по ссылкам не ходит) — Frosty всегда строит с нуля;
    // (2) страховка: перед Frosty у каждого файла игры появляется второе имя — жесткая ссылка в скрытой папке рядом с игрой
    //     (<библиотека>\steamapps\common\.unbound-soundtrack-safety; места не занимает). Стер Frosty файл — данные живы под вторым именем,
    //     после установки возвращаем на место (SafetyOff), папку страховки убираем. chmod «только чтение» не годится: Wine показывает его как атрибут
    //     ReadOnly, и любая Windows-программа снимает его одним вызовом (проверено 24.11 на поддельной игре).
    // (3) растяжка: опись файлов игры до и после (GameFiles) — изменилось содержимое / размер — громкий стоп.
    // Метка data\protect.txt: процесс убили посреди установки — страховку разберем при следующем запуске (RecoverProtect).
    static string ProtectMark { get { return Path.Combine(App.DataDir, "protect.txt"); } }
    static string Q(string s) { return "'" + s.Replace("'", "'\\''") + "'"; }
    // Команда Linux из Wine: Process.Start(Z:\bin\sh) НЕ ждет ее — процесс Linux уходит в фон, код выхода и вывод теряются (24.11, поддельная игра:
    // «ОК» без работы, гонки). Поэтому скрипт сам пишет вывод и код выхода в файлы, а мы ждем файл с кодом.
    static string Sh(string name, string body)
    {
        string script = Path.Combine(App.DataDir, name + ".sh"), outF = Path.Combine(App.DataDir, name + ".out"), errF = Path.Combine(App.DataDir, name + ".err"), rcF = Path.Combine(App.DataDir, name + ".rc");
        foreach (string f in new[] { outF, errF, rcF, rcF + ".tmp" }) if (File.Exists(f)) File.Delete(f);
        string rcU = ToUnix(rcF);
        File.WriteAllText(script, "(\nset -e\n" + body + "\n) > " + Q(ToUnix(outF)) + " 2> " + Q(ToUnix(errF)) + "\necho $? > " + Q(rcU + ".tmp") + "\nmv -f -- " + Q(rcU + ".tmp") + " " + Q(rcU) + "\n", new UTF8Encoding(false));
        Process.Start(new ProcessStartInfo(@"Z:\bin\sh", "\"" + ToUnix(script) + "\"") { UseShellExecute = false, CreateNoWindow = true });
        var until = DateTime.Now.AddMinutes(15);
        while (!File.Exists(rcF)) { if (DateTime.Now > until) throw new UserError("applyFailed", name + ": no answer from Linux"); Thread.Sleep(100); }
        int rc; string rcs = File.ReadAllText(rcF).Trim(); if (!int.TryParse(rcs, out rc)) rc = -1;
        string outp = File.Exists(outF) ? File.ReadAllText(outF, Encoding.UTF8) : "", err = File.Exists(errF) ? File.ReadAllText(errF, Encoding.UTF8) : "";
        foreach (string f in new[] { outF, errF, rcF, script }) try { File.Delete(f); } catch { }
        if (rc != 0) { App.Log(name + ".sh exit " + rcs + ": " + err); throw new UserError("applyFailed", name + ": " + err.Trim()); }
        return outp;
    }
    static string SafetyUnix(string game)
    {
        string s = ToUnix(Path.Combine(Path.GetDirectoryName(game.TrimEnd('\\')), ".unbound-soundtrack-safety"));
        if (s == null || !s.EndsWith("/.unbound-soundtrack-safety")) throw new UserError("applyFailed", "safety path");
        return s;
    }
    static string GameUnix(string game)
    {
        string g = ToUnix(game);
        // папка игры — только настоящая папка NFS Unbound (на всякий случай: rm / chmod не должны уйти выше)
        if (g == null || g.Length < 8 || !g.StartsWith("/") || !Find.IsGame(game)) throw new UserError("applyFailed", "game path " + game);
        return g.TrimEnd('/');
    }
    // on: вторые имена всем файлам игры (ModData к этому моменту уже нет); off: чего в игре не стало — вернуть из страховки, страховку убрать.
    // Возвращает, сколько файлов пришлось вернуть (0 — Frosty ничего в игре не трогал).
    static int Protect(string game, bool on)
    {
        string g = GameUnix(game), s = SafetyUnix(game);
        if (on)
        {
            File.WriteAllText(ProtectMark, game, Encoding.UTF8);
            Sh("safety-on", "G=" + Q(g) + "; S=" + Q(s) + "\nrm -rf -- \"$S\"\nmkdir -p -- \"$S\"\ncp -al -- \"$G/.\" \"$S/\"\nrm -rf -- \"$S/ModData\"");
            App.Log("apply: safety net on (hard links of game files in " + s + ")");
            return 0;
        }
        string outp = Sh("safety-off", "G=" + Q(g) + "; S=" + Q(s) + "; export G\n[ -d \"$S\" ] || exit 0\ncd -- \"$S\"\n"
            + "find . -type f -exec sh -c 'for f; do [ -e \"$G/$f\" ] || { mkdir -p -- \"$G/${f%/*}\"; ln -- \"$f\" \"$G/$f\"; echo \"restored $f\"; }; done' sh {} +\n"
            + "cd /\nrm -rf -- \"$S\"");
        int n = outp.Split('\n').Count(l => l.StartsWith("restored "));
        try { File.Delete(ProtectMark); } catch { }
        App.Log("apply: safety net off" + (n > 0 ? " - RESTORED " + n + " game files that were deleted during the install:\n" + outp : ", game files untouched"));
        return n;
    }
    public static void RecoverProtect()
    {
        try
        {
            if (!Wine || !File.Exists(ProtectMark)) return;
            string game = File.ReadAllText(ProtectMark, Encoding.UTF8).Trim();
            App.Log("apply: last install was interrupted - checking game files from the safety net");
            if (Find.IsGame(game)) Protect(game, false); else File.Delete(ProtectMark);
        }
        catch (Exception e) { App.Log("safety net recovery: " + e.Message); }
    }
    // опись файлов игры без ModData: сколько файлов, сколько байт, самое позднее время записи (ссылок в папке игры нет — Steam их не ставит)
    static string GameFiles(string game)
    {
        long n = 0, bytes = 0, last = 0;
        var stack = new Stack<string>(); stack.Push(game);
        while (stack.Count > 0)
        {
            string d = stack.Pop();
            foreach (string f in Directory.GetFiles(d)) { var fi = new FileInfo(f); n++; bytes += fi.Length; last = Math.Max(last, fi.LastWriteTimeUtc.Ticks); }
            foreach (string s in Directory.GetDirectories(d))
                if (!(d == game && Path.GetFileName(s).Equals("ModData", StringComparison.OrdinalIgnoreCase)) && (File.GetAttributes(s) & FileAttributes.ReparsePoint) == 0) stack.Push(s);
        }
        return n + " files / " + bytes + " B / " + last;
    }
    static void RemoveModData(string game)
    {
        string md = GameUnix(game) + "/ModData/Default";
        Sh("moddata-clean", "MD=" + Q(md) + "\n[ -e \"$MD\" ] || [ -L \"$MD\" ] || exit 0\nfind \"$MD\" -type l -delete\nrm -rf -- \"$MD\"");
        if (Directory.Exists(Path.Combine(game, "ModData", "Default"))) throw new UserError("applyFailed", "old ModData not removed");
        App.Log("apply: old ModData removed (Linux rm, links not followed)");
    }

    public static Dictionary<string, object> Apply(string game, string modPath)
    {
        var res = new Dictionary<string, object>();
        string md = Path.Combine(game, "ModData", "Default");
        if (GameRunning()) throw new UserError("gameRunning");   // ModData меняется под запущенной игрой — игра упадет
        RecoverProtect();
        // 1) ModData\Default — FrostyModSupport (как Launch в Frosty Mod Manager), с нуля и при защищенных файлах игры
        Worker.Say("STEP applyMod");
        RemoveModData(game);
        string before = GameFiles(game);
        Protect(game, true);
        try { res = ApplyFrosty(game, modPath, md); }
        finally
        {
            int restored = Protect(game, false);
            // растяжка: опись файлов игры (кроме ModData) до и после — изменилась хоть одна — громко стоп (Frosty полез в игру)
            string after = GameFiles(game);
            if (after != before || restored > 0)
            {
                App.Log("apply: GAME FILES CHANGED! before " + before + ", after " + after + ", restored from safety net " + restored);
                throw new UserError("gameChanged2", before + " -> " + after + (restored > 0 ? ", restored " + restored : ""));
            }
        }
        // 3) CryptBase.dll — в папку игры (после снятия защиты: старый файл мог быть только для чтения)
        string cb = Path.Combine(App.FrostyDir, "ThirdParty", "CryptBase.dll"), cbGame = Path.Combine(game, "CryptBase.dll");
        if (!File.Exists(cbGame) || new FileInfo(cbGame).Length != new FileInfo(cb).Length || !File.ReadAllBytes(cbGame).SequenceEqual(File.ReadAllBytes(cb)))
        {
            // 01.12 (дебаг 29.11, п. 18): в игре чужой CryptBase.dll (не равен нашему) — один раз копия рядом; копию, что уже лежит, не трогаем.
            // Копия появляется после описи «до / после» (растяжка выше), в следующую установку она — обычный файл игры в описи и в страховке.
            // Через .tmp: оборвали посреди — неполной копии под этим именем нет. Копия не вышла — оригинал не перезаписываем
            string orig = cbGame + ".unbound-soundtrack-orig";
            if (File.Exists(cbGame) && !File.Exists(orig))
            {
                try
                {
                    string tmp = orig + ".tmp";
                    if (File.Exists(tmp)) { File.SetAttributes(tmp, FileAttributes.Normal); File.Delete(tmp); }
                    File.Copy(cbGame, tmp); File.Move(tmp, orig);
                }
                catch (Exception e) { App.Log("apply: CryptBase.dll original copy failed: " + e); throw new UserError("applyFailed", "CryptBase.dll copy: " + e.Message.Trim()); }
                App.Log("apply: CryptBase.dll in the game is not ours - original saved: " + orig);
            }
            else if (File.Exists(cbGame)) App.Log("apply: CryptBase.dll in the game is not ours - original copy already there, kept: " + orig);
            File.Copy(cb, cbGame, true); App.Log("apply: CryptBase.dll -> " + cbGame);
        }
        // 4) реестр префикса игры (запасной путь к WINEDLLOVERRIDES в строке запуска)
        res["reg"] = RegOverride(game);
        res["applied"] = true;
        foreach (var kv in Launch()) res["launch_" + kv.Key] = kv.Value;
        App.Log("apply: done, links " + res["links"] + ", reg " + res["reg"] + ", launch set " + res["launch_set"]);
        return res;
    }
    static Dictionary<string, object> ApplyFrosty(string game, string modPath, string md)
    {
        var res = new Dictionary<string, object>();
        var cts = new CancellationTokenSource(); var lg = new ApplyLog(cts);
        var old = Frosty.Core.App.Logger; Frosty.Core.App.Logger = lg;
        string modsDir = Path.GetDirectoryName(modPath).TrimEnd('\\') + "\\";
        // Frosty работает в потоках и перебрасывает их исключение без исходного стека — пишем в лог первые исключения с местом (для разбора)
        int seen = 0;
        EventHandler<System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs> fce = (s, e) =>
        {
            if (e.Exception is OperationCanceledException || Interlocked.Increment(ref seen) > 12) return;
            try { App.Log("apply exception: " + e.Exception.GetType().Name + ": " + e.Exception.Message + "\n" + new StackTrace(1, false)); } catch { }
        };
        AppDomain.CurrentDomain.FirstChanceException += fce;
        try
        {
            var ex = new Frosty.ModSupport.FrostyModExecutor();
            // ссылки — сразу из этого процесса (CreateSymbolicLinkW под Wine работает); иначе Frosty зовет админ-процесс через свое окно WPF — под wine-mono оно падает
            var alt = typeof(Frosty.ModSupport.FrostyModExecutor).GetField("m_useAltSymLink", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (alt == null) throw new UserError("applyFailed", "Frosty: m_useAltSymLink");
            alt.SetValue(ex, true);
            int rc = ex.Run(Frosty.Core.App.FileSystemManager, cts.Token, lg, modsDir, "Default", "", Path.GetFileName(modPath));
            App.Log("apply: Run returned " + rc + " (done " + lg.Done + ")");
            if (!lg.Done) throw new UserError("applyFailed", "Run " + rc);
        }
        catch (OperationCanceledException) { if (!lg.Done) throw new UserError("applyFailed", "cancelled"); }
        catch (UserError) { throw; }
        catch (Exception e) { App.Log("apply: Frosty failed: " + e); throw new UserError("applyFailed", e.GetType().Name + ": " + e.Message); }
        finally { Frosty.Core.App.Logger = old; AppDomain.CurrentDomain.FirstChanceException -= fce; }
        // mods.json Frosty пишет в ModData\Default\Data\ (24.11 на Deck), на всякий случай смотрим и корень
        if (!File.Exists(Path.Combine(md, "Data", "mods.json")) && !File.Exists(Path.Combine(md, "mods.json"))) throw new UserError("applyFailed", "no mods.json");
        // 2) Wine-ссылки → настоящие ссылки Linux
        Worker.Say("STEP links");
        res["links"] = FixLinks(md);
        return res;
    }

    const uint IO_REPARSE_TAG_SYMLINK = 0xA000000C, IO_REPARSE_TAG_MOUNT_POINT = 0xA0000003;
    static string LinkTarget(string path)
    {
        IntPtr h = CreateFileW(path, 0, 7, IntPtr.Zero, 3, 0x02000000 | 0x00200000, IntPtr.Zero);   // OPEN_EXISTING, BACKUP_SEMANTICS | OPEN_REPARSE_POINT
        if (h == new IntPtr(-1)) return null;
        try
        {
            var b = new byte[16384]; int n;
            if (!DeviceIoControl(h, 0x000900A8, IntPtr.Zero, 0, b, b.Length, out n, IntPtr.Zero)) return null;   // FSCTL_GET_REPARSE_POINT
            uint tag = BitConverter.ToUInt32(b, 0);
            int so = BitConverter.ToUInt16(b, 8), sl = BitConverter.ToUInt16(b, 10);
            if (tag == IO_REPARSE_TAG_SYMLINK)
            {
                bool rel = (BitConverter.ToUInt32(b, 16) & 1) != 0;
                string s = Encoding.Unicode.GetString(b, 20 + so, sl);
                return rel ? Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path), s)) : s;
            }
            if (tag == IO_REPARSE_TAG_MOUNT_POINT) return Encoding.Unicode.GetString(b, 16 + so, sl);
            return null;   // другой тип (например, ссылка Linux, которую Wine показывает по-своему) — не трогаем
        }
        finally { CloseHandle(h); }
    }
    static int FixLinks(string root)
    {
        var todo = new List<Tuple<string, string, bool>>();   // ссылка (Wine), цель (Wine), папка?
        var stack = new Stack<string>(); stack.Push(root);
        while (stack.Count > 0)
        {
            string d = stack.Pop();
            foreach (string e in Directory.GetFileSystemEntries(d))
            {
                FileAttributes a; try { a = File.GetAttributes(e); } catch { continue; }
                if ((a & FileAttributes.ReparsePoint) != 0)
                {
                    string t = LinkTarget(e);
                    if (t != null) todo.Add(Tuple.Create(e, t.StartsWith(@"\??\") ? t.Substring(4) : t, (a & FileAttributes.Directory) != 0));
                }
                else if ((a & FileAttributes.Directory) != 0) stack.Push(e);
            }
        }
        if (todo.Count == 0) return 0;
        // все — средствами Linux: Wine-ссылка лежит на диске как «имя?» (пустая папка / пустой файл + xattr) — rm ее, потом ln -s.
        // На месте ссылки настоящий файл или папка (не ссылка) — ln упадет, set -e остановит: ничего не перезаписываем.
        var sh = new StringBuilder();
        string mdU = ToUnix(root); if (mdU != null) mdU = mdU.TrimEnd('/');   // только внутри ModData\Default
        foreach (var x in todo)
        {
            // путь ссылки — от родительской папки: для самой Wine-ссылки wine_get_unix_file_name уходит по ней в цель (24.11, поддельная игра)
            string par = ToUnix(Path.GetDirectoryName(x.Item1)), link = par == null ? null : par.TrimEnd('/') + "/" + Path.GetFileName(x.Item1), target = ToUnix(x.Item2);
            if (link == null || target == null || mdU == null || !link.StartsWith(mdU + "/")) throw new UserError("applyFailed", "path " + x.Item1);
            sh.Append("l=").Append(Q(link)).Append("; rm -rf -- \"$l?\"; if [ -L \"$l\" ]; then rm -f -- \"$l\"; fi; ln -s -- ").Append(Q(target)).Append(" \"$l\"\n");
        }
        Sh("links", sh.ToString());
        int bad = todo.Count(x => !(x.Item3 ? Directory.Exists(x.Item1) : File.Exists(x.Item1)));
        App.Log("apply: links " + todo.Count + " -> Linux symlinks" + (bad > 0 ? ", NOT FOUND after: " + bad : ""));
        if (bad > 0) throw new UserError("applyFailed", "links " + bad + "/" + todo.Count);
        return todo.Count;
    }

    // DllOverride cryptbase для игры (pfx\user.reg). Пишем, только когда игра не запущена: wineserver при выходе перезапишет файл своим.
    static string RegOverride(string game)
    {
        try
        {
            string pfx = GamePrefix(game); if (pfx == null) return "noPrefix";   // игру на этом Deck еще не запускали — хватит строки запуска
            string reg = Path.Combine(pfx, "user.reg"); if (!File.Exists(reg)) return "noPrefix";
            if (GameRunning()) return "running";
            var enc = Encoding.GetEncoding(28591);   // user.reg — байты как есть
            string t = File.ReadAllText(reg, enc);
            const string head = "[Software\\\\Wine\\\\AppDefaults\\\\NeedForSpeedUnbound.exe\\\\DllOverrides]";
            int i = t.IndexOf(head, StringComparison.OrdinalIgnoreCase);
            if (i >= 0)
            {
                int next = t.IndexOf("\n[", i + head.Length); string sec = next < 0 ? t.Substring(i) : t.Substring(i, next - i);
                if (Regex.IsMatch(sec, "\"cryptbase\"=\"native", RegexOptions.IgnoreCase)) return "ok";
                int eol = t.IndexOf('\n', i); if (eol < 0) return "error";
                int ins = eol + 1; if (t.Substring(ins).StartsWith("#time=")) { int e2 = t.IndexOf('\n', ins); ins = e2 < 0 ? t.Length : e2 + 1; }
                sec = null; t = t.Substring(0, ins) + "\"cryptbase\"=\"native,builtin\"\n" + t.Substring(ins);
            }
            else
                t = t.TrimEnd('\n') + "\n\n" + head + " " + (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds + "\n\"cryptbase\"=\"native,builtin\"\n";
            string bak = reg + ".before-unbound-soundtrack"; if (!File.Exists(bak)) File.Copy(reg, bak);
            File.WriteAllText(reg + ".tmp", t, enc); File.Copy(reg + ".tmp", reg, true); File.Delete(reg + ".tmp");
            App.Log("apply: cryptbase override -> " + reg);
            return "set";
        }
        catch (Exception e) { App.Log("user.reg: " + e.Message); return "error"; }
    }
    // игра запущена? Процессы Linux видно через /proc (Z:\proc) — ищем процесс игры или Wine ее префикса
    static bool GameRunning()
    {
        try
        {
            foreach (string d in Directory.GetDirectories(@"Z:\proc"))
            {
                string n = Path.GetFileName(d); if (n.Length == 0 || !char.IsDigit(n[0])) continue;
                string cl;
                try { using (var f = new FileStream(Path.Combine(d, "cmdline"), FileMode.Open, FileAccess.Read)) using (var r = new StreamReader(f, Encoding.UTF8)) cl = r.ReadToEnd(); } catch { continue; }
                if (cl.IndexOf("NeedForSpeedUnbound", StringComparison.OrdinalIgnoreCase) >= 0 || cl.Contains("compatdata/" + AppId + "/")) return true;
            }
        }
        catch { }
        return false;
    }
    // окно программы еще открыто? (29.11, дебаг SteamOS Н12) На SteamOS окно открывает лаунчер steamos/start.sh (программа — с --no-window) браузером со своим
    // профилем «…unbound-soundtrack-window…»; признак тот же, что у лаунчера: --profile <папка> / --user-data-dir=<папка>. Пока висит окно Firefox
    // «Покинуть страницу?», страница молчит — без этой проверки через 3 мин тишины программа выходила при открытом окне.
    // Процессы — через /proc, как GameRunning (команда Linux не нужна; сравниваем аргументы, поэтому строка pgrep лаунчера не в счет). Не Wine / ошибка / дольше 5 с — false.
    public static bool WindowAlive()
    {
        if (!Wine) return false;
        bool alive = false;
        var th = new Thread(() =>
        {
            try
            {
                foreach (string d in Directory.GetDirectories(@"Z:\proc"))
                {
                    string n = Path.GetFileName(d); if (n.Length == 0 || !char.IsDigit(n[0])) continue;
                    string cl;
                    try { using (var f = new FileStream(Path.Combine(d, "cmdline"), FileMode.Open, FileAccess.Read)) using (var r = new StreamReader(f, Encoding.UTF8)) cl = r.ReadToEnd(); } catch { continue; }
                    if (WindowArgs(cl.Split('\0'))) { alive = true; return; }
                }
            }
            catch { }
        }) { IsBackground = true };
        th.Start();
        return th.Join(5000) && alive;
    }
    static bool WindowArgs(string[] a)
    {
        const string mark = "unbound-soundtrack-window";
        for (int i = 0; i < a.Length; i++)
            if ((a[i] == "--profile" && i + 1 < a.Length && a[i + 1].Contains(mark)) || ((a[i].StartsWith("--profile=") || a[i].StartsWith("--user-data-dir=")) && a[i].Contains(mark))) return true;
        return false;
    }
}
