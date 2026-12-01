// Unbound Soundtrack — точка входа.
// Папка программы:  Unbound Soundtrack.exe, README.txt, app\ (web, frosty, encoder), data\ (настройки, песни, лог — создается сама).
// Режимы: без аргументов — окно (сервер 127.0.0.1 + окно браузера, Ui.OpenWindow); "--worker <job.json>" — тяжелая работа с игрой через Frosty
// (отдельный процесс: чистая память на каждую сборку, падение Frosty не роняет окно).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Web.Script.Serialization;

static class App
{
    public const string Version = "1.0.6";
    public const string Profile = "NeedForSpeedUnbound";
    public static string Root, AppDir, WebDir, FrostyDir, EncDir, DataDir, SongsDir, UiDir, LogPath, MusicDir;
    public static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 64 };

    [STAThread]
    static int Main(string[] args)
    {
        Root = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        AppDir = Path.Combine(Root, "app");
        WebDir = Path.Combine(AppDir, "web");
        FrostyDir = Path.Combine(AppDir, "frosty");
        EncDir = Path.Combine(AppDir, "encoder");
        DataDir = Path.Combine(Root, "data");
        SongsDir = Path.Combine(DataDir, "songs");
        UiDir = Path.Combine(DataDir, "ui");
        LogPath = Path.Combine(DataDir, "log.txt");
        MusicDir = Path.Combine(Root, "Music");            // сюда человек кладет свои песни (Music.cs)
        // VCRUNTIME140.dll нужна FrostyHash / libzstd / zlibwapi; на чистой Windows ее нет (P2-01) — своя копия в app\frosty, ищется после папки exe
        try { SetDllDirectory(FrostyDir); } catch { }
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        try
        {
            if (args.Length >= 2 && args[0] == "--worker") return RunWorker(args[1]);
            return RunUi(args);
        }
        catch (Exception e)
        {
            Log("FATAL " + e);
            if (args.Length == 0 || args[0] != "--worker")
                System.Windows.Forms.MessageBox.Show("Unbound Soundtrack could not start:\n\n" + e.Message + "\n\nDetails: data\\log.txt", "Unbound Soundtrack");
            return 1;
        }
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    static extern bool SetDllDirectory(string path);

    // настоящая версия Windows для лога: Environment.OSVersion без манифеста говорит 6.2.9200 (R1-13)
    public static string WinVersion()
    {
        try
        {
            using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
            {
                object ma = k.GetValue("CurrentMajorVersionNumber"), mi = k.GetValue("CurrentMinorVersionNumber"), b = k.GetValue("CurrentBuild"), u = k.GetValue("UBR"), d = k.GetValue("DisplayVersion");
                return ma + "." + mi + "." + b + (u != null ? "." + u : "") + (d != null ? " (" + d + ")" : "");
            }
        }
        catch { return Environment.OSVersion.Version.ToString(); }
    }

    [MethodImpl(MethodImplOptions.NoInlining)] static int RunWorker(string job) { return Worker.Run(job); }
    [MethodImpl(MethodImplOptions.NoInlining)] static int RunUi(string[] args) { return Ui.Run(args); }

    // DLL Frosty лежат в app\frosty (и SDK игры — в app\frosty\Profiles), не рядом с exe
    static Assembly Resolve(object s, ResolveEventArgs ev)
    {
        string n = new AssemblyName(ev.Name).Name;
        string[] tries = n == "EbxClasses"
            ? new[] { Path.Combine(FrostyDir, "Profiles", "NFSUnboundSDK.dll") }
            : new[] { Path.Combine(FrostyDir, n + ".dll"), Path.Combine(FrostyDir, "ThirdParty", n + ".dll"), Path.Combine(FrostyDir, "Profiles", n + ".dll") };
        // UnsafeLoadFrom, не LoadFrom: zip из интернета → Проводник ставит метку на все DLL → LoadFrom падает 0x80131515 (баг 1.0, фикс 1.0.0a)
        foreach (string p in tries) if (File.Exists(p)) return Assembly.UnsafeLoadFrom(p);
        return null;
    }

    static readonly object logLock = new object();
    public static void Log(string s)
    {
        try
        {
            lock (logLock)
            {
                Directory.CreateDirectory(DataDir);
                var fi = new FileInfo(LogPath);
                if (fi.Exists && fi.Length > 2 * 1024 * 1024) { File.Copy(LogPath, LogPath + ".old", true); File.Delete(LogPath); }
                File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [" + System.Diagnostics.Process.GetCurrentProcess().Id + "] " + s + "\r\n", Encoding.UTF8);
            }
        }
        catch { }
    }

    // bak — куда положить прошлый файл (третий аргумент File.Replace; сейчас только settings.json — Settings.Save). Не вышло с копией — пишем без нее, как раньше
    public static void WriteJson(string path, object o, string bak = null)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string tmp = path + ".tmp";
        byte[] data = new UTF8Encoding(false).GetBytes(Json.Serialize(o));
        using (var f = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None)) { f.Write(data, 0, data.Length); f.Flush(true); }   // на диск до замены: выключили свет — не остаются нули (29.11, +1 мс)
        if (bak != null && File.Exists(path)) try { File.Replace(tmp, path, bak); return; } catch (Exception e) { Log("json " + path + ": no backup (" + e.Message + ")"); }
        if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
    }
    public static T ReadJson<T>(string path) where T : class
    {
        try { return File.Exists(path) ? Json.Deserialize<T>(File.ReadAllText(path, Encoding.UTF8)) : null; }
        catch (Exception e) { Log("json " + path + ": " + e.Message); return null; }
    }
}

