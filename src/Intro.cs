// Intro.cs — своя песня на заставке игры (1.0.6, 24.11.2026; тест v4 в игре — Ваня: «вот теперь работает»).
// Заставка = ролик cinematics/_raw_videos/hype_video_4k/hype_video_1080_vp9 (MovieTexture2Asset, webm VP9 1080p + Vorbis 48 кГц, 54,48 с, Lavf56),
// A$AP Rocky — Shittin' Me вшит в его звуковую дорожку (с 15,0 с; до этого — звуки логотипа).
// Сборка (= tools/unbound-reader/webm_zvuk.py mux + movieaw): заголовок и видео-блоки игры байт в байт, звук — свой Vorbis (кодирует окно,
// wasm-media-encoders = libvorbis 1.3.7, как ffmpeg), SimpleBlock без BlockGroup / CodecDelay (как у игры), кластеры по границам оригинала,
// Cues / SeekHead пересчитаны. Ассет — как у Alternate Waves (Nexus 340): потоки пустые, HasAssetFrameInfo = False, ChunkSize = размер файла.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

static class Intro
{
    public const string ASSET = "cinematics/_raw_videos/hype_video_4k/hype_video_1080_vp9";
    public const double LEN = 54.479;   // длина ролика, с

    // ---------------- EBML ----------------
    class El { public long Id; public int Pos, Hdr; public long Size; public int Data { get { return Pos + Hdr; } } public int End { get { return Data + (int)Size; } } }
    static long Vint(byte[] d, int p, bool mask, out int len)
    {
        int b = d[p]; len = 1; int m = 0x80;
        while (len <= 8 && (b & m) == 0) { len++; m >>= 1; }
        if (len > 8) throw new Exception("webm: bad vint at " + p);
        long v = mask ? (b & (m - 1)) : b;
        for (int i = 1; i < len; i++) v = (v << 8) | d[p + i];
        return v;
    }
    static List<El> Elems(byte[] d, int p, int end)
    {
        var r = new List<El>();
        while (p < end)
        {
            int l1, l2; long id = Vint(d, p, false, out l1), size = Vint(d, p + l1, true, out l2);
            if (size == (1L << (7 * l2)) - 1) size = end - (p + l1 + l2);   // неизвестный размер — до конца родителя
            r.Add(new El { Id = id, Pos = p, Hdr = l1 + l2, Size = size }); p += l1 + l2 + (int)size;
        }
        return r;
    }
    static byte[] Sub(byte[] d, int o, int n) { var r = new byte[n]; Buffer.BlockCopy(d, o, r, 0, n); return r; }
    static byte[] Raw(byte[] d, El e) { return Sub(d, e.Pos, e.Hdr + (int)e.Size); }
    static byte[] Pay(byte[] d, El e) { return Sub(d, e.Data, (int)e.Size); }
    static long UInt(byte[] d, El e) { long v = 0; for (int i = 0; i < e.Size; i++) v = (v << 8) | d[e.Data + i]; return v; }
    static byte[] IdB(long id) { int n = 1; while (n < 8 && (id >> (8 * n)) != 0) n++; var r = new byte[n]; for (int i = 0; i < n; i++) r[i] = (byte)(id >> (8 * (n - 1 - i))); return r; }
    static byte[] SzB(long n, int fix = 0)
    {
        int l = fix;
        if (l == 0) { l = 1; while (l < 8 && n >= (1L << (7 * l)) - 1) l++; }
        if (n >= (1L << (7 * l)) - 1) throw new Exception("webm: size " + n + " in " + l);
        var r = new byte[l]; long v = n | (1L << (7 * l));
        for (int i = 0; i < l; i++) r[i] = (byte)(v >> (8 * (l - 1 - i)));
        return r;
    }
    static byte[] E(long id, byte[] pay, int fix = 0) { return Cat(IdB(id), SzB(pay.Length, fix), pay); }
    static byte[] U(long id, long v) { int n = 1; while (n < 8 && (v >> (8 * n)) != 0) n++; var b = new byte[n]; for (int i = 0; i < n; i++) b[i] = (byte)(v >> (8 * (n - 1 - i))); return E(id, b); }
    static byte[] U8(long id, long v) { var b = new byte[8]; for (int i = 0; i < 8; i++) b[i] = (byte)(v >> (8 * (7 - i))); return E(id, b); }
    static byte[] Cat(params byte[][] a) { var ms = new MemoryStream(); foreach (var x in a) ms.Write(x, 0, x.Length); return ms.ToArray(); }

