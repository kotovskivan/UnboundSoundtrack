// Рабочий процесс: "Unbound Soundtrack.exe --worker job.json". Пишет в stdout строки для окна:
//   STEP <ключ> [текст]   — шаг (ключ переводится в окне)
//   PCT <0..100>          — прогресс шага
//   ERR <ключ> [текст]    — ошибка, понятная человеку
//   OK <json>             — готово
// Задачи: extract — список треков, обложки и фоны из игры игрока (в zip нет файлов EA); build — собрать мод.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using FrostySdk;
using FrostySdk.Ebx;
using FrostySdk.IO;
using FrostySdk.Interfaces;
using FrostySdk.Managers;
using FrostySdk.Managers.Entries;
using FrostySdk.Resources;

class WLog : ILogger
{
    int lastPct = -1;
    public void Log(string t, params object[] v)
    {
        string s = Fmt(t, v);
        if (s.StartsWith("progress:"))
        {
            double d; if (double.TryParse(s.Substring(9).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d))
            { int p = (int)d; if (p != lastPct) { lastPct = p; Worker.Say("PCT " + p); } }
            return;
        }
        App.Log("frosty: " + s);
    }
    public void LogWarning(string t, params object[] v) { App.Log("frosty WARN " + Fmt(t, v)); }
    public void LogError(string t, params object[] v) { App.Log("frosty ERR " + Fmt(t, v)); }
    static string Fmt(string t, object[] v) { try { return v == null || v.Length == 0 ? t : string.Format(t, v); } catch { return t; } }
}

static class Worker
{
    const string BANK = "audio/music/event/exc_music_event_02", BANK1 = "audio/music/event/exc_music_event_01";
    const string LOGIC = "audio/music/logic/pf_music_logic";
    const string CONTROL = "audio/music/logic/exc_music_control";   // звуковой граф музыки: список банков в WaveSwitcherNodeData
    // 1.0.6 (22.11, TEST_PRELOAD в игре — «попадают почти все треки, даже тейковер дневной»): метка перезапуска куска B после пропуска катсцены.
    // Гонка — 17,0 (как у игры: перезапуск на «3-2-1»); песня только в «Дрифт · Takeover» — 20,2 (= 17,0 + 3,2: там отсчета нет, перезапуск на «поехал»).
    // С предзагрузкой (24.11) голос звучит на B_LEAD позже — метка на B_LEAD дальше (18,0 / 21,2), у строк игры тоже (17 -> 18): дроп после пропуска как раньше.
    // 24.11: кусок D стал длиннее до дропа (Audio.D_INTRO 21,0 вместо 20,45) — метка дрифта на столько же дальше (20,2 -> 20,75, с Lead 21,75):
    // после пропуска дроп там же, где был; меняется только старт без пропуска.
    const float MARK_RACE = 17.0f, MARK_DRIFT = 20.2f + (float)(Audio.D_INTRO - Audio.B_INTRO), MARK_GAME = 17.0f;
    static float Lead { get { return preloadOk ? (float)Audio.B_LEAD : 0f; } }
    // ГОНКИ — заезды, митапы (и онлайн-зоны Trial Escalation); МІСТО — свободная езда; ГАРАЖ — гараж (своя галочка с 1.0.2, вопрос Low Rider в Steam 13.11:
    // «чтоб какие-то песни играли только в гараже»). История: в 1.0.0a гараж был в RACE (в гараже играли «Гонки», отзыв 12.11), в 1.0.1 — в «Місто».
    // ДРИФТ · TAKEOVER (1.0.6, 21.11): IsTakeoverTrack отдельно — игра берет его пул для GameModeType_SpeedCross, а это тейковеры И дрифт кампании
    // (реверс 21.11: граф pf_music_logic [159]/[185] + все 1142 ассета режимов, igry/nfs-unbound/rezhimy-zaezdov.tsv). До 1.0.6 поле было в RACE.
    static readonly string[] RACE = { "IsMeetupTrack", "IsEventTrack", "IsTrialEscalationTrack" };
    static readonly string[] DRIFT = { "IsTakeoverTrack" };
    static readonly string[] CITY = { "IsFreedriveTrack" };
    static readonly string[] GARAGE = { "IsGarageTrack" };
    const string FREE = "IsFreedriveTrack";   // только для extract (tracks.json, справочно)
    // фоны окна: имя в игре -> файл
    static readonly string[][] BG = {
        new[] { "ui/textures/fullscreenbackgrounds/safehouses/exc_safehouse_garage_01", "photo.jpg", "1920" },
        new[] { "ui/textures/fullscreenbackgrounds/t_lightleak_01_bg", "leak.jpg", "1920" },
        new[] { "ui/textures/fullscreenbackgrounds/unbound/t_background_unbound_cmn_logo1", "logo.png", "0" },
        new[] { "ui/textures/fullscreenbackgrounds/t_halftone_01_bg", "halftone.png", "0" },
        new[] { "ui/textures/fullscreenbackgrounds/t_paintgrunge_bg", "grunge.png", "0" },
        new[] { "ui/textures/generic/dialog/dialog_dotoverlay", "dots.png", "0" },
        new[] { "ui/textures/generic/dialog/dialog_noiseoverlay", "noise.png", "2048" } };

    static AssetManager am;
    static Dictionary<string, object> job;

    public static void Say(string s) { Console.WriteLine(s); Console.Out.Flush(); App.Log("worker> " + s); }
    // прогресс по песням (счетчик + полоса в окне) — только окну, без log.txt (иначе +сотни строк на сборку)
    static void Tell(string step, int done, int all, bool log = false) { if (log) App.Log("worker> STEP " + step); Console.WriteLine("STEP " + step); Console.WriteLine("PCT " + (100 * done / Math.Max(1, all))); Console.Out.Flush(); }