// ---- настройки и песни (data\settings.json) ----
class Song
{
    public string id, title = "", artist = "", file = "";
    public double dur, drop, outro, cDur = 25;
    public double bFade;         // 16.11 (Ваня): нарастание в начале «Старта гонки» — секунды от начала музыки до ручки в окне; 0 = сразу на полную; не дальше GO
    public double cFade = 3, cLevel = 1;   // 16.11 (Ваня): затухание финиша, с (было всегда 3) и громкость в точке желтой ручки — зеркально нарастанию старта
    public double bLevel = 1;    // громкость в точке ручки (0…1): 1 — от ручки уже полная; ниже — от ручки до GO дорастает до полной («нарастание более флекс»)
    public double vol = 1;       // 17.11 (Ваня): громкость всей песни 0…3 (0–300 %); 1 — как есть, звук не трогаем; выше 1 — мягкий лимитер (Limiter.cs)
    public bool lim = true;      // защита от перегруза (лимитер) выше 100 %; false — громче как есть, пики срезаются (трещит — окно предупреждает)
    public bool race = true, city = true, draft = true, cover;
    public bool low;             // приоритет в игре: false — High (по умолчанию), true — Low (играет редко: движок сначала ищет High)
    public bool? garage;         // гараж (IsGarageTrack) — своя галочка с 1.0.2; null = песня сохранена до 1.0.2 → как city (тогда «Місто» = город + гараж)
    public bool Gar() { return garage ?? city; }   // метод, не свойство: JavaScriptSerializer не пишет его в settings.json
    // 21.11 (1.0.6, Ваня: «давай В»): «Дрифт · Takeover» — IsTakeoverTrack. В игре тейковеры И дрифт кампании — один режим GameModeType_SpeedCross,
    // граф pf_music_logic берет для него пул Takeover (реверс 21.11, паспорт игры). null = песня сохранена до 1.0.6 → как race (раньше «Гонки» ставили и это поле)
    public bool? drift;
    public bool Dri() { return drift ?? race; }
    // 24.11 (Ваня: «у тейковер и дрифт свой старт… если песня включена везде — дублируется со своими настройками»): старт «Дрифт · Takeover» —
    // свой GO и нарастание (голубая метка в окне). null = как у гонки (у старых песен ничего не меняется). Песня и в гонках, и в дрифте — в мод
    // идет двойник-трек со своим куском старта (Worker, финиш и целиком — общие с основным); только в дрифте — один трек с этим стартом.
    public double? dropD, bFadeD, bLevelD;
    public double DropD() { return dropD ?? drop; }
    public double BFadeD() { return bFadeD ?? bFade; }
    public double BLevelD() { return bLevelD ?? bLevel; }
    public bool Twin() { return race && Dri(); }
    public int numD;             // номер и имя двойника (ставит сборка)
    public string trackNameD;
    public string src, asig, isig;   // песня из папки Music: путь звука относительно Music, подписи звука и картинки (размер:время)
    public long added;
    public int num;              // номер трека в игре (ставит сборка: 140, 141…)
    public string trackName;     // внутреннее имя трека в игре (ставит сборка)
}