    const long SEG = 0x18538067, SEEKHEAD = 0x114D9B74, VOID = 0xEC, INFO = 0x1549A966, TRACKS = 0x1654AE6B, ENTRY = 0xAE, CLUSTER = 0x1F43B675, CUES = 0x1C53BB6B;
    const long SB = 0xA3, BG = 0xA0, BLK = 0xA1, TC = 0xE7, CPRIV = 0x63A2, TNUM = 0xD7, TTYPE = 0x83;

    class Blk { public int Track; public long Time; public byte[] Payload; public byte Flags; public byte[] Raw; public int Cluster; }
    class Webm { public byte[] D; public El Ebml, Seg; public List<El> Kids; public List<Blk> Blocks; public int VTrack = -1, ATrack = -1; }

    static Webm Parse(byte[] d)
    {
        var w = new Webm { D = d };
        var top = Elems(d, 0, d.Length);
        w.Ebml = top[0]; w.Seg = top.First(e => e.Id == SEG);
        w.Kids = Elems(d, w.Seg.Data, w.Seg.End);
        var tr = w.Kids.First(k => k.Id == TRACKS);
        foreach (var t in Elems(d, tr.Data, tr.End))
        {
            var ch = Elems(d, t.Data, t.End);
            int num = (int)UInt(d, ch.First(c => c.Id == TNUM)), typ = (int)UInt(d, ch.First(c => c.Id == TTYPE));
            if (typ == 1) w.VTrack = num; if (typ == 2) w.ATrack = num;
        }
        w.Blocks = new List<Blk>(); int ci = -1;
        foreach (var k in w.Kids)
        {
            if (k.Id != CLUSTER) continue;
            ci++; long ctc = 0;
            foreach (var c in Elems(d, k.Data, k.End))
            {
                if (c.Id == TC) ctc = UInt(d, c);
                else if (c.Id == SB || c.Id == BG)
                {
                    El b = c.Id == SB ? c : Elems(d, c.Data, c.End).First(x => x.Id == BLK);
                    int lt; int track = (int)Vint(d, b.Data, true, out lt);
                    short rel = (short)((d[b.Data + lt] << 8) | d[b.Data + lt + 1]); byte fl = d[b.Data + lt + 2];
                    if ((fl & 0x06) != 0) throw new Exception("webm: lacing");
                    w.Blocks.Add(new Blk { Track = track, Time = ctc + rel, Payload = Sub(d, b.Data + lt + 3, (int)(b.End - (b.Data + lt + 3))), Flags = fl, Raw = Raw(d, c), Cluster = ci });
                }
            }
        }
        if (w.VTrack < 0 || w.ATrack < 0) throw new Exception("webm: no video / audio track");
        return w;
    }

    // ---------------- Ogg Vorbis (выход окна) -> пакеты и время ----------------
    public static List<byte[]> OggPackets(byte[] o)
    {
        var r = new List<byte[]>(); var cur = new MemoryStream(); int p = 0; uint serial = 0; bool first = true;
        while (p < o.Length)
        {
            if (p + 27 > o.Length || o[p] != 'O' || o[p + 1] != 'g' || o[p + 2] != 'g' || o[p + 3] != 'S') throw new Exception("ogg: no page at " + p);
            uint sn = BitConverter.ToUInt32(o, p + 14);
            if (first) { serial = sn; first = false; } else if (sn != serial) throw new Exception("ogg: second stream");
            int ns = o[p + 26], q = p + 27 + ns;
            for (int i = 0; i < ns; i++)
            {
                int l = o[p + 27 + i];
                cur.Write(o, q, l); q += l;
                if (l < 255) { r.Add(cur.ToArray()); cur = new MemoryStream(); }
            }
            p = q;
        }
        if (cur.Length > 0) r.Add(cur.ToArray());
        if (r.Count < 4 || r[0][0] != 1 || r[1][0] != 3 || r[2][0] != 5) throw new Exception("ogg: not Vorbis");
        return r;
    }