    public static int Run(string jobPath)
    {
        try { Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true }); } catch { }
        try
        {
            job = App.Json.Deserialize<Dictionary<string, object>>(File.ReadAllText(jobPath, Encoding.UTF8));
            string task = (string)job["task"];
            var mx = new System.Threading.Mutex(false, MutexName);
            bool got; try { got = mx.WaitOne(0); } catch (System.Threading.AbandonedMutexException) { got = true; }   // прошлый упал — мьютекс наш
            if (!got) { mx.Dispose(); throw new UserError("busyOld"); }
            busyMutex = mx;
            object par; if (job.TryGetValue("parent", out par) && par != null) WatchParent(Convert.ToInt32(par));
            App.Log("worker start: " + task);
            if (task == "extract") Extract();
            else if (task == "build") Build();
            else if (task == "apply")   // SteamOS / Linux: только поставить уже собранный мод в игру (после обновления игры / проверка), Linux.cs
            {
                Load(); Frosty.Core.Config.Load(Path.Combine(App.FrostyDir, "config.json")); Frosty.Core.App.SelectedProfile = App.Profile;
                Say("OK " + App.Json.Serialize(Lx.Apply((string)job["game"], (string)job["out"])));
            }
            else if (task == "bc7test")   // проверка декодера: raw BC7 -> png (сверка с Pillow)
                foreach (string f in Directory.GetFiles((string)job["dir"], "*.raw"))
                {
                    var m = App.Json.Deserialize<Dictionary<string, object>>(File.ReadAllText(Path.ChangeExtension(f, ".json")));
                    if (!((string)m["format"]).StartsWith("BC7")) continue;
                    int w = Convert.ToInt32(m["w"]), h = Convert.ToInt32(m["h"]);
                    Img.Save(Bc7.Decode(File.ReadAllBytes(f), w, h), w, h, Path.Combine((string)job["out"], Path.GetFileNameWithoutExtension(f) + ".png"), 0, true);
                }
            else throw new Exception("unknown task " + task);
            return 0;
        }
        catch (UserError e) { App.Log("worker user error: " + e); Say("ERR " + e.Key + (e.Arg != null ? " " + e.Arg.Replace("\n", " ") : "")); return 2; }
        catch (Exception e)
        {
            App.Log("worker crash: " + e);
            // P2-01: нет Visual C++ (FrostyHash.dll / libzstd / zlibwapi не грузятся; Oodle игры не загрузился — Frosty падает NullReference
            // в DecompressOodle) — окно предложит установщик из app\vcredist
            for (var x = e; x != null; x = x.InnerException)
                if ((x is FileNotFoundException && x.Message.Contains("FrostyHash") && File.Exists(Path.Combine(App.FrostyDir, "FrostyHash.dll")))
                    || (x is DllNotFoundException && (x.Message.Contains("zstd") || x.Message.Contains("zlib")))
                    || (x is NullReferenceException && (x.StackTrace ?? "").Contains("Oodle")))
                { Say("ERR vcMissing " + x.GetType().Name); return 1; }
            Say("ERR crash " + e.GetType().Name + ": " + e.Message.Replace("\n", " ")); return 1;
        }
        finally { if (busyMutex != null) try { busyMutex.ReleaseMutex(); } catch { } }
    }

    // Ваня 13.11: «вышел из программы — все останавливается». Программа закрылась / ее убили — выходим и мы (и гасим кодировщик Tool.exe).
    // Мод в Mods при этом цел: новый подменяет старый одним шагом в самом конце (Build, .part)
    static void WatchParent(int pid)
    {
        System.Diagnostics.Process parent;
        try { parent = System.Diagnostics.Process.GetProcessById(pid); } catch { App.Log("worker: program already closed - stopping"); Environment.Exit(3); return; }
        new System.Threading.Thread(() =>
        {
            try { parent.WaitForExit(); } catch { return; }
            App.Log("worker: program closed - stopping");
            try { var c = Audio.Current; if (c != null && !c.HasExited) c.Kill(); } catch { }
            Environment.Exit(3);
        }) { IsBackground = true }.Start();
    }

    // P2-05: рабочий процесс от прошлого запуска еще жив (не успел выйти / упала программа) — новая программа не должна запускать второй поверх (A.sek.tmp занят)
    public static string MutexName { get { return "UnboundSoundtrack-worker-" + (App.Root.ToLowerInvariant().GetHashCode() & 0x7fffffff); } }
    static System.Threading.Mutex busyMutex;

    // ---------- загрузка игры через Frosty ----------
    static void Load()
    {
        string game = (string)job["game"], fmm = (string)job["fmm"];
        if (!Find.IsGame(game)) throw new UserError("noGame");
        if (!Find.IsFmm(fmm)) throw new UserError("noFmm");
        string keyPath = Find.KeyPath(fmm);
        if (!File.Exists(keyPath)) throw new UserError("noKey", fmm);
        Directory.SetCurrentDirectory(App.FrostyDir);
        string caches = Path.Combine(App.FrostyDir, "Caches"); Directory.CreateDirectory(caches);
        string myCache = Path.Combine(caches, "nfsunbound.cache"), fmmCache = Path.Combine(fmm, "Caches", "nfsunbound.cache");
        bool fresh = false;
        if (!File.Exists(myCache) && File.Exists(fmmCache))
        {
            Say("STEP copyCache");
            try { File.Copy(fmmCache, myCache + ".tmp", true); File.Move(myCache + ".tmp", myCache); } catch (Exception e) { App.Log("copy cache: " + e.Message); }
        }
        if (!File.Exists(myCache)) fresh = true;
        Say(fresh ? "STEP firstLoad" : "STEP loadGame");

        File.WriteAllText(Path.Combine(App.FrostyDir, "config.json"),
            App.Json.Serialize(new Dictionary<string, object> {
                { "Games", new Dictionary<string, object> { { App.Profile, new Dictionary<string, object> { { "GamePath", game }, { "Options", new Dictionary<string, object>() }, { "Packs", new Dictionary<string, object>() } } } } },
                { "GlobalOptions", new Dictionary<string, object>() } }), new UTF8Encoding(false));

        var lg = new WLog();
        ProfilesLibrary.Initialize(new List<Profile>());
        if (!ProfilesLibrary.SelectProfile(App.Profile)) throw new Exception("profile " + App.Profile + " not selected");
        // 17.11 баг-репорт Nexus (CryptographicException в LoadInitfs): файл ключа бывает длинный (16 416 Б = Key1 16 + Key2 16 + Key3 16384, как ключ Heat).
        // Frosty Mod Manager берет Key1 = первые 16 байт (SplashWindow.Window_Loaded), мы отдавали в AES весь файл. Теперь как Frosty; 16 Б — один ключ на все три, как было
        byte[] raw = File.ReadAllBytes(keyPath);
        if (raw.Length < 16) throw new UserError("badKey", keyPath);   // 24.11 песочница 1.0.6: файл 5 Б показывал «Frosty не налаштований»
        byte[] key = raw.Take(16).ToArray();
        KeyManager.Instance.AddKey("Key1", key);
        if (raw.Length >= 32 + 0x4000) { KeyManager.Instance.AddKey("Key2", raw.Skip(16).Take(16).ToArray()); KeyManager.Instance.AddKey("Key3", raw.Skip(32).Take(0x4000).ToArray()); }
        else { KeyManager.Instance.AddKey("Key2", key); KeyManager.Instance.AddKey("Key3", key); }
        TypeLibrary.Initialize();
        var fs = new FileSystemManager(game.TrimEnd('\\') + "\\");
        foreach (FileSystemSource s in ProfilesLibrary.Sources) fs.AddSource(s.Path, s.SubDirs);
        // 29.11 (песочница-2 п.4): ключ нужной длины, но не тот (битая закачка, ключ другой игры) — Frosty бросал CryptographicException «Padding is invalid…»,
        // окно показывало «Неочікувана помилка» по-английски. Теперь — свое окно «Ключ не підходить» (index.html, keyWrong) с путем к файлу
        try { fs.Initialize(key); }
        catch (System.Security.Cryptography.CryptographicException e) { App.Log("key does not fit: " + e.Message); throw new UserError("keyWrong", keyPath); }
        var rm = new ResourceManager(fs); rm.SetLogger(lg); rm.Initialize();
        am = new AssetManager(fs, rm); am.SetLogger(lg);
        am.Initialize(false, null);
        Frosty.Core.App.FileSystemManager = fs; Frosty.Core.App.ResourceManager = rm; Frosty.Core.App.AssetManager = am;
        Frosty.Core.App.Logger = new Lg();
        App.Log("game loaded: ebx " + am.GetEbxCount());
        if (am.GetEbxEntry(LOGIC) == null || am.GetResEntry(BANK) == null) throw new UserError("gameChanged", "no " + LOGIC);
    }

    // ---------- extract ----------
    static void Extract()
    {
        Load();
        Say("STEP readTracks");
        EbxAsset logic = am.GetEbx(am.GetEbxEntry(LOGIC));
        var list = TrackList(logic);
        var tracks = new List<object>();
        var arts = new List<Tuple<string, string>>();
        foreach (object t in list)
        {
            if (!Str(t, "TitleId").StartsWith("ID_MUSICTRACK_")) continue;   // сюжетные и титры не трогаем
            string slot = Str(t, "TrackEnumName");
            string art = ArtName(t);
            tracks.Add(new Dictionary<string, object> {
                { "slot", slot }, { "num", Convert.ToInt32(t.GetType().GetProperty("TrackEnumInt").GetValue(t)) },
                { "race", RACE.Select(f => EnumVal(t, f)).ToArray() }, { "free", EnumVal(t, FREE) }, { "art", art } });
            if (art != null) arts.Add(Tuple.Create(slot, art));
        }
        string ui = App.UiDir; Directory.CreateDirectory(Path.Combine(ui, "covers")); Directory.CreateDirectory(Path.Combine(ui, "bg"));
        Say("STEP covers");
        int i = 0;
        foreach (var a in arts)
        {
            Say("PCT " + (100 * i++ / Math.Max(1, arts.Count)));
            try { SaveTexture(a.Item2, Path.Combine(ui, "covers", a.Item1 + ".jpg"), 0, false); }
            catch (Exception e) { App.Log("cover " + a.Item1 + ": " + e.Message); }
        }
        Say("STEP backgrounds");
        i = 0;
        foreach (var b in BG)
        {
            Say("PCT " + (100 * i++ / BG.Length));
            try { SaveTexture(b[0], Path.Combine(ui, "bg", b[1]), int.Parse(b[2]), b[1].EndsWith(".png")); }
            catch (Exception e) { App.Log("background " + b[0] + ": " + e.Message); }
        }
        // 1.0.6: ролик заставки — окну (видео: прослушка «как в игре»; звук отдельно: звуки логотипа в режиме «только вместо A$AP»)
        Say("STEP intro");
        try
        {
            EbxAsset ia; byte[] hv = IntroWebm(out ia);
            long[] stt = Intro.SelfTest(hv);
            if (stt[1] > 2) throw new Exception("vorbis times differ by " + stt[1] + " ms");
            string idir = Path.Combine(ui, "intro"); Directory.CreateDirectory(idir);
            File.WriteAllBytes(Path.Combine(idir, "hype-audio.webm"), Intro.AudioOnly(hv));
            File.WriteAllBytes(Path.Combine(idir, "hype.webm"), hv);
            App.Log("intro: game video " + hv.Length + " B, sound blocks " + stt[0] + " (times within " + stt[1] + " ms)");
        }
        catch (Exception e) { App.Log("WARNING intro: " + e.Message); }
        App.WriteJson(Path.Combine(ui, "tracks.json"), new Dictionary<string, object> {
            { "fingerprint", (string)job["fingerprint"] }, { "app", App.Version }, { "tracks", tracks }, { "when", DateTime.Now.ToString("s") } });
        Say("OK {\"tracks\":" + tracks.Count + "}");
    }

    static void SaveTexture(string ebxName, string path, int maxW, bool alpha)
    {
        EbxAssetEntry e = am.GetEbxEntry(ebxName);
        if (e == null) throw new Exception("missing " + ebxName);
        dynamic root = am.GetEbx(e).RootObject;
        ResAssetEntry re = am.GetResEntry((ulong)root.Resource);
        Texture t = am.GetResAs<Texture>(re);
        string fmt = t.PixelFormat.ToString();
        if (!fmt.StartsWith("BC7")) throw new Exception("format " + fmt);
        byte[] data; using (var ms = new MemoryStream()) { t.Data.Position = 0; t.Data.CopyTo(ms); data = ms.ToArray(); }
        int w = t.Width, h = t.Height;
        int mip0 = ((w + 3) / 4) * ((h + 3) / 4) * 16;
        if (data.Length < mip0) throw new Exception("not enough data " + data.Length + " < " + mip0);
        Img.Save(Bc7.Decode(data, w, h), w, h, path, maxW, alpha);
    }

    // ---------- build ----------
    static void Build()
    {
        var songs = ((ArrayList)job["songs"]).Cast<Dictionary<string, object>>().Select(d => App.Json.ConvertToType<Song>(d)).ToList();
        var choiceRaw = (Dictionary<string, object>)job["choice"];
        var choice = choiceRaw.ToDictionary(k => k.Key, k => ((ArrayList)k.Value).Cast<object>().Select(Convert.ToBoolean).ToArray());
        string outPath = (string)job["out"];

        // 1) звук своих песен
        var encDirs = new List<string>();
        int n = 0;
        foreach (var s in songs)
        {
            n++;
            Tell("encode " + n + "/" + songs.Count + " · " + Clean(s.title), n - 1, songs.Count);   // у песни из кэша окно иначе ничего не видит
            encDirs.Add(Audio.Prepare(s, piece => Say("STEP encode " + n + "/" + songs.Count + " · " + Clean(s.title) + " · " + piece)));
        }

        // 2) игра
        Load();
        if (songs.Count > 0) AddBanks(songs, encDirs, GiveAway(choice));

        // 3) логика: галочки треков игры + свои треки с обложками
        Say("STEP logic");
        EbxAsset logic = am.GetEbx(am.GetEbxEntry(LOGIC));
        var list = TrackList(logic);
        int nr = 0, nf = 0, ng = 0, nd = 0;
        foreach (object t in list)
        {
            if (!Str(t, "TitleId").StartsWith("ID_MUSICTRACK_")) continue;
            bool[] c; if (!choice.TryGetValue(Str(t, "TrackEnumName"), out c) || c.Length < 2) c = new[] { true, true };
            bool g = c.Length > 3 ? c[3] : c[1];   // [гонки, город, low, гараж, дрифт]; гаража нет (до 1.0.2) — как город
            bool d = c.Length > 4 ? c[4] : c[0];   // дрифта нет (до 1.0.6) — как гонки (раньше «Гонки» ставили и IsTakeoverTrack)
            // включено = High (все включенные треки и свои песни на равных), выключено = Never.
            // Раньше было «как в игре, Never -> Low»: тест Вани — из Siri (Low) и Palace (High) в игре звучал только Palace.
            int pv = c.Length > 2 && c[2] ? 1 : 2;   // приоритет: 2 High (по умолчанию) / 1 Low — Ваня 12.11 (Mid в игре нет: 0 Never, 1 Low, 2 High)
            foreach (string f in RACE) SetEnumInt(t, f, c[0] ? pv : 0);
            foreach (string f in CITY) SetEnumInt(t, f, c[1] ? pv : 0);
            foreach (string f in GARAGE) SetEnumInt(t, f, g ? pv : 0);
            foreach (string f in DRIFT) SetEnumInt(t, f, d ? pv : 0);
            // у 38 из 72 треков игры IsDirectlySelectable = False (Siri среди них). Тест Вани: из Siri + Palace звучал только Palace (True).
            // Мод перебивает игру: включенный трек — «выбираемый».
            if (c[0] || c[1] || g || d) t.GetType().GetProperty("IsDirectlySelectable").SetValue(t, true);
            if (c[0]) nr++; if (c[1]) nf++; if (g) ng++; if (d) nd++;
        }
        for (int i = 0; i < songs.Count; i++)
        {
            var s = songs[i];
            Tell("cover " + (i + 1) + "/" + songs.Count + " · " + Clean(s.title), i, songs.Count, true);   // в лог — как раньше: видно, на какой обложке упало
            string gt = Game(Music.Cut(Clean(s.title), Music.MaxTitle));   // песни, сохраненные до лимита (13.11), тоже не длиннее
            object nt = AppendTrack(list, "Siri", s.trackName, s.num, gt != "" ? gt : "Track " + s.num, Game(Music.Cut(Clean(s.artist), Music.MaxArtist)));
            int sv = s.low ? 1 : 2;
            foreach (string f in RACE) SetEnumInt(nt, f, s.race ? sv : 0);
            foreach (string f in CITY) SetEnumInt(nt, f, s.city ? sv : 0);
            foreach (string f in GARAGE) SetEnumInt(nt, f, s.Gar() ? sv : 0);
            bool hasTwin = s.numD > 0;   // двойник собран (места в банках хватило)
            foreach (string f in DRIFT) SetEnumInt(nt, f, s.Dri() && !hasTwin ? sv : 0);   // песня и в гонках, и в дрифте — дрифт у двойника
            if (s.race) nr++; if (s.city) nf++; if (s.Gar()) ng++; if (s.Dri()) nd++;
            var art = Cover("ui/textures/albumart/t_albumart_oki", "ui/textures/albumart/t_albumart_" + s.trackName.ToLowerInvariant(), CoverPixels(s));
            nt.GetType().GetProperty("AlbumArt").SetValue(nt, new PointerRef(new EbxImportReference { FileGuid = art.Item1, ClassGuid = art.Item2 }));
            logic.AddDependency(art.Item1);
            if (hasTwin)   // 24.11 двойник «Дрифт · Takeover»: сразу за основным (порядок = номера = строки банка), та же обложка, только IsTakeoverTrack
            {
                object dt = AppendTrack(list, "Siri", s.trackNameD, s.numD, gt != "" ? gt : "Track " + s.num, Game(Music.Cut(Clean(s.artist), Music.MaxArtist)));
                foreach (string f in RACE.Concat(CITY).Concat(GARAGE)) SetEnumInt(dt, f, 0);
                foreach (string f in DRIFT) SetEnumInt(dt, f, sv);
                dt.GetType().GetProperty("AlbumArt").SetValue(dt, new PointerRef(new EbxImportReference { FileGuid = art.Item1, ClassGuid = art.Item2 }));
            }
        }
        // правила повтора движка (MinTracksBetween=5, HighSuitabilityMinTracksBetween=20) рассчитаны на 72 трека.
        // Тест Вани: из 2 включенных (Siri + Palace) везде играл один Palace. Подгоняем под свой плейлист: не больше N-1.
        int nOn = new[] { nr, nf, ng, nd }.Where(x => x > 0).DefaultIfEmpty(int.MaxValue).Min();   // самый короткий плейлист из четырех
        if (nOn != int.MaxValue)
            foreach (object o in logic.Objects)
                foreach (string f in new[] { "MinTracksBetween", "HighSuitabilityMinTracksBetween" })
                {
                    var pi = o.GetType().GetProperty(f); if (pi == null) continue;
                    long cur = Convert.ToInt64(pi.GetValue(o)), lim = Math.Max(0, nOn - 1);
                    if (cur > lim) { pi.SetValue(o, Convert.ChangeType(lim, pi.PropertyType)); App.Log("logic: " + f + " " + cur + " -> " + lim + " (tracks on: " + nOn + ")"); }
                }
        int cityConns = CityAlways(logic);   // город — список треков при любой настройке «Car Speaker Mode» (02.12); -1 = не вышло, как у игры
        am.ModifyEbx(LOGIC, logic);
        // ТОЛЬКО ТЕСТ-МОДЫ (ключ задания стенда, окно его не шлет): лимит рестартов заезда за сессию (Normal 4 / Easy 10 / Hard 2) -> job.retry
        if (job.ContainsKey("retry"))
        {
            const string RS = "gameplay/gamemodes/races/defaultracegamemodesettings";
            int lim = Convert.ToInt32(job["retry"]); var ra = am.GetEbx(am.GetEbxEntry(RS)); int nset = 0;
            foreach (object o in ra.Objects)
            {
                var pl = o.GetType().GetProperty("DifficultySettings"); if (pl == null) continue;
                foreach (object it in (System.Collections.IList)pl.GetValue(o)) { var pr = it.GetType().GetProperty("RetryLimitPerSession"); App.Log("test: retry " + it.GetType().GetProperty("Difficulty").GetValue(it) + " " + pr.GetValue(it) + " -> " + lim); pr.SetValue(it, lim); nset++; }
            }
            if (nset == 0) throw new Exception("retry limit not found");
            am.ModifyEbx(RS, ra);
        }
        // ТОЛЬКО ТЕСТ-МОДЫ (ключ задания стенда, окно его не шлет): флаг карты «можно телепортироваться» (районы + точки игрока) — job.tp
        if (job.ContainsKey("tp") && Convert.ToBoolean(job["tp"]))
        {
            const string MP = "ui/menu/map/worldmap_poi_model";
            var ma = am.GetEbx(am.GetEbxEntry(MP)); int nt = 0;
            foreach (object o in ma.Objects)
            {
                var pt = o.GetType().GetProperty("PointsCanBeTeleportedTo"); if (pt == null) continue;
                App.Log("test: tp " + o.GetType().Name + " " + pt.GetValue(o) + " -> True"); pt.SetValue(o, true); nt++;
            }
            if (nt == 0) throw new Exception("map teleport flag not found");
            am.ModifyEbx(MP, ma);
            // переменная разработчиков TeleportToAnyPOI (worldmap_main_model [106] -> [71] Or -> [201] Math -> кнопка «Телепорт» на карте, EIAUISecondaryAction)
            const string TV = "ui/menu/map/tweakable/teleporttoanypoi";
            var ta = am.GetEbx(am.GetEbxEntry(TV)); int ntv = 0;
            foreach (object o in ta.Objects)
            {
                var pd = o.GetType().GetProperty("DefaultValue"); if (pd == null) continue;
                FrostySdk.Ebx.CString one = "1"; App.Log("test: TeleportToAnyPOI '" + pd.GetValue(o) + "' -> '1'"); pd.SetValue(o, one); ntv++;
            }
            if (ntv == 0) throw new Exception("TeleportToAnyPOI not found");
            am.ModifyEbx(TV, ta);
            // кнопка «Телепорт» карты (EntryInputActionHandler «Exit Garage Shortcut/ Teleport», EIAUISecondaryAction) -> клавиша 4
            // (в меню 4 = ConceptSelectChatSlot3 -> EIAUISelectChatSlot3, слот чат-колеса онлайна; uiinputgraph_inputactionmapsdata [98]/[158])
            const string WM = "ui/menu/map/worldmap_main_model";
            var wa = am.GetEbx(am.GetEbxEntry(WM)); int nk = 0;
            foreach (object o in wa.Objects)
            {
                var pa = o.GetType().GetProperty("EntryInputAction"); var pn = o.GetType().GetProperty("InputName"); if (pa == null || pn == null) continue;
                if (pa.GetValue(o).ToString() != "EIAUISecondaryAction" || !pn.GetValue(o).ToString().Contains("Teleport")) continue;
                pa.SetValue(o, Enum.Parse(pa.PropertyType, "EIAUISelectChatSlot3")); App.Log("test: map teleport key EIAUISecondaryAction -> EIAUISelectChatSlot3 (4)"); nk++;
            }
            if (nk != 1) throw new Exception("map teleport handler: " + nk);
            am.ModifyEbx(WM, wa);
        }
        int nEv = ((IList)PG(logic.RootObject, "EventConnections")).Count;
        var adds = LogicConns(logic);

        // 3б) заставка (1.0.6): ролик игры + свой звук (окно), ассет как у Alternate Waves
        string introName = job.ContainsKey("introName") ? job["introName"] as string : null; int introSize = 0; Guid introChunk = Guid.Empty; byte[] introMade = null;
        if (job.ContainsKey("intro") && job["intro"] is string && File.Exists((string)job["intro"]))
        {
            Say("STEP introBuild");
            byte[] ogg = File.ReadAllBytes((string)job["intro"]);
            EbxAsset ea; byte[] orig = IntroWebm(out ea);
            byte[] made = Intro.Mux(orig, ogg); Intro.Check(orig, made, ogg);
            object root = ea.RootObject;
            foreach (string p in new[] { "AudioStreams", "VideoStreams" }) ((IList)root.GetType().GetProperty(p).GetValue(root)).Clear();
            root.GetType().GetProperty("HasAssetFrameInfo").SetValue(root, false);
            var csz = root.GetType().GetProperty("ChunkSize"); csz.SetValue(root, Convert.ChangeType(made.Length, csz.PropertyType));
            introChunk = (Guid)root.GetType().GetProperty("ChunkGuid").GetValue(root);
            if (!am.ModifyChunk(introChunk, made, CompressionType.None, null)) throw new Exception("intro: ModifyChunk failed");
            am.ModifyEbx(Intro.ASSET, ea);
            introSize = made.Length; introMade = made;
            App.Log("intro: " + introName + ", video " + made.Length + " B, chunk " + introChunk);
        }

        // 4) мод
        Say("STEP writeMod");
        var ms = new Frosty.Core.Mod.ModSettings();
        ms.Title = "Unbound Soundtrack"; ms.Author = "Kitivski + Claude"; ms.Category = "Audio"; ms.Version = App.Version; ms.Link = "https://kotovskivan.github.io/UnboundSoundtrack/";   // Frosty Mod Manager показывает ссылку в описании мода
        ms.Description = (job.ContainsKey("preset") ? "Profile: " + Clean((string)job["preset"]) + ". " : "") + (songs.Count > 0 ? "Own songs: " + string.Join(", ", songs.Select(s => Clean(s.artist) + " - " + Clean(s.title))) + ". " : "")
            + "Tracks in races: " + nr + ", in drift / takeover: " + nd + ", in the city: " + nf + ", in the garage: " + ng + ". "
            + (introSize > 0 ? "Intro video song: " + Clean(introName) + ". " : "") + "Made with Unbound Soundtrack (fan-made, not affiliated with EA).";
        ms.Icon = ModIcon();
        Frosty.Core.Config.Load(Path.Combine(App.FrostyDir, "config.json"));
        Frosty.Core.App.SelectedProfile = App.Profile;
        if (Frosty.Core.App.PluginManager == null) Frosty.Core.App.PluginManager = new Frosty.Core.PluginManager(new Lg(), (Frosty.Core.PluginManagerType)0);
        string tmp = Path.Combine(App.DataDir, "build.fbmod");
        if (File.Exists(tmp)) File.Delete(tmp);
        new Frosty.Core.FrostyProject().WriteToMod(tmp, ms);
        if (!File.Exists(tmp) || new FileInfo(tmp).Length < 1000) throw new Exception("mod was not written");
        // граф музыки: писатель Frosty теряет плагины проигрывателей -> в игре молчит погоня (15.11). Подменяем граф в моде байтами игры + банки.
        if (graphFixed != null)
        {
            Say("STEP writeMod");
            Action undo = null;
            try { undo = GraphPatch.ReplaceInMod(tmp, CONTROL, graphFixed); GraphPatch.Check(tmp, CONTROL, graphOrig, graphWaves, graphPreload); }
            catch (Exception e)
            {
                App.Log("WARNING graph fix in mod failed (pursuit music may be silent): " + e.Message);
                if (undo != null) undo();   // мод — как записал Frosty (песни играют, погоня может молчать)
            }
        }
        // 1.0.6: + связи в граф логики (митап, пропуск катсцены), побайтно поверх того, что записал Frosty.
        // Не вышло — мод как в 1.0.5 (песня митапа — после конца городской; после пропуска в тейковере песня идет с места пропуска — так у игры).
        if (adds.Count > 0)
        {
            Action undo = null;
            try
            {
                byte[] lb = GraphPatch.ModEbx(tmp, LOGIC);
                for (int j = 0; j < adds.Count; j++) lb = GraphPatch.AddEvent(lb, nEv + j, adds[j].Sc, adds[j].Sev, adds[j].Tc, adds[j].Tev);
                undo = GraphPatch.ReplaceInMod(tmp, LOGIC, lb);
                LogicCheck(GraphPatch.ModEbx(tmp, LOGIC), nEv, adds);
            }
            catch (Exception e)
            {
                App.Log("WARNING logic fix in mod failed (" + string.Join(", ", adds.Select(x => x.What)) + " - as in the game): " + e.Message);
                if (undo != null) undo();
            }
        }
        if (cityConns >= 0)
            try { CityCheck(GraphPatch.ModEbx(tmp, LOGIC), cityConns); }
            catch (Exception e) { App.Log("WARNING city fix check: " + e.Message); }
        if (introSize > 0) IntroCheck(tmp, introChunk, introMade);
        Directory.CreateDirectory(Path.GetDirectoryName(outPath));
        // копия рядом (.part — Mod Manager его не видит) и подмена одним шагом: остановили / вышли посреди копирования — старый мод в Mods цел (Ваня 13.11: «Стоп»)
        string part = outPath + ".part";
        try { File.Copy(tmp, part, true); if (File.Exists(outPath)) File.Replace(part, outPath, null); else File.Move(part, outPath); }
        catch (IOException e) { App.Log("copy mod: " + e.Message); try { File.Delete(part); } catch { } throw new UserError("modLocked", outPath); }
        File.Delete(tmp);
        var ok = new Dictionary<string, object> { { "path", outPath }, { "size", new FileInfo(outPath).Length }, { "race", nr }, { "drift", nd }, { "city", nf }, { "garage", ng }, { "songs", songs.Count }, { "intro", introSize > 0 } };
        // SteamOS / Linux: Frosty Mod Manager нет — ставим мод в игру сами (ModData\Default + ссылки Linux + CryptBase + реестр игры), Linux.cs
        object ap; if (job.TryGetValue("apply", out ap) && ap is bool && (bool)ap) foreach (var kv in Lx.Apply((string)job["game"], outPath)) ok[kv.Key] = kv.Value;
        Say("OK " + App.Json.Serialize(ok));
    }

    // ролик заставки из игры: ассет + байты его чанка (webm)
    static byte[] IntroWebm(out EbxAsset ea)
    {
        EbxAssetEntry ee = am.GetEbxEntry(Intro.ASSET); if (ee == null) throw new UserError("gameChanged", "no " + Intro.ASSET);
        ea = am.GetEbx(ee); object root = ea.RootObject;
        if (root.GetType().Name != "MovieTexture2Asset") throw new UserError("gameChanged", "intro: " + root.GetType().Name);
        Guid g = (Guid)root.GetType().GetProperty("ChunkGuid").GetValue(root);
        ChunkAssetEntry ce = am.GetChunkEntry(g); if (ce == null) throw new UserError("gameChanged", "intro chunk " + g);
        using (Stream s = am.GetChunk(ce)) using (var ms = new MemoryStream()) { s.CopyTo(ms); return ms.ToArray(); }
    }
    // в готовом моде: чанк ролика = собранный webm байт в байт, ассет без потоков и с ChunkSize = размер
    static void IntroCheck(string modPath, Guid chunk, byte[] made)
    {
        int size = made.Length;
        using (Stream s = File.OpenRead(modPath))
        {
            var r = new Frosty.Core.IO.FrostyModReader(s); r.ReadModDetails();
            var all = r.ReadResources();
            var ch = all.Where(x => x.Type == Frosty.Core.Mod.ModResourceType.Chunk && string.Equals(x.Name, chunk.ToString(), StringComparison.OrdinalIgnoreCase)).ToList();
            if (ch.Count != 1) throw new Exception("intro check: chunk in mod " + ch.Count);
            byte[] got; using (var cr = new CasReader(new MemoryStream(r.GetResourceData(ch[0])), null)) got = cr.Read();
            if (!got.SequenceEqual(made)) throw new Exception("intro check: chunk in mod " + got.Length + " B != made " + size + " B");
        }
        EbxAsset a; using (var er = EbxReader.CreateReader(new MemoryStream(GraphPatch.ModEbx(modPath, Intro.ASSET)), Frosty.Core.App.FileSystemManager, true)) a = er.ReadAsset<EbxAsset>();
        object root = a.RootObject;
        if (Convert.ToBoolean(root.GetType().GetProperty("HasAssetFrameInfo").GetValue(root)) || ((IList)root.GetType().GetProperty("AudioStreams").GetValue(root)).Count != 0
            || Convert.ToInt64(root.GetType().GetProperty("ChunkSize").GetValue(root)) != size) throw new Exception("intro check: asset");
        App.Log("intro check: ok, chunk " + size + " B, asset without streams");
    }

    // 24.11 (песочница 1.0.6): эмодзи 🔥 = суррогатная пара — Frosty NativeWriter.WriteString пишет по символу и падал на всей сборке; выкидываем (на плашке игры их и так нет — Game())
    static string Clean(string s) { s = new string((s ?? "").Where(c => !char.IsSurrogate(c)).ToArray()).Replace('\r', ' ').Replace('\n', ' ').Trim(); return s.Length > 80 ? s.Substring(0, 80) : s; }

    // Текст на плашке в игре — только ASCII: кириллицу и значки шрифт игры / запись строки Frosty не проверены (Ваня: «давай транслитировать»).
    // Кириллица → латиница (укр. транслит), буквы с диакритикой → без нее (ë → e, ł → l), остальное (эмодзи, †) — выкинуть.
    // В программе и в song.json имена — как есть; это только для игры.
    static readonly Dictionary<char, string> Tr = new Dictionary<char, string> {
        {'а',"a"},{'б',"b"},{'в',"v"},{'г',"h"},{'ґ',"g"},{'д',"d"},{'е',"e"},{'є',"ye"},{'ж',"zh"},{'з',"z"},{'и',"y"},{'і',"i"},
        {'ї',"yi"},{'й',"y"},{'к',"k"},{'л',"l"},{'м',"m"},{'н',"n"},{'о',"o"},{'п',"p"},{'р',"r"},{'с',"s"},{'т',"t"},{'у',"u"},
        {'ф',"f"},{'х',"kh"},{'ц',"ts"},{'ч',"ch"},{'ш',"sh"},{'щ',"shch"},{'ь',""},{'ю',"yu"},{'я',"ya"},{'ы',"y"},{'э',"e"},
        {'ё',"yo"},{'ъ',""},{'ł',"l"},{'ß',"ss"},{'æ',"ae"},{'ø',"o"},{'đ',"d"},{'œ',"oe"},{'þ',"th"} };
    static string Game(string s)
    {
        s = s ?? "";
        var a = new System.Text.StringBuilder();
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i]; string t;
            if (!Tr.TryGetValue(char.ToLowerInvariant(c), out t)) { a.Append(c); continue; }
            if (char.IsUpper(c) && t.Length > 0)    // «Щ» в «ЩЕ» → SHCH, в «Ще» → Shch
                t = (i + 1 < s.Length && char.IsUpper(s[i + 1])) || (i > 0 && char.IsUpper(s[i - 1])) ? t.ToUpperInvariant() : char.ToUpperInvariant(t[0]) + t.Substring(1);
            a.Append(t);
        }
        var b = new System.Text.StringBuilder();
        foreach (char c in a.ToString().Normalize(System.Text.NormalizationForm.FormD))
        {
            if (c >= ' ' && c <= '~') b.Append(c);
            else if (char.IsWhiteSpace(c)) b.Append(' ');
            // знак над буквой (ë = e + ¨), эмодзи, значки, иероглифы — выкидываем
        }
        return System.Text.RegularExpressions.Regex.Replace(b.ToString(), @"\s+", " ").Trim();
    }

    // ---------- банки музыки ----------
    // Сетка Selection банка — на байтах: ≤ 255 строк. Песня = 3 строки (B старт, C финиш, A полная).
    // Сначала ev02 (проверено в игре), потом ev01 (у него своя сетка). Не хватает — забираем строки ВЫКЛЮЧЕННЫХ треков игры
    // из списка «можно отдавать» (их никто не вызывает напрямую — разбор FrostyReader trackscan), по одному, сколько нужно.
    class BankWork
    {
        public string Name; public ResAssetEntry Re; public byte[] Orig; public SbleBank Bank; public Func<byte[], Guid> NewChunk; public bool Changed; public int Songs;
        public bool IsNew; public List<long> Tpl; public long First = -1; public Guid FileGuid, Root;   // свой банк: треки образца, первый свой номер, GUID ассета
    }

    static BankWork OpenBank(string name)
    {
        var w = new BankWork { Name = name, Re = am.GetResEntry(name) };
        if (w.Re == null) throw new UserError("gameChanged", "no " + name);
        using (Stream s = am.GetRes(w.Re)) using (var ms = new MemoryStream()) { s.CopyTo(ms); w.Orig = ms.ToArray(); }
        w.Bank = SbleBank.Read(w.Orig);
        if (!w.Bank.Write().SequenceEqual(w.Orig)) throw new UserError("gameChanged", "bank round-trip " + name);
        var guids = w.Bank.F(SbleBank.DS_CHK, 0xF4369173).Vals;
        ChunkAssetEntry tc = am.GetChunkEntry(new Guid(w.Bank.Data.Skip((int)guids[0] - 1).Take(16).ToArray()));
        w.NewChunk = data =>
        {
            Guid g = am.AddChunk(data, null, null, tc.Bundles.ToArray());
            ChunkAssetEntry ce = am.GetChunkEntry(g);
            ce.AddedSuperBundles.AddRange(tc.SuperBundles);
            ce.H32 = tc.H32; ce.FirstMip = tc.FirstMip;
            return g;
        };
        return w;
    }
    // свободно песен по строкам Selection (≤ 255 на банк); у своего банка строки образца не считаются — их уберем перед записью
    static int Free(BankWork w) { return (255 - (w.IsNew ? 3 * w.Songs : w.Bank.SelRows())) / 3; }
    // влезет ли песня с этим номером: строки + номер в байт «значение − мин» (ev01 до 270, ev02 до 286, свой банк — от первого своего номера)
    // k — сколько треков подряд (2: песня + двойник дрифта, 24.11 — оба в одном банке, двойник ссылается на звук основного)
    static bool Fits(BankWork w, int num, int k = 1) { long mn = w.IsNew ? (w.First < 0 ? num : w.First) : w.Bank.MinTrack(); return Free(w) >= k && num + k - 1 - mn <= 255; }

    static void SaveBank(BankWork w)
    {
        byte[] nb = w.Bank.Write();
        var check = SbleBank.Read(nb);
        if (!check.Write().SequenceEqual(nb)) throw new Exception("bank " + w.Name + " does not read back byte for byte");
        am.ModifyRes(w.Name, nb, w.Re.ResMeta);
        EbxAsset be = am.GetEbx(am.GetEbxEntry(w.Name));
        var chunks = (IList)be.RootObject.GetType().GetProperty("Chunks").GetValue(be.RootObject);
        Type ct = chunks[0].GetType();
        var gl = check.F(SbleBank.DS_CHK, 0xF4369173).Vals; var sl = check.F(SbleBank.DS_CHK, 0xDC19107B).Vals;
        for (int i = chunks.Count; i < check[SbleBank.DS_CHK].Count; i++)
        {
            object c = Activator.CreateInstance(ct);
            ct.GetProperty("ChunkId").SetValue(c, new Guid(check.Data.Skip((int)gl[i] - 1).Take(16).ToArray()));
            var psz = ct.GetProperty("ChunkSize"); psz.SetValue(c, Convert.ChangeType(sl[i], psz.PropertyType));
            chunks.Add(c);
        }
        am.ModifyEbx(w.Name, be);
        App.Log("bank " + w.Name + ": " + w.Orig.Length + " -> " + nb.Length + " B, Selection rows " + check.SelRows() + ", own songs " + w.Songs);
    }

    // ---------- свои банки (третий, четвертый…): копия ev02 без ее треков — разбор 11.11, findings «Сколько банков можно» ----------
    // Игра подмешивает к запросам в ev01 строки всех загруженных банков, у которых раздел Selection помечен ключом ev01 (так слышны ev02
    // и титры). Свой банк: новый ассет NewWaveAsset (EBX + RES) в бандлах ev02, свой ключ (djb2 от GUID корня — как у банков игры),
    // Selection — с ключом ev01; в граф музыки — рядом с ev01 / ev02 / титрами. Банк титров не трогаем (Ваня).
    const int MaxNewBanks = 3;
    static BankWork NewBank(int k)
    {
        var w = OpenBank(BANK);   // свежая модель ev02 — образец
        w.Name = "audio/music/event/unbound_soundtrack_0" + (3 + k); w.IsNew = true; w.Tpl = w.Bank.Tracks();
        App.Log("own bank " + w.Name + " (template " + BANK + ")");
        return w;
    }
    static void SaveNewBank(BankWork w)
    {
        w.Bank.DropTracks(w.Tpl);   // треки образца — вон, потом их варианты / сегменты / чанки
        w.Bank.Compact();
        EbxAssetEntry srcE = am.GetEbxEntry(BANK);
        ResAssetEntry srcR = am.GetResEntry(BANK);
        // true = свежая копия ОРИГИНАЛА. Без него Frosty отдает рабочий объект ev02, если ev02 уже изменен (SaveBank) — и свой банк
        // перекрашивал сам ev02 (GUID файла, корень, имя, чанки): в сборках 23:21 / 23:33 у ev02, 03 и 04 был один объект → молчали все трое (разбор 12.11).
        EbxAsset be = am.GetEbx(srcE, true);
        be.SetFileGuid(Guid.NewGuid());
        dynamic root = be.RootObject;
        root.Name = w.Name;
        Guid rg = Utils.GenerateDeterministicGuid(be.Objects, (Type)root.GetType(), be.FileGuid);
        root.SetInstanceGuid(new AssetClassGuid(rg, -1));
        w.Bank.SetKey(SbleBank.KeyOf(rg));
        byte[] nb = w.Bank.Write();
        var check = SbleBank.Read(nb);
        if (!check.Write().SequenceEqual(nb)) throw new Exception("bank " + w.Name + " does not read back byte for byte");
        // чанки ассета = чанки банка (GUID + размер)
        var chunks = (IList)((object)root).GetType().GetProperty("Chunks").GetValue(root);
        Type ct = chunks[0].GetType(); chunks.Clear();
        var gl = check.F(SbleBank.DS_CHK, 0xF4369173).Vals; var sl = check.F(SbleBank.DS_CHK, 0xDC19107B).Vals;
        for (int i = 0; i < check[SbleBank.DS_CHK].Count; i++)
        {
            object c = Activator.CreateInstance(ct);
            ct.GetProperty("ChunkId").SetValue(c, new Guid(check.Data.Skip((int)gl[i] - 1).Take(16).ToArray()));
            var psz = ct.GetProperty("ChunkSize"); psz.SetValue(c, Convert.ChangeType(sl[i], psz.PropertyType));
            chunks.Add(c);
        }
        EbxAssetEntry newE = am.AddEbx(w.Name, be, srcE.Bundles.ToArray());
        ResAssetEntry newR = am.AddRes(w.Name, (ResourceType)srcR.ResType, rg.ToByteArray(), nb, srcR.Bundles.ToArray());   // ResMeta = GUID корня (как у ev01 / ev02)
        newE.LinkAsset(newR);   // поля Resource у NewWaveAsset нет: RES банка связан по имени и ResMeta (GUID корня)
        foreach (var lst in new[] { newE.AddedBundles, newR.AddedBundles }) { var u = lst.Distinct().ToList(); lst.Clear(); lst.AddRange(u); }
        am.ModifyEbx(w.Name, be);
        w.FileGuid = be.FileGuid; w.Root = rg;
        App.Log("own bank " + w.Name + ": " + nb.Length + " B, key " + check.Key.ToString("X8") + ", rows " + check.SelRows() + ", songs " + w.Songs + ", numbers " + check.MinTrack() + "-" + check.MaxTrack() + ", file " + w.FileGuid);
    }
    // граф музыки: свои банки — в список узла WaveSwitcherNodeData рядом с ev01 / ev02 / титрами (узел держит банки загруженными)
    static byte[] graphOrig, graphFixed; static int graphWaves; static bool graphPreload, preloadOk;   // 15.11: граф в мод — байтами игры + банки (Graph.cs), не писателем Frosty
    // 1.0.6: + предзагрузка куска B (Graph.cs Preload). Не вышло — граф без нее (старт как в 1.0.5, только дроп на B_LEAD раньше).
    static void WithPreload()
    {
        graphPreload = false;
        if (!preloadOk) return;
        try { graphFixed = GraphPatch.Preload(graphFixed); graphPreload = true; }
        catch (Exception e) { App.Log("WARNING preload patch failed (start of race music as in 1.0.5): " + e.Message); }
    }
    // все песни легли в банки игры (свой банк не нужен): граф музыки все равно в мод — ради предзагрузки; не вышло — не трогаем, как раньше
    static void PreloadOnly()
    {
        graphOrig = graphFixed = null; graphPreload = false;
        if (!preloadOk) return;
        try
        {
            using (Stream s = am.GetEbxStream(am.GetEbxEntry(CONTROL))) using (var ms = new MemoryStream()) { s.CopyTo(ms); graphOrig = ms.ToArray(); }
            graphFixed = GraphPatch.Preload(graphOrig); graphPreload = true;
        }
        catch (Exception e) { graphFixed = null; App.Log("WARNING preload patch failed (start of race music as in 1.0.5): " + e.Message); return; }
        EbxAsset g = am.GetEbx(am.GetEbxEntry(CONTROL));
        object sw = g.Objects.FirstOrDefault(o => o.GetType().Name == "WaveSwitcherNodeData");
        if (sw == null) { graphFixed = null; graphPreload = false; App.Log("WARNING preload: no WaveSwitcherNodeData"); return; }
        graphWaves = ((IList)sw.GetType().GetProperty("Waves").GetValue(sw)).Count;
        am.ModifyEbx(CONTROL, g);   // Frosty кладет граф в мод (бандлы, зависимости), байты потом подменяются нашими (Build)
        App.Log("graph " + CONTROL + ": no own banks, preload only");
    }
    static void AddToGraph(List<BankWork> mine)
    {
        graphOrig = graphFixed = null; graphPreload = false;
        try
        {
            using (Stream s = am.GetEbxStream(am.GetEbxEntry(CONTROL))) using (var ms = new MemoryStream()) { s.CopyTo(ms); graphOrig = ms.ToArray(); }
            graphFixed = GraphPatch.Patch(graphOrig, mine.Select(w => Tuple.Create(w.FileGuid, w.Root)).ToList());
        }
        catch (Exception e) { graphFixed = null; App.Log("WARNING graph patch failed, Frosty writes the graph (pursuit music may be silent): " + e.Message); }
        if (graphFixed != null) WithPreload();
        EbxAsset g = am.GetEbx(am.GetEbxEntry(CONTROL));
        object sw = g.Objects.FirstOrDefault(o => o.GetType().Name == "WaveSwitcherNodeData");
        if (sw == null) throw new UserError("gameChanged", "no WaveSwitcherNodeData");
        var waves = (IList)sw.GetType().GetProperty("Waves").GetValue(sw);
        // у корня графа — ReferencedData: запись {DataOwner = узел, SoundData = банк} на каждый звуковой ассет узлов (ev02 и титры — с владельцем этим узлом).
        // Разбор 12.11 (FrostyReader patchrefs, 123 графа игры): у WaveSwitcherNodeData все банки всегда есть в ReferencedData.
        // Без записи (сборки 23:21 / 23:33) свои банки молчали и ev02 тоже; без своих банков ev02 играет (тест 131).
        object root = g.RootObject;
        var rd = (IList)root.GetType().GetProperty("ReferencedData").GetValue(root);
        Type rt = rd[0].GetType();
        foreach (var w in mine)
        {
            var bank = new PointerRef(new EbxImportReference { FileGuid = w.FileGuid, ClassGuid = w.Root });
            waves.Add(bank); g.AddDependency(w.FileGuid);
            object e = Activator.CreateInstance(rt);
            rt.GetProperty("DataOwner").SetValue(e, new PointerRef(sw));
            rt.GetProperty("SoundData").SetValue(e, bank);
            rd.Add(e);
        }
        am.ModifyEbx(CONTROL, g);
        graphWaves = waves.Count;
        App.Log("graph " + CONTROL + ": banks in WaveSwitcherNodeData " + waves.Count + ", ReferencedData " + rd.Count);
    }

    // выключенные треки игры (все галочки сняты: гонки, город и гараж), чьи строки можно отдать своим песням.
    // Отдаем только тот, кого игра не может вызвать ничем: во всех режимах Never (выключен) и в ОРИГИНАЛЕ IsDirectlySelectable = False
    // (прямой вызов запрещен самой игрой; у сюжетных он True). Разбор 10.11 (FrostyReader trackscan, 254 876 EBX): имена и хэши треков
    // вне pf_music_logic не встречаются; логику подключает только audio/gameplay/prefabs/pf_gameplay_audio_hooks.
    // Сюжетные и титры (TitleId не ID_MUSICTRACK_) не трогаем никогда. Логика читается до правок сборки — флаг оригинальный.
    static List<long> GiveAway(Dictionary<string, bool[]> choice)
    {
        var res = new List<long>();
        foreach (object t in TrackList(am.GetEbx(am.GetEbxEntry(LOGIC))))
        {
            string name = Str(t, "TrackEnumName");
            if (!Str(t, "TitleId").StartsWith("ID_MUSICTRACK_")) continue;
            if (Convert.ToBoolean(t.GetType().GetProperty("IsDirectlySelectable").GetValue(t))) continue;
            bool[] c; if (!choice.TryGetValue(name, out c) || c.Length < 2 || c[0] || c[1] || (c.Length > 3 && c[3]) || (c.Length > 4 && c[4])) continue;   // «только Гараж» / «только Дрифт» — включен, не отдаем
            res.Add(Convert.ToInt64(t.GetType().GetProperty("TrackEnumInt").GetValue(t)));
        }
        return res;
    }

    // giveAway — номера выключенных треков игры, чьи строки можно забрать (по порядку: кого отдавать первым)
    static void AddBanks(List<Song> songs, List<string> encDirs, List<long> giveAway)
    {
        Say("STEP bank 0/" + songs.Count);
        // 1.0.6: предзагрузка встанет в граф? (проба на байтах игры) — от этого метки перезапуска своих песен и строк игры
        preloadOk = false;
        try { byte[] gb; using (Stream gs = am.GetEbxStream(am.GetEbxEntry(CONTROL))) using (var gm = new MemoryStream()) { gs.CopyTo(gm); gb = gm.ToArray(); } GraphPatch.Preload(gb); preloadOk = true; }
        catch (Exception e) { App.Log("WARNING preload not possible (start of race music as in 1.0.5): " + e.Message); }
        var banks = new List<BankWork> { OpenBank(BANK), OpenBank(BANK1) };
        if (preloadOk)
            foreach (var w in banks) { int nm = w.Bank.ShiftMarks(MARK_GAME, MARK_GAME + Lead); if (nm > 0) { w.Changed = true; App.Log("bank " + w.Name + ": restart marks " + MARK_GAME + " -> " + (MARK_GAME + Lead) + ", rows " + nm); } }
        if (job.ContainsKey("ev01first") && Convert.ToBoolean(job["ev01first"])) banks.Reverse();   // только для теста ev01 в игре (задание вручную)
        int need = songs.Sum(s => s.Twin() ? 2 : 1);   // двойники дрифта тоже занимают строки (3 на трек)
        foreach (long t in giveAway)
        {
            if (banks.Sum(x => Free(x)) >= need) break;
            foreach (var w in banks)
            {
                if (!w.Bank.Tracks().Contains(t)) continue;
                int n = w.Bank.RemoveTrack(t);
                if (n > 0) { w.Changed = true; App.Log("bank " + w.Name + ": disabled game track " + t + " freed rows " + n); }
            }
        }
        int num = (int)Math.Max(140, banks.Max(w => w.Bank.MaxTrack()) + 1);   // номер растет на все банки — не повторяется
        // родные банки полны — свой банк (копия ev02 без ее треков), до MaxNewBanks штук. Флаг задания ev03first — только для теста своего банка в игре
        bool newFirst = job.ContainsKey("ev03first") && Convert.ToBoolean(job["ev03first"]);
        int made = 0;
        for (int i = 0; i < songs.Count; i++)
        {
            var s = songs[i];
            Tell("bank " + (i + 1) + "/" + songs.Count + " · " + Clean(s.title), i, songs.Count);   // самый долгий шаг (~100 с на 277 песен)
            bool twin = s.Twin(), dOnly = s.Dri() && !s.race;
            s.numD = 0; s.trackNameD = null;   // ставим только если двойник встанет в банк
            var w = banks.FirstOrDefault(x => (!newFirst || x.IsNew) && Fits(x, num, twin ? 2 : 1));
            if (w == null && made < MaxNewBanks) { w = NewBank(made++); banks.Add(w); }
            // места на двойника нет (сотни песен «и в гонках, и в дрифте») — песня одним треком, как до 24.11: сборка не падает, дрифт со стартом гонки
            if (w == null && twin) { w = banks.FirstOrDefault(x => (!newFirst || x.IsNew) && Fits(x, num, 1)); if (w != null) { twin = false; App.Log("no room for drift twin: " + Clean(s.title) + " (one track, race start)"); } }
            if (w == null) throw new UserError("tooManySongs", i.ToString());   // влезло i
            if (w.IsNew && w.First < 0) w.First = num;
            s.num = num++;
            s.trackName = TrackName(s.num, s.title);
            // кусок старта: песня только в дрифте — дрифтовый (D, метка 20,2), иначе гоночный (B, 17,0); двойник ниже
            var main = AddPieces(w, encDirs[i], new[] { Tuple.Create(dOnly ? "D" : "B", 0, true), Tuple.Create("C", 1, false), Tuple.Create("A", 3, false) },
                (dOnly ? MARK_DRIFT : MARK_RACE) + Lead, s.num, s.trackName, null);
            w.Changed = true; w.Songs++;
            // 24.11 двойник «Дрифт · Takeover» (песня и в гонках, и в дрифте): свой номер и кусок старта D (голубая метка, метка 20,2),
            // финиш и целиком — строки на варианты основного трека (звук не копируется). В логике у него только IsTakeoverTrack, у основного — 0.
            if (twin)
            {
                s.numD = num++;
                s.trackNameD = TrackName(s.numD, s.title);
                AddPieces(w, encDirs[i], new[] { Tuple.Create("D", 0, true) }, MARK_DRIFT + Lead, s.numD, s.trackNameD + " (drift twin)", main);
                w.Songs++;
            }
        }
        foreach (var w in banks) if (w.IsNew) SaveNewBank(w); else if (w.Changed) SaveBank(w);
        var mine = banks.Where(w => w.IsNew).ToList();
        if (mine.Count > 0) AddToGraph(mine); else PreloadOnly();
    }

    // куски в банк: файлы enc\<X>.sps / .sek → один stream-чанк + memory-чанки. share — варианты основного трека: двойник дрифта (24.11)
    // берет у него финиш (1) и целиком (3) строками на те же варианты, свой — только кусок старта
    static Dictionary<int, SbleBank.Made> AddPieces(BankWork w, string enc, Tuple<string, int, bool>[] files, float mark, int num, string name, Dictionary<int, SbleBank.Made> share)
    {
        var stream = new MemoryStream(); var pieces = new List<SbleBank.Piece>();
        foreach (var k in files)
        {
            byte[] a = File.ReadAllBytes(Path.Combine(enc, k.Item1 + ".sps")), m = File.ReadAllBytes(Path.Combine(enc, k.Item1 + ".sek"));
            if (a[0] != 0x48) throw new Exception(k.Item1 + ".sps: not SPS");
            uint rate = BE32(a, 4) & 0x3FFFF, samples = BE32(a, 8) & 0x1FFFFFFF;
            if (rate != Audio.SR) throw new Exception("sample rate " + rate);
            while (stream.Length % 16 != 0) stream.WriteByte(0);
            long off = stream.Length; stream.Write(a, 0, a.Length);
            pieces.Add(new SbleBank.Piece { Value = k.Item2, Intro = k.Item3, Mark = mark, Offset = off, Length = samples / (float)rate, MemGuid = w.NewChunk(m), MemSize = (uint)m.Length });
        }
        if (share != null)
            foreach (int v in new[] { 1, 3 }) pieces.Add(new SbleBank.Piece { Value = v, Intro = false, Mark = mark, ShareVar = share[v].Var, ShareId = share[v].Id });
        byte[] sd = stream.ToArray();
        var made = w.Bank.AddSong(num, pieces, w.NewChunk(sd), (uint)sd.Length);
        App.Log("song " + name + " number " + num + " -> " + w.Name + ", audio " + sd.Length + " B" + (share != null ? ", finish + full = variants of " + (num - 1) : ""));
        return made;
    }

    static string TrackName(int num, string title)
    {
        var sb = new StringBuilder();
        bool up = true;
        foreach (char ch in (title ?? ""))
        {
            if ((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9')) { sb.Append(up ? char.ToUpperInvariant(ch) : ch); up = false; }
            else up = true;
            if (sb.Length >= 24) break;
        }
        return "US" + num + (sb.Length > 0 ? "_" + sb : "");
    }

    static uint BE32(byte[] b, int o) { return (uint)(b[o] << 24 | b[o + 1] << 16 | b[o + 2] << 8 | b[o + 3]); }

    static byte[] CoverPixels(Song s)
    {
        string p = Path.Combine(App.SongsDir, s.id, "cover.png");
        byte[] rgba;
        if (File.Exists(p)) using (var bmp = new Bitmap(p)) rgba = Img.ToRgba(bmp, 256, 256);
        else
        {
            rgba = new byte[256 * 256 * 4];
            for (int i = 0; i < rgba.Length; i += 4) { rgba[i] = 20; rgba[i + 1] = 21; rgba[i + 2] = 24; rgba[i + 3] = 255; }
        }
        return Bc7.Encode(rgba, 256, 256);
    }

    static byte[] ModIcon()
    {
        string p = Path.Combine(App.WebDir, "img", "modicon.png");
        if (File.Exists(p)) return File.ReadAllBytes(p);
        using (var bmp = new Bitmap(64, 64))
        using (var g = Graphics.FromImage(bmp))
        using (var ms = new MemoryStream())
        {
            g.Clear(Color.FromArgb(182, 255, 26));
            bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
            return ms.ToArray();
        }
    }

    // ---------- pf_music_logic ----------
    // Город при любой настройке «Car Speaker Mode» (02.12, Deck: «в городе ни одна песня не играет»; гараж и гонки — играют).
    // Настройка игры GstAudio.CarSpeakerModeEnum: 0 Never / 1 Dynamic (по умолчанию) / 2 Always. В логике: RaceAudioSettingsListener (опция CarSpeakerModeEnum)
    // -> PropertyCast -> MusicStateControl.FreedriveMusicMode и CompareFloat.A (B = 2: название песни при старте езды и пропуск песни — только при 2).
    // Только при 2 свободная езда играет список треков (StartFreedrive -> WaveQuery ev01 / ev02, куда ложатся наши песни); при 1 — StartFreedriveDynamic ->
    // свой банк игры audio/music/freedrivedynamic (наших песен там нет). Ставим «Always» всем: 2 связи PropertyCast -> FreedriveMusicMode / A убраны,
    // обоим 2 в данных (как у Вани на ПК — у него Always, город / гараж / гонки / погоня проверены в игре). Узлы — по примете (опция, поля), не по номеру.
    const string CAR_SPEAKER = "CarSpeakerModeEnum";
    const int F_MUSICMODE = 0x7cd1dbff, F_A = 0x0002b5e4;   // djb2 имен полей FreedriveMusicMode / A (как SourceFieldId / TargetFieldId в графе)
    const float MUSICMODE_ALWAYS = 2f;
    static int FId(object c, string n) { return Convert.ToInt32(PG(c, n)); }
    // {слушатель настроек, PropertyCast} — по опции CarSpeakerModeEnum и связи слушатель.PropertyId -> PropertyCast
    static object[] CarSpeakerCast(EbxAsset a, IList pc)
    {
        var hit = new List<object[]>();
        foreach (object o in a.Objects)
        {
            var pe = o.GetType().GetProperty("EnumProfileOptions"); if (pe == null) continue;
            foreach (object r in (IList)pe.GetValue(o))
            {
                if (!(r is PointerRef) || ((PointerRef)r).Type != PointerRefType.Internal) continue;
                object opt = ((PointerRef)r).Internal;
                if (PG(opt, "ProfileOptionUniqueId").ToString() == CAR_SPEAKER) hit.Add(new[] { o, PG(opt, "PropertyId") });
            }
        }
        if (hit.Count != 1) throw new Exception(CAR_SPEAKER + " option found " + hit.Count);
        object lis = hit[0][0]; int pid = Convert.ToInt32(hit[0][1]);
        var casts = pc.Cast<object>().Where(c => Inner(c, "Source") == lis && FId(c, "SourceFieldId") == pid).Select(c => Inner(c, "Target")).Distinct().ToList();
        if (casts.Count != 1 || casts[0] == null || casts[0].GetType().Name != "PropertyCastEntityData") throw new Exception(CAR_SPEAKER + " -> " + string.Join(",", casts.Select(x => x == null ? "?" : x.GetType().Name)));
        return new[] { lis, casts[0] };
    }
    // число PropertyConnections после правки или -1 (правки нет — город как у игры: только при «Always»)
    static int CityAlways(EbxAsset a)
    {
        try
        {
            var pc = (IList)PG(a.RootObject, "PropertyConnections");
            object cast = CarSpeakerCast(a, pc)[1];
            var mode = pc.Cast<object>().Where(c => Inner(c, "Source") == cast && FId(c, "TargetFieldId") == F_MUSICMODE && Inner(c, "Target") != null && Inner(c, "Target").GetType().Name == "MusicStateControlEntityData").ToList();
            var cmp = pc.Cast<object>().Where(c => Inner(c, "Source") == cast && FId(c, "TargetFieldId") == F_A && Inner(c, "Target") != null && Inner(c, "Target").GetType().Name == "CompareFloatEntityData").ToList();
            if (mode.Count != 1 || cmp.Count != 1) throw new Exception("connections: FreedriveMusicMode " + mode.Count + ", CompareFloat.A " + cmp.Count);
            object msc = Inner(mode[0], "Target"), cf = Inner(cmp[0], "Target");
            if (Convert.ToSingle(PG(cf, "B")) != MUSICMODE_ALWAYS) throw new Exception("CompareFloat.B = " + PG(cf, "B"));
            int n0 = pc.Count;
            pc.Remove(mode[0]); pc.Remove(cmp[0]);
            msc.GetType().GetProperty("FreedriveMusicMode").SetValue(msc, MUSICMODE_ALWAYS);
            cf.GetType().GetProperty("A").SetValue(cf, MUSICMODE_ALWAYS);
            App.Log("logic: city = track list with any Car Speaker Mode (" + CAR_SPEAKER + " -> FreedriveMusicMode / CompareFloat.A cut, both = 2 Always), PropertyConnections " + n0 + " -> " + pc.Count);
            return pc.Count;
        }
        catch (Exception e) { App.Log("WARNING city fix skipped (city plays songs only with Car Speaker Mode = Always): " + e.Message); return -1; }
    }
    // логика из мода (Frosty): связей свойств столько, сколько оставили; от PropertyCast настройки к режиму / A связей нет; FreedriveMusicMode = 2; A = 2
    static void CityCheck(byte[] data, int count)
    {
        EbxAsset a; using (var er = EbxReader.CreateReader(new MemoryStream(data), Frosty.Core.App.FileSystemManager, true)) a = er.ReadAsset<EbxAsset>();
        var pc = (IList)PG(a.RootObject, "PropertyConnections");
        if (pc.Count != count) throw new Exception("PropertyConnections " + pc.Count + " != " + count);
        object cast = CarSpeakerCast(a, pc)[1];
        var left = pc.Cast<object>().Where(c => Inner(c, "Source") == cast && (FId(c, "TargetFieldId") == F_MUSICMODE || FId(c, "TargetFieldId") == F_A)).Count();
        if (left != 0) throw new Exception("cast still drives FreedriveMusicMode / A: " + left);
        var msc = a.Objects.Where(o => o.GetType().Name == "MusicStateControlEntityData").ToList();
        if (msc.Count != 1 || Convert.ToSingle(PG(msc[0], "FreedriveMusicMode")) != MUSICMODE_ALWAYS) throw new Exception("FreedriveMusicMode: " + string.Join(",", msc.Select(o => PG(o, "FreedriveMusicMode"))));
        if (pc.Cast<object>().Any(c => FId(c, "TargetFieldId") == F_MUSICMODE)) throw new Exception("FreedriveMusicMode still connected");
        var cf = a.Objects.Where(o => o.GetType().Name == "CompareFloatEntityData" && Convert.ToSingle(PG(o, "B")) == MUSICMODE_ALWAYS && Convert.ToSingle(PG(o, "A")) == MUSICMODE_ALWAYS
                                     && !pc.Cast<object>().Any(c => Inner(c, "Target") == o && FId(c, "TargetFieldId") == F_A)).Count();
        if (cf < 1) throw new Exception("CompareFloat A = B = 2 not found");
        App.Log("city check: ok, PropertyConnections " + pc.Count + ", FreedriveMusicMode = 2, CompareFloat.A = 2");
    }
    // Митап (1.0.6, тест Вани 22.11 — «работает»). У игры при въезде в митап песня не меняется: флаг «в митапе» читается, только когда выбирают
    // следующую песню (после конца городской). Узел CompareBool (Bool <- SchematicChannel.IsInMeetup, TriggerOnPropertyChange) шлет OnTrue при въезде,
    // но OnTrue идет только в Bool.SetTrue. Дописываем OnTrue -> MusicStateControl.FreedriveSkipTrack (как кнопка «следующая песня»):
    // следующая — уже из пула митапа (IsMeetupTrack = место «Гонки»). Связь — последняя в массиве, после SetTrue.
    // Узлы — по примете, не по номеру: связь свойства IsInMeetup -> CompareBool.Bool; хеши — из графа игры 1.0.8.2549 (дамп igry/nfs-unbound/graf-muzyki/).
    const uint EV_ONTRUE = 0xaa8e5552, EV_SKIP = 0x1b3ddf53;
    const int F_ISINMEETUP = 0x2fe5d684, F_BOOL = 0x7c80c0cb;
    static object PG(object o, string n) { return o.GetType().GetProperty(n).GetValue(o); }
    static object Inner(object o, string n) { object v = PG(o, n); if (!(v is PointerRef)) return null; var r = (PointerRef)v; return r.Type == PointerRefType.Internal ? r.Internal : null; }
    static uint EvId(object c, string n) { return unchecked((uint)Convert.ToInt32(PG(PG(c, n), "Id"))); }
    static object MeetupCompare(EbxAsset a)
    {
        var pc = ((IList)PG(a.RootObject, "PropertyConnections")).Cast<object>();
        var hit = pc.Where(c => Convert.ToInt32(PG(c, "SourceFieldId")) == F_ISINMEETUP && Convert.ToInt32(PG(c, "TargetFieldId")) == F_BOOL)
                    .Select(c => Inner(c, "Target")).Where(o => o != null && o.GetType().Name == "CompareBoolEntityData").Distinct().ToList();
        if (hit.Count != 1) throw new Exception("meetup CompareBool found " + hit.Count);
        return hit[0];
    }
    // {номер связи «митап.OnTrue», номер связи «-> MusicStateControl.FreedriveSkipTrack», всего связей} или null (тогда без правки)
    static int[] MeetupConns(EbxAsset a)
    {
        try
        {
            object cmp = MeetupCompare(a);
            var ev = (IList)PG(a.RootObject, "EventConnections");
            int sc = -1, tc = -1;
            for (int i = 0; i < ev.Count; i++)
            {
                object c = ev[i], s = Inner(c, "Source"), t = Inner(c, "Target");
                if (s == cmp && EvId(c, "SourceEvent") == EV_ONTRUE)
                {
                    if (EvId(c, "TargetEvent") == EV_SKIP) throw new Exception("already in the graph");
                    if (sc < 0) sc = i;
                }
                if (tc < 0 && EvId(c, "TargetEvent") == EV_SKIP && t != null && t.GetType().Name == "MusicStateControlEntityData") tc = i;
            }
            if (sc < 0 || tc < 0) throw new Exception("connections: OnTrue #" + sc + ", skip #" + tc);
            App.Log("meetup: OnTrue #" + sc + ", skip #" + tc + ", connections " + ev.Count);
            return new[] { sc, tc, ev.Count };
        }
        catch (Exception e) { App.Log("WARNING meetup fix skipped: " + e.Message); return null; }
    }
    // Пропуск катсцены (1.0.6, TEST_SKIP 22.11 — «работает»; вошел в TEST_PRELOAD). Перезапуск куска B после пропуска — калитка EventGate
    // (у игры [273]: Out -> LegacySound 0xae5611b2 = кусок B с метки), в нее идет RaceStartCountdown. У 23 тейковеров и 13 дрифтов отсчета нет
    // (UseStartCountdown = False) -> перезапуска нет -> песня шла с места пропуска. +2 связи: InProgress (0xb5d4d6ea) -> калитка.In
    // (без отсчета перезапуск на «поехал») и калитка.Out -> калитка.Close (пропускает одно событие: в гонке с отсчетом InProgress уже не пройдет).
    const uint EV_INPROGRESS = 0xb5d4d6ea, EV_GATE_IN = 0x00597302, EV_GATE_OUT = 0x0b87df4b, EV_GATE_CLOSE = 0x0cac8853, EV_RESTART_B = 0xae5611b2;
    class LConn { public int Sc, Tc; public uint Sev, Tev; public string What; }
    static List<LConn> SkipConns(EbxAsset a)
    {
        var r = new List<LConn>();
        try
        {
            var ev = ((IList)PG(a.RootObject, "EventConnections")).Cast<object>().ToList();
            var gates = ev.Where(c => EvId(c, "TargetEvent") == EV_RESTART_B && Inner(c, "Source") != null && Inner(c, "Source").GetType().Name == "EventGateEntityData")
                          .Select(c => Inner(c, "Source")).Distinct().ToList();
            if (gates.Count != 1) throw new Exception("gate found " + gates.Count);
            object gate = gates[0];
            Func<Func<object, bool>, int> first = f => ev.FindIndex(c => f(c));
            int sIn = first(c => EvId(c, "SourceEvent") == EV_INPROGRESS && Inner(c, "Source") != null && Inner(c, "Source").GetType().Name == "InterfaceDescriptorData");
            int tIn = first(c => Inner(c, "Target") == gate && EvId(c, "TargetEvent") == EV_GATE_IN);
            int sOut = first(c => Inner(c, "Source") == gate && EvId(c, "SourceEvent") == EV_GATE_OUT);
            int tClose = first(c => Inner(c, "Target") == gate && EvId(c, "TargetEvent") == EV_GATE_CLOSE);
            if (sIn < 0 || tIn < 0 || sOut < 0 || tClose < 0) throw new Exception("connections: InProgress #" + sIn + ", gate.In #" + tIn + ", gate.Out #" + sOut + ", gate.Close #" + tClose);
            if (ev.Any(c => Inner(c, "Source") == Inner(ev[sIn], "Source") && EvId(c, "SourceEvent") == EV_INPROGRESS && Inner(c, "Target") == gate)) throw new Exception("already in the graph");
            r.Add(new LConn { Sc = sIn, Sev = EV_INPROGRESS, Tc = tIn, Tev = EV_GATE_IN, What = "skip: InProgress -> gate" });
            r.Add(new LConn { Sc = sOut, Sev = EV_GATE_OUT, Tc = tClose, Tev = EV_GATE_CLOSE, What = "skip: gate.Out -> gate.Close" });
            App.Log("skip: InProgress #" + sIn + ", gate.In #" + tIn + ", gate.Out #" + sOut + ", gate.Close #" + tClose);
        }
        catch (Exception e) { App.Log("WARNING skip fix skipped: " + e.Message); r.Clear(); }
        return r;
    }
    // все дописываемые связи логики: митап + пропуск катсцены
    static List<LConn> LogicConns(EbxAsset a)
    {
        var r = new List<LConn>();
        int[] meet = MeetupConns(a);
        if (meet != null) r.Add(new LConn { Sc = meet[0], Sev = EV_ONTRUE, Tc = meet[1], Tev = EV_SKIP, What = "meetup" });
        r.AddRange(SkipConns(a));
        return r;
    }
    // граф из мода читается Frosty; связей больше на adds.Count; новые (в конце, по порядку) = Source связи Sc . Sev -> Target связи Tc . Tev
    static void LogicCheck(byte[] data, int count, List<LConn> adds)
    {
        EbxAsset a; using (var er = EbxReader.CreateReader(new MemoryStream(data), Frosty.Core.App.FileSystemManager, true)) a = er.ReadAsset<EbxAsset>();
        var ev = (IList)PG(a.RootObject, "EventConnections");
        if (ev.Count != count + adds.Count) throw new Exception("check: connections " + ev.Count + " != " + (count + adds.Count));
        for (int j = 0; j < adds.Count; j++)
        {
            object c = ev[count + j], s = Inner(c, "Source"), t = Inner(c, "Target");
            if (s == null || t == null || s != Inner(ev[adds[j].Sc], "Source") || t != Inner(ev[adds[j].Tc], "Target") || EvId(c, "SourceEvent") != adds[j].Sev || EvId(c, "TargetEvent") != adds[j].Tev)
                throw new Exception("check: new connection " + j + " is not " + adds[j].What);
        }
        int mi = adds.FindIndex(x => x.What == "meetup");
        if (mi >= 0)
        {
            object m = ev[count + mi];
            if (Inner(m, "Source") != MeetupCompare(a) || Inner(m, "Target").GetType().Name != "MusicStateControlEntityData") throw new Exception("check: new connection is not meetup -> skip");
        }
        App.Log("logic check: ok, connections " + ev.Count + " (" + string.Join(", ", adds.Select(x => x.What)) + ")");
    }

    static IList TrackList(EbxAsset a)
    {
        object ctl = a.Objects.First(o => o.GetType().GetProperty("MusicTrackInfoArray") != null);
        return (IList)ctl.GetType().GetProperty("MusicTrackInfoArray").GetValue(ctl);
    }

    static object AppendTrack(IList list, string template, string name, int num, string title, string artist)
    {
        object src = null;
        foreach (object t in list) if (Str(t, "TrackEnumName") == template) src = t;
        if (src == null) throw new UserError("gameChanged", "no track " + template);
        Type ty = src.GetType();
        object nt = Activator.CreateInstance(ty);
        foreach (var pi in ty.GetProperties()) if (pi.CanWrite && pi.GetIndexParameters().Length == 0) pi.SetValue(nt, pi.GetValue(src));
        SetStr(nt, "TrackEnumName", name); SetStr(nt, "TitleId", title); SetStr(nt, "ArtistId", artist);
        ty.GetProperty("TrackEnumInt").SetValue(nt, num);
        ty.GetProperty("IsDirectlySelectable").SetValue(nt, true);
        list.Add(nt);
        return nt;
    }

    static Dictionary<Guid, string> artByGuid;
    static string ArtName(object t)
    {
        try
        {
            object o = t.GetType().GetProperty("AlbumArt").GetValue(t);
            if (!(o is PointerRef)) return null;
            var p = (PointerRef)o;
            if (p.Type != PointerRefType.External) return null;
            if (artByGuid == null)
            {
                artByGuid = new Dictionary<Guid, string>();
                foreach (EbxAssetEntry ae in am.EnumerateEbx().Where(x => x.Name.ToLowerInvariant().StartsWith("ui/textures/albumart/")).ToList())
                    try { artByGuid[am.GetEbx(ae).FileGuid] = ae.Name; } catch { }
            }
            string n; return artByGuid.TryGetValue(p.External.FileGuid, out n) ? n : null;
        }
        catch (Exception ex) { App.Log("track cover: " + ex.Message); return null; }
    }

    static string Str(object o, string prop) { object v = o.GetType().GetProperty(prop).GetValue(o); return v == null ? "" : v.ToString(); }
    static void SetStr(object o, string prop, string val)
    {
        var pi = o.GetType().GetProperty(prop);
        pi.SetValue(o, pi.PropertyType == typeof(string) ? (object)val : Activator.CreateInstance(pi.PropertyType, new object[] { val }));
    }
    static int EnumVal(object o, string prop) { return Convert.ToInt32(o.GetType().GetProperty(prop).GetValue(o)); }
    static void SetEnumInt(object o, string prop, int v) { var pi = o.GetType().GetProperty(prop); pi.SetValue(o, Enum.ToObject(pi.PropertyType, v)); }

    // дубль ассета обложки (EBX + RES + чанк) со своими пикселями — проверено в игре (songlogic / addsong)
    static Tuple<Guid, Guid> Cover(string srcArt, string newArt, byte[] pix)
    {
        EbxAssetEntry srcE = am.GetEbxEntry(srcArt);
        if (srcE == null) throw new UserError("gameChanged", "no " + srcArt);
        EbxAsset tex = am.GetEbx(srcE);
        tex.SetFileGuid(Guid.NewGuid());
        dynamic troot = tex.RootObject;
        troot.Name = newArt;
        AssetClassGuid cg = new AssetClassGuid(Utils.GenerateDeterministicGuid(tex.Objects, (Type)troot.GetType(), tex.FileGuid), -1);
        troot.SetInstanceGuid(cg);
        ResAssetEntry srcR = am.GetResEntry((ulong)troot.Resource);
        Texture t = am.GetResAs<Texture>(srcR);
        ChunkAssetEntry srcC = am.GetChunkEntry(t.ChunkId);
        if (pix.Length != t.MipSizes[0]) throw new Exception("cover: " + pix.Length + " != " + t.MipSizes[0]);
        EbxAssetEntry newE = am.AddEbx(newArt, tex, srcE.Bundles.ToArray());
        t.AssetNameHash = (uint)Utils.HashString(newArt, true);
        Guid newChunk = am.AddChunk(pix, null, t, srcC.Bundles.ToArray());
        ChunkAssetEntry newC = am.GetChunkEntry(newChunk);
        newC.AddedSuperBundles.AddRange(srcC.SuperBundles);
        t.ChunkId = newChunk;
        ResAssetEntry newR = am.AddRes(newArt, ResourceType.Texture, srcR.ResMeta, t.SaveBytes(), srcR.Bundles.ToArray());
        troot.Resource = newR.ResRid;
        newR.LinkAsset(newC); newE.LinkAsset(newR);
        foreach (var lst in new[] { newE.AddedBundles, newR.AddedBundles, newC.AddedSuperBundles })
        { var u = lst.Distinct().ToList(); lst.Clear(); lst.AddRange(u); }
        am.ModifyEbx(newArt, tex);
        return Tuple.Create(tex.FileGuid, cg.ExportedGuid);
    }
}

class Lg : ILogger
{
    public void Log(string t, params object[] v) { }
    public void LogWarning(string t, params object[] v) { App.Log("frosty WARN " + t); }
    public void LogError(string t, params object[] v) { App.Log("frosty ERR " + t); }
}