// профиль = набор: какие треки игры где играют + какие свои песни включены и где. Сами песни — общая библиотека (songs).
class Preset
{
    public string id, name;
    // [гонки, город, low, гараж, дрифт]: low нет = High; гаража нет (сохранено до 1.0.2) = как город; дрифта нет (до 1.0.6) = как гонки
    public Dictionary<string, bool[]> choice = new Dictionary<string, bool[]>();   // слот игры -> [гонки, город, low, гараж, дрифт]
    public Dictionary<string, bool[]> songs = new Dictionary<string, bool[]>();    // id своей песни -> [гонки, город, low, гараж, дрифт]; нет в списке = выключена
}

// 1.0.6: своя песня на заставке игры (ролик перед лого, Intro.cs). Звук готовит окно (смесь + Vorbis) при «Зберегти» -> data/intro/intro.ogg.
class IntroSet
{
    public string song, title, artist;   // своя песня (название — на случай, если песню потом удалят: звук заставки уже готов)
    public string mode = "all";          // "all" — весь ролик своя песня; "asap" — только вместо A$AP (звуки логотипа до bound остаются)
    public double start, vol = 1, bound = 15.0, fade = 1.5, cross = 0.3;   // откуда в песне (с), громкость (множитель), граница (с), затухание в конце (с), переход (с)
    public double inLv = 1, outLv = 1;   // 24.11: высота ручек нарастания / затухания на волне окна (0–1; 1 — наверху), как у музыки
    public bool on = true;               // в мод (выкл — настройки остаются, ролик в игре как был)
    public bool auto = true;             // громкость «АВТО» (как A$AP в ролике) — окно пересчитывает под песню
    public long saved;                   // когда сохранено (окно — ключ кэша)
}

class Settings
{
    public bool agreed, pathsOk;   // pathsOk — человек подтвердил папки игры и Mod Manager
    public string lang;            // язык окна (14 кодов — Ui.Langs); null — первый запуск, окно спросит
    public bool musicTold;         // окно «Пісні з папки» уже показали
    public List<string> skipped = new List<string>();   // песни из Music, удаленные в программе (папка осталась) — не подтягивать снова
    public string gamePath, fmmPath;
    // рабочее состояние = активный профиль (choice + race/city у песен); при каждом сохранении копируется в профиль
    public Dictionary<string, bool[]> choice = new Dictionary<string, bool[]>();
    public List<Song> songs = new List<Song>();
    public List<Preset> presets = new List<Preset>();
    public string activePreset;
    public string lastBuild;
    public string browser;                         // в чем открывать окно: путь exe браузера, "default" — браузер по умолчанию, null — Edge (Ui.OpenWindow)
    public Dictionary<string, string> view;        // вид главного окна: sort / art / where / view (P2-07: localStorage окна каждый запуск новый — порт другой)
    public IntroSet intro;                         // 1.0.6: заставка (null — не трогаем)
    public static string IntroOgg { get { return Path.Combine(App.DataDir, "intro", "intro.ogg"); } }