    // длительность каждого звукового пакета в сэмплах (как ffmpeg vorbis_parser: (предыдущий блок + текущий) / 4; режимы — с конца setup-заголовка)
    static int[] Durations(List<byte[]> pk, int from)
    {
        byte[] id = pk[0], setup = pk[2];
        int bs0 = 1 << (id[28] & 0xF), bs1 = 1 << (id[28] >> 4);
        var rev = setup.Reverse().ToArray(); long total = rev.Length * 8L;
        Func<long, int, long> bits = (pos, n) => { long v = 0; for (int i = 0; i < n; i++) { long b = pos + i; v = (v << 1) | (long)((rev[b >> 3] >> (7 - (int)(b & 7))) & 1); } return v; };
        long p = 0; while (p < total && bits(p, 1) == 0) p++;
        if (p >= total) throw new Exception("vorbis: no framing bit");
        long framing = ++p; int count = 0, last = 0;
        while (total - p >= 97)
        {
            if (bits(p, 8) > 63 || bits(p + 8, 16) != 0 || bits(p + 24, 16) != 0) break;
            p += 41; count++;
            if (count > 64) break;
            if (bits(p, 6) + 1 == count) last = count;
        }
        if (last == 0) throw new Exception("vorbis: modes not found");
        var flag = new bool[last]; p = framing;
        for (int i = last - 1; i >= 0; i--) { p += 40; flag[i] = bits(p, 1) == 1; p++; }
        int mbits = 0; while ((1 << mbits) < last) mbits++;
        var r = new int[pk.Count - from]; int prev = bs0;   // как ffmpeg: до первого пакета — короткий блок (оригинал игры: 0, 3, 15, 27 мс)
        for (int k = from; k < pk.Count; k++)
        {
            byte[] a = pk[k];
            if (a.Length == 0 || (a[0] & 1) != 0) throw new Exception("vorbis: packet " + k + " is not audio");
            int mode = last == 1 ? 0 : (a[0] >> 1) & ((1 << mbits) - 1);
            int bs = flag[mode] ? bs1 : bs0;
            r[k - from] = (prev + bs) / 4; prev = bs;
        }
        return r;
    }

    static byte[] Lace(int n) { var r = new byte[n / 255 + 1]; for (int i = 0; i < n / 255; i++) r[i] = 255; r[r.Length - 1] = (byte)(n % 255); return r; }
    // CodecPrivate Vorbis в Matroska: 2, длины первых двух заголовков (Xiph), три заголовка подряд
    static byte[] CodecPrivate(List<byte[]> pk) { return Cat(new byte[] { 2 }, Lace(pk[0].Length), Lace(pk[1].Length), pk[0], pk[1], pk[2]); }

    // звук Ogg -> (время мс, пакет) — время начала сэмплов пакета, округлено до мс
    static List<Tuple<long, byte[]>> AudioBlocks(byte[] ogg, out byte[] cpriv)
    {
        var pk = OggPackets(ogg); cpriv = CodecPrivate(pk);
        int[] dur = Durations(pk, 3); var r = new List<Tuple<long, byte[]>>(); long s = 0;
        for (int k = 3; k < pk.Count; k++) { r.Add(Tuple.Create((long)Math.Round(s * 1000.0 / 48000, MidpointRounding.AwayFromZero), pk[k])); s += dur[k - 3]; }
        return r;
    }

