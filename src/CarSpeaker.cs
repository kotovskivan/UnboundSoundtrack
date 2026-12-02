// Музыка в городе (02.12.2026, Deck Вани: «игра установлена заново, а по умолчанию в городе нет музыки»).
// Настройка игры «Car Speaker Mode» = GstAudio.CarSpeakerModeEnum в <Документы>\Need For Speed(TM) Unbound\settings\PROFILEOPTIONS_profile:
// 0 Never / 1 Dynamic (по умолчанию у новой установки) / 2 Always. При Dynamic свободная езда играет свой банк игры (audio/music/freedrivedynamic),
// а не список треков, куда мод кладет песни, — в городе тишина (и с треками игры). Гараж и заезды от настройки не зависят.
// Проверено на Deck 02.12: мод + Dynamic — тишина; тот же мод + Always — песни в городе (запись звука, сходство 0,9).
// Правка данных логики (FreedriveMusicMode = 2 в pf_music_logic) не помогла — поэтому программа ставит Always в сам файл настроек игры:
// только когда игра закрыта (запущенная игра перепишет файл при выходе), копия файла до — рядом (.before-unbound-soundtrack, один раз).
// Windows — «Документы» пользователя; SteamOS / Linux — префикс Proton игры (compatdata/1846380/pfx/drive_c/users/steamuser/Documents/...).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

static class CarSpeaker
{
    const string KEY = "GstAudio.CarSpeakerModeEnum", ALWAYS = "2";

    public static string SettingsFile(string game)
    {
        string docs;
        if (Lx.Wine)
        {
            string pfx = Lx.GamePrefix(game); if (pfx == null) return null;
            docs = Path.Combine(pfx, "drive_c", "users", "steamuser", "Documents");
        }
        else docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        return Path.Combine(docs, "Need For Speed(TM) Unbound", "settings", "PROFILEOPTIONS_profile");
    }

    // "set" — поставили Always; "ok" — уже стояло; "running" — игра запущена, не трогали; "noFile" — игру еще не запускали (файла нет); "error"
    public static string Always(string game)
    {
        try
        {
            string f = SettingsFile(game);
            if (f == null || !File.Exists(f)) { App.Log("car speaker: no game settings file " + (f ?? "(no prefix)") + " - the game was not started yet"); return "noFile"; }
            var enc = Encoding.GetEncoding(28591);   // файл ASCII; байты как есть
            string t = File.ReadAllText(f, enc);
            string nl = t.Contains("\r\n") ? "\r\n" : "\n";
            var lines = new List<string>(t.Split(new[] { nl }, StringSplitOptions.None));
            int i = lines.FindIndex(l => l.StartsWith(KEY + " ", StringComparison.Ordinal));
            string cur = i >= 0 ? lines[i].Substring(KEY.Length + 1).Trim() : null;
            if (cur == ALWAYS) { App.Log("car speaker: already Always in " + f); return "ok"; }
            if (GameRunning()) { App.Log("car speaker: the game is running - not changed (" + (cur ?? "none") + ")"); return "running"; }
            string bak = f + ".before-unbound-soundtrack";
            if (!File.Exists(bak)) File.Copy(f, bak);
            if (i >= 0) lines[i] = KEY + " " + ALWAYS;
            else { int at = lines.Count > 0 && lines[lines.Count - 1] == "" ? lines.Count - 1 : lines.Count; lines.Insert(at, KEY + " " + ALWAYS); }
            string tmp = f + ".tmp";
            File.WriteAllText(tmp, string.Join(nl, lines), enc); File.Copy(tmp, f, true); File.Delete(tmp);
            App.Log("car speaker: " + (cur ?? "none") + " -> " + ALWAYS + " (Always) in " + f + ", copy before: " + bak);
            return "set";
        }
        catch (Exception e) { App.Log("car speaker: " + e.Message); return "error"; }
    }

    // игра запущена? Windows — процесс; Wine — /proc (как Lx.GameRunning, там private): процесс игры или Wine ее префикса
    static bool GameRunning()
    {
        try
        {
            if (!Lx.Wine) return Process.GetProcessesByName("NeedForSpeedUnbound").Length > 0 || Process.GetProcessesByName("NeedForSpeedUnboundTrial").Length > 0;
            foreach (string d in Directory.GetDirectories(@"Z:\proc"))
            {
                string n = Path.GetFileName(d); if (n.Length == 0 || !char.IsDigit(n[0])) continue;
                string cl;
                try { using (var s = new FileStream(Path.Combine(d, "cmdline"), FileMode.Open, FileAccess.Read)) using (var r = new StreamReader(s, Encoding.UTF8)) cl = r.ReadToEnd(); } catch { continue; }
                if (cl.IndexOf("NeedForSpeedUnbound", StringComparison.OrdinalIgnoreCase) >= 0 || cl.Contains("compatdata/" + Lx.AppId + "/")) return true;
            }
        }
        catch { }
        return false;
    }
}