    static readonly object l = new object();
    static Settings cur;
    static string P { get { return Path.Combine(App.DataDir, "settings.json"); } }
    static string Bak { get { return P + ".bak"; } }   // прошлое удачное сохранение (Save)
    static bool noBak;   // на диске битый settings.json, который не удалось отодвинуть, — первое сохранение без .bak (иначе мусор затрет хорошую копию)
    public static Settings Get()
    {
        lock (l)
        {
            if (cur == null) { cur = Read(); NoNulls(cur); }
            if (cur.choice == null) cur.choice = new Dictionary<string, bool[]>();
            if (cur.songs == null) cur.songs = new List<Song>();
            if (cur.presets == null) cur.presets = new List<Preset>();
            if (cur.skipped == null) cur.skipped = new List<string>();
            if (cur.presets.Count == 0) { var p = new Preset { id = "p1", name = "Main" }; cur.presets.Add(p); cur.activePreset = p.id; cur.Snapshot(p); }
            if (cur.Active == null) cur.activePreset = cur.presets[0].id;
            return cur;
        }
    }
    public Preset Active { get { return presets.Find(p => p.id == activePreset); } }

    // Н1 / Н4 (дебаг 29.11): settings.json битый (0 байт, нули, обрезан, мусор) или пропал посреди сохранения (убили между переименованиями File.Replace) —
    // битый в сторону (settings.json.bad-<дата>: переименованием, чтобы не попал в .bak), поднимаемся с самого свежего читаемого из .tmp / ~RF*.TMP / .bak.
    // Нет ни одного — пустые настройки, как раньше. Человеку не говорим, только лог
    static Settings Read()
    {
        string why, from = null;
        Settings s = Parse(P, out why);
        bool broken = s == null && File.Exists(P);
        if (broken)
        {
            string bad = P + ".bad-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
            for (int i = 2; File.Exists(bad) && i < 100; i++) bad = P + ".bad-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + i;   // два старта в одну секунду — прошлый .bad не мешает
            try { File.Move(P, bad); App.Log("settings: settings.json unreadable (" + why + ") - moved to " + Path.GetFileName(bad)); }
            catch (Exception e) { noBak = true; App.Log("settings: settings.json unreadable (" + why + "), not moved: " + e.Message); }
        }
        var rf = new List<string>();   // мусор File.Replace: только файлы с точным началом имени settings.json~RF
        try { rf = Directory.GetFiles(App.DataDir, "settings.json~RF*.TMP").Where(f => Path.GetFileName(f).StartsWith("settings.json~RF", StringComparison.OrdinalIgnoreCase) && f.EndsWith(".TMP", StringComparison.OrdinalIgnoreCase)).ToList(); } catch { }
        if (s == null)
        {
            var have = new[] { P + ".tmp" }.Concat(rf).Where(File.Exists).ToList();   // следы оборванного сохранения
            // .bak — только если файл был битый или сохранение оборвали; settings.json просто нет (человек удалил его сам, чтобы начать с нуля) — пустые настройки, как раньше
            if ((broken || have.Count > 0) && File.Exists(Bak)) have.Add(Bak);
            foreach (string f in have.OrderByDescending(f => File.GetLastWriteTimeUtc(f)))   // самый свежий, который читается (.tmp может быть недописан)
                if ((s = Parse(f, out why)) != null) { from = f; break; }
            if (s != null) App.Log("settings: restored from " + Path.GetFileName(from) + " (saved " + File.GetLastWriteTime(from).ToString("yyyy-MM-dd HH:mm:ss") + ")");
            else if (broken || have.Count > 0) App.Log("settings: no readable copy" + (have.Count > 0 ? " (" + string.Join(", ", have.Select(Path.GetFileName)) + ")" : "") + " - empty settings");
        }
        foreach (string f in rf) if (f != from) try { File.Delete(f); } catch { }   // тот, с которого поднялись, — уберется на следующем старте
        return s ?? new Settings();
    }
    // читается = JSON-объект хотя бы с одним полем; почему нет — в why
    static Settings Parse(string f, out string why)
    {
        why = null;
        try
        {
            if (!File.Exists(f)) { why = "no file"; return null; }
            string txt = File.ReadAllText(f, Encoding.UTF8);
            var o = App.Json.DeserializeObject(txt) as Dictionary<string, object>;
            if (o == null || o.Count == 0) { why = "empty or not an object"; return null; }
            return App.Json.Deserialize<Settings>(txt);   // не ConvertToType(o): под Wine (wine-mono, Deck) он падает на вложенных объектах — любой свой файл считался битым (29.11)
        }
        catch (Exception e) { why = e.Message; return null; }
    }
    // Н3 (дебаг 29.11): null внутри songs / choice / presets (и их choice / songs) / skipped (руками, сбой диска) — старт падал FATAL (CleanDrafts, Snapshot); вычищаем при чтении
    static void NoNulls(Settings s)
    {
        int n = (s.songs != null ? s.songs.RemoveAll(x => x == null) : 0) + (s.skipped != null ? s.skipped.RemoveAll(x => x == null) : 0)
              + (s.presets != null ? s.presets.RemoveAll(x => x == null) : 0) + NoNulls(s.choice);
        if (s.presets != null)
            foreach (var p in s.presets)
            {
                if (p.choice == null) p.choice = new Dictionary<string, bool[]>();
                if (p.songs == null) p.songs = new Dictionary<string, bool[]>();
                n += NoNulls(p.choice) + NoNulls(p.songs);
            }
        if (n > 0) App.Log("settings: removed " + n + " null entries");
    }
    static int NoNulls(Dictionary<string, bool[]> d)
    {
        if (d == null) return 0;
        var k = d.Where(x => x.Value == null).Select(x => x.Key).ToList();
        foreach (string x in k) d.Remove(x);
        return k.Count;
    }
    // Н2 (дебаг 29.11): «только чтение» (копия с диска / из бэкапа) — File.Replace падал FATAL на старте; снимаем сами. Не снялось — падает, как раньше
    static void Rw(string f)
    {
        try { var a = File.GetAttributes(f); if ((a & FileAttributes.ReadOnly) != 0) { File.SetAttributes(f, a & ~FileAttributes.ReadOnly); App.Log("settings: read-only removed: " + Path.GetFileName(f)); } }
        catch { }
    }