    // ---------------- сборка: ролик игры + свой звук ----------------
    public static byte[] Mux(byte[] orig, byte[] ogg)
    {
        var w = Parse(orig); byte[] d = w.D;
        byte[] acp; var na = AudioBlocks(ogg, out acp);
        byte aflag = w.Blocks.First(b => b.Track == w.ATrack).Flags;
        // Tracks: видео как есть, у звука новый CodecPrivate (длины 8 байт — как у Lavf56 в оригинале)
        var tracks = w.Kids.First(k => k.Id == TRACKS); var ms = new MemoryStream();
        foreach (var t in Elems(d, tracks.Data, tracks.End))
        {
            var ch = Elems(d, t.Data, t.End);
            if (!ch.Any(c => c.Id == TTYPE && UInt(d, c) == 2)) { var raw = Raw(d, t); ms.Write(raw, 0, raw.Length); continue; }
            var pay = Cat(ch.Select(c => c.Id == CPRIV ? E(CPRIV, acp) : Raw(d, c)).ToArray());
            var en = E(ENTRY, pay, 8); ms.Write(en, 0, en.Length);
        }
        byte[] tracksB = E(TRACKS, ms.ToArray(), 8);
        var info = w.Kids.First(k => k.Id == INFO); byte[] infoB = Raw(d, info);
        // кластеры: границы и Timecode оригинала, видео байт в байт, звук — свои SimpleBlock
        var cls = w.Kids.Where(k => k.Id == CLUSTER).ToList();
        var ctc = cls.Select(k => { var tce = Elems(d, k.Data, k.End).First(c => c.Id == TC); return Tuple.Create(UInt(d, tce), Raw(d, tce)); }).ToList();
        var vids = w.Blocks.Where(b => b.Track == w.VTrack).ToList();
        int ai = 0; var clOut = new List<byte[]>(); var vpos = new Dictionary<Tuple<int, long>, Tuple<int, int>>();
        for (int i = 0; i < cls.Count; i++)
        {
            long nxt = i + 1 < cls.Count ? ctc[i + 1].Item1 : long.MaxValue;
            var items = vids.Where(b => b.Cluster == i).Select(b => Tuple.Create(b.Time, 0, b.Raw)).ToList();
            while (ai < na.Count && na[ai].Item1 < nxt)
            {
                long rel = na[ai].Item1 - ctc[i].Item1;
                if (rel < short.MinValue || rel > short.MaxValue) throw new Exception("webm: timecode " + rel);
                var sbb = Cat(new byte[] { (byte)(0x80 | w.ATrack), (byte)(rel >> 8), (byte)rel, aflag }, na[ai].Item2);
                items.Add(Tuple.Create(na[ai].Item1, 1, E(SB, sbb))); ai++;
            }
            items = items.OrderBy(x => x.Item1).ThenBy(x => x.Item2).ToList();
            var pay = new MemoryStream(); pay.Write(ctc[i].Item2, 0, ctc[i].Item2.Length); int bn = 0;
            foreach (var it in items)
            {
                bn++;
                if (it.Item2 == 0) { var key = Tuple.Create(i, it.Item1); if (!vpos.ContainsKey(key)) vpos[key] = Tuple.Create((int)pay.Length, bn); }
                pay.Write(it.Item3, 0, it.Item3.Length);
            }
            clOut.Add(E(CLUSTER, pay.ToArray(), 8));
        }
        if (ai != na.Count) throw new Exception("webm: sound longer than video (" + (na.Count - ai) + " blocks)");
        // SeekHead (позиции 8 байт) + Void до места Info оригинала + Info + Tracks + кластеры + Cues
        var sh = w.Kids.First(k => k.Id == SEEKHEAD);
        var seekIds = Elems(d, sh.Data, sh.End).Select(s => Pay(d, Elems(d, s.Data, s.End).First(x => x.Id == 0x53AB))).ToList();
        Func<Dictionary<long, long>, byte[]> seekhead = pos => E(SEEKHEAD, Cat(seekIds.Select(s =>
        {
            long sid = 0; foreach (byte x in s) sid = (sid << 8) | x; long at; pos.TryGetValue(sid, out at);
            return E(0x4DBB, Cat(E(0x53AB, s), U8(0x53AC, at)));
        }).ToArray()));
        int shLen = seekhead(new Dictionary<long, long>()).Length;
        int infoAt = info.Pos - w.Seg.Data, voidLen = infoAt - shLen; if (voidLen < 3) voidLen = 0;
        byte[] head = Cat(voidLen > 0 ? E(VOID, new byte[voidLen - 3], 2) : new byte[0], infoB, tracksB);
        var clStart = new List<long>(); long pp = shLen + head.Length;
        foreach (var c in clOut) { clStart.Add(pp); pp += c.Length; }
        long cuesAt = pp;
        var cues = w.Kids.First(k => k.Id == CUES); var ccl = new Dictionary<int, int>(); for (int i = 0; i < cls.Count; i++) ccl[cls[i].Pos - w.Seg.Data] = i;
        var cueMs = new MemoryStream();
        foreach (var cp in Elems(d, cues.Data, cues.End))
        {
            long ctime = 0; var tps = new List<Dictionary<long, long>>();
            foreach (var x in Elems(d, cp.Data, cp.End))
            {
                if (x.Id == 0xB3) ctime = UInt(d, x);
                else if (x.Id == 0xB7) tps.Add(Elems(d, x.Data, x.End).ToDictionary(y => y.Id, y => UInt(d, y)));
            }
            var q = new MemoryStream(); var t0 = U(0xB3, ctime); q.Write(t0, 0, t0.Length);
            foreach (var f in tps)
            {
                int ci = ccl[(int)f[0xF1]]; Tuple<int, int> rp; vpos.TryGetValue(Tuple.Create(ci, ctime), out rp);
                var z = Cat(U(0xF7, f[0xF7]), U(0xF1, clStart[ci]), f.ContainsKey(0xF0) && rp != null ? U(0xF0, rp.Item1) : new byte[0], f.ContainsKey(0x5378) && rp != null ? U(0x5378, rp.Item2) : new byte[0]);
                var tp = E(0xB7, z); q.Write(tp, 0, tp.Length);
            }
            var pt = E(0xBB, q.ToArray()); cueMs.Write(pt, 0, pt.Length);
        }
        byte[] cuesB = E(CUES, cueMs.ToArray(), 8);
        var posMap = new Dictionary<long, long> { { INFO, infoAt }, { TRACKS, infoAt + infoB.Length }, { CUES, cuesAt } };
        if (cls.Count > 0) posMap[CLUSTER] = clStart[0];
        var bodyAll = new MemoryStream();
        foreach (var part in new[] { seekhead(posMap), head }) bodyAll.Write(part, 0, part.Length);
        foreach (var c in clOut) bodyAll.Write(c, 0, c.Length);
        bodyAll.Write(cuesB, 0, cuesB.Length);
        byte[] body = bodyAll.ToArray();
        byte[] res = Cat(Raw(d, w.Ebml), IdB(SEG), SzB(body.Length, 8), body);
        App.Log("intro mux: " + res.Length + " B, clusters " + clOut.Count + ", video blocks " + vids.Count + ", sound blocks " + na.Count + ", CodecPrivate " + acp.Length + " B");
        return res;
    }

    // звук ролика игры отдельным webm (для окна: звуки логотипа 0–15 с в режиме «только вместо A$AP», прослушка) — заголовок, Info, дорожка звука, его блоки
    public static byte[] AudioOnly(byte[] orig)
    {
        var w = Parse(orig); byte[] d = w.D;
        var tracks = w.Kids.First(k => k.Id == TRACKS);
        var at = Elems(d, tracks.Data, tracks.End).First(t => Elems(d, t.Data, t.End).Any(c => c.Id == TTYPE && UInt(d, c) == 2));
        var info = w.Kids.First(k => k.Id == INFO);
        var ms = new MemoryStream(); var hd = Cat(Raw(d, info), E(TRACKS, Raw(d, at))); ms.Write(hd, 0, hd.Length);
        foreach (var g in w.Blocks.Where(b => b.Track == w.ATrack).GroupBy(b => b.Cluster))
        {
            var cl = w.Kids.Where(k => k.Id == CLUSTER).ElementAt(g.Key);
            var tce = Raw(d, Elems(d, cl.Data, cl.End).First(c => c.Id == TC));
            var c2 = E(CLUSTER, Cat(new[] { tce }.Concat(g.Select(b => b.Raw)).ToArray())); ms.Write(c2, 0, c2.Length);
        }
        byte[] body = ms.ToArray();
        return Cat(Raw(d, w.Ebml), IdB(SEG), SzB(body.Length, 8), body);
    }