    // рабочее состояние -> профиль
    public void Snapshot(Preset p)
    {
        p.choice = choice.ToDictionary(k => k.Key, k => (bool[])k.Value.Clone());
        p.songs = songs.Where(s => !s.draft).ToDictionary(s => s.id, s => new[] { s.race, s.city, s.low, s.Gar(), s.Dri() });
    }
    // профиль -> рабочее состояние (песни, которых в профиле нет, — выключены, но остаются в библиотеке)
    public void Load(Preset p)
    {
        choice = p.choice.ToDictionary(k => k.Key, k => (bool[])k.Value.Clone());
        foreach (var s in songs) { bool[] f; if (p.songs.TryGetValue(s.id, out f) && f.Length >= 2) { s.race = f[0]; s.city = f[1]; s.low = f.Length > 2 && f[2]; s.garage = f.Length > 3 ? f[3] : f[1]; s.drift = f.Length > 4 ? f[4] : f[0]; } else { s.race = false; s.city = false; s.low = false; s.garage = false; s.drift = false; } }
        activePreset = p.id;
    }

    public static void Save() { lock (l) { var s = Get(); s.Snapshot(s.Active); Rw(P); Rw(Bak); App.WriteJson(P, s, noBak ? null : Bak); noBak = false; } }
    public static void Edit(Action<Settings> f) { lock (l) { f(Get()); Save(); } }
}