    // разбор заголовков Vorbis на самом ролике игры: времена его пакетов, пересчитанные нашим счетом, против записанных в файле -> {блоков, макс. расхождение мс}
    public static long[] SelfTest(byte[] orig)
    {
        var w = Parse(orig); byte[] d = w.D;
        var tracks = w.Kids.First(k => k.Id == TRACKS);
        var at = Elems(d, tracks.Data, tracks.End).First(t => Elems(d, t.Data, t.End).Any(c => c.Id == TTYPE && UInt(d, c) == 2));
        byte[] cp = Pay(d, Elems(d, at.Data, at.End).First(c => c.Id == CPRIV));
        if (cp[0] != 2) throw new Exception("vorbis: CodecPrivate");
        int p = 1; var len = new int[2];
        for (int i = 0; i < 2; i++) { while (cp[p] == 255) { len[i] += 255; p++; } len[i] += cp[p++]; }
        var pk = new List<byte[]> { Sub(cp, p, len[0]), Sub(cp, p + len[0], len[1]), Sub(cp, p + len[0] + len[1], cp.Length - p - len[0] - len[1]) };
        var ab = w.Blocks.Where(b => b.Track == w.ATrack).ToList(); pk.AddRange(ab.Select(b => b.Payload));
        int[] dur = Durations(pk, 3); long s = 0, worst = 0;
        for (int i = 0; i < ab.Count; i++) { long t = (long)Math.Round(s * 1000.0 / 48000, MidpointRounding.AwayFromZero); worst = Math.Max(worst, Math.Abs(t - ab[i].Time)); s += dur[i]; }
        return new[] { ab.Count, worst };
    }

    // ---------------- проверка готового webm: видео = игра байт в байт, звук = наши пакеты ----------------
    public static void Check(byte[] orig, byte[] made, byte[] ogg)
    {
        var a = Parse(orig); var b = Parse(made);
        var va = a.Blocks.Where(x => x.Track == a.VTrack).ToList(); var vb = b.Blocks.Where(x => x.Track == b.VTrack).ToList();
        if (va.Count != vb.Count) throw new Exception("intro check: video blocks " + vb.Count + " != " + va.Count);
        for (int i = 0; i < va.Count; i++) if (va[i].Time != vb[i].Time || !va[i].Raw.SequenceEqual(vb[i].Raw)) throw new Exception("intro check: video block " + i);
        byte[] cp; var na = AudioBlocks(ogg, out cp); var ab = b.Blocks.Where(x => x.Track == b.ATrack).ToList();
        if (ab.Count != na.Count) throw new Exception("intro check: sound blocks " + ab.Count + " != " + na.Count);
        for (int i = 0; i < na.Count; i++) if (ab[i].Time != na[i].Item1 || !ab[i].Payload.SequenceEqual(na[i].Item2)) throw new Exception("intro check: sound block " + i);
        App.Log("intro check: video " + vb.Count + " blocks = game, sound " + ab.Count + " blocks = ours");
    }
}
