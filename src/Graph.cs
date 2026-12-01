// Граф музыки без писателя Frosty (15.11.2026).
// EbxWriterRiff (FrostySdk, форк HarGabt 1.0.7) портит массивы структур с выравниванием 1: перед данными не остается места под счетчик,
// его затирают соседи. В графе audio/music/logic/exc_music_control так пропадает SamplerNodeData.Plugins у 12 из 13 проигрывателей,
// даже без единой правки, — и в игре молчит музыка погони (Ваня, 15.11; после подмены графа — «Заиграла музыка погони»).
// Поэтому: граф = байты игры + свои банки в ReferencedData корня (владелец — узел WaveSwitcherNodeData, как у ev02) и в WaveSwitcherNodeData.Waves.
// Frosty по-прежнему пишет граф в мод (ресурс, бандлы, зависимости), а после записи данные этого ресурса в .fbmod подменяются нашими байтами.
// Формат RIFF EBX (разобран 15.11): EBXD — данные (с 0x20), указатель = int32 от адреса поля + 4 нулевых байта, все места указателей — в EFIX ptr;
// импорт = (номер << 1) | 1 (+ 4 нуля), места — в EFIX impoff; массив — счетчик u32 за 4 байта до данных, список массивов — в EBXX.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using FrostySdk;
using FrostySdk.IO;

static class GraphPatch
{
    class Arr { public int Off, Count; public byte[] Rest; }

    static int I32(byte[] b, int o) { return BitConverter.ToInt32(b, o); }
    static byte[] Sub(byte[] b, int o, int n) { var r = new byte[n]; Buffer.BlockCopy(b, o, r, 0, n); return r; }
    static void Tag(byte[] b, int o, string t) { if (Encoding.ASCII.GetString(b, o, 4) != t) throw new Exception("graph: no " + t + " at " + o); }
    static List<int> RList(byte[] b, ref int p) { int n = I32(b, p); p += 4; var v = new List<int>(n); for (int i = 0; i < n; i++) v.Add(I32(b, p + 4 * i)); p += 4 * n; return v; }

    // байты графа из игры + свои банки (FileGuid, Guid корня банка) -> новые байты графа
    public static byte[] Patch(byte[] b, IList<Tuple<Guid, Guid>> banks)
    {
        if (Encoding.ASCII.GetString(b, 0, 4) != "RIFF" || Encoding.ASCII.GetString(b, 8, 4) != "EBX\0") throw new Exception("graph: not RIFF EBX");
        Tag(b, 12, "EBXD");
        const int B = 0x20;
        int dsz = I32(b, 16), pend = 20 + dsz - B;
        byte[] pay = Sub(b, B, pend);
        int o = (20 + dsz + 1) & ~1; Tag(b, o, "EFIX"); int fsz = I32(b, o + 4), f0 = o + 8;   // RIFF: блок нечетной длины добит нулем (22.11)
        o = f0 + fsz; Tag(b, o, "EBXX"); int xsz = I32(b, o + 4), x0 = o + 8;
        byte[] tail = Sub(b, x0 + xsz, b.Length - (x0 + xsz));
        // EFIX
        int p = f0;
        byte[] part = Sub(b, p, 16); p += 16;
        int ntg = I32(b, p); p += 4; byte[] tg = Sub(b, p, 16 * ntg); p += 16 * ntg;
        int nsig = I32(b, p); p += 4; byte[] sig = Sub(b, p, 4 * nsig); p += 4 * nsig;
        int exp = I32(b, p); p += 4;
        List<int> dc = RList(b, ref p), ptr0 = RList(b, ref p), res = RList(b, ref p);
        int nimp = I32(b, p); p += 4; var imp = new List<byte[]>(); for (int i = 0; i < nimp; i++) { imp.Add(Sub(b, p, 32)); p += 32; }
        List<int> impoff0 = RList(b, ref p), typeoff = RList(b, ref p);
        int arrOff = I32(b, p), boxOff = I32(b, p + 4), strOff = I32(b, p + 8); p += 12;
        byte[] etail = Sub(b, p, f0 + fsz - p);   // у игры 4 нуля в конце EFIX
        if (!(etail.Length == 0 || (etail.Length == 4 && etail.All(x => x == 0)))) throw new Exception("graph: EFIX tail " + etail.Length);
        // EBXX
        int na = I32(b, x0), nb = I32(b, x0 + 4);
        var arrs = new List<Arr>();
        for (int i = 0; i < na; i++) { int q = x0 + 8 + 16 * i; arrs.Add(new Arr { Off = I32(b, q), Count = I32(b, q + 4), Rest = Sub(b, q + 8, 8) }); }
        byte[] boxs = Sub(b, x0 + 8 + 16 * na, xsz - 8 - 16 * na);
        if (nb != 0 || boxOff != strOff || res.Count != 0 || typeoff.Count != 0) throw new Exception("graph: layout not as in 1.0.8.2549");
        var P = new HashSet<int>(ptr0); var I = new HashSet<int>(impoff0);
        Func<string, int> impIdx = fg => { Guid g = new Guid(fg); for (int k = 0; k < imp.Count; k++) if (new Guid(Sub(imp[k], 0, 16)) == g) return k; throw new Exception("graph: no import " + fg); };
        int ev01 = impIdx("b26f98ca-bc72-11ea-ba5b-a8c72fc53543"), ev02 = impIdx("bff5b511-22c3-11ed-9f7c-c9c18c0b87f8"), cred = impIdx("d821d62f-2491-11ed-be06-fc1b0bfeb41d");
        Func<int, int> enc = k => (k << 1) | 1;
        // ReferencedData корня: поле корня -> массив SoundDataReference {указатель-владелец, импорт банка}
        int root = dc[0], rdf = -1; Arr rda = null;
        foreach (int fp in ptr0.OrderBy(x => x))
        {
            if (fp < root || fp >= root + 0x80) continue;
            int t = fp + I32(pay, fp);
            foreach (var a in arrs)
                if (a.Off == t && a.Count >= 3 && Enumerable.Range(0, a.Count).All(k => I.Contains(t + 16 * k + 8) && P.Contains(t + 16 * k))) { rdf = fp; rda = a; }
        }
        if (rda == null) throw new Exception("graph: ReferencedData not found");
        // Waves: массив импортов [ev01, ev02, титры]
        var was = arrs.Where(a => a.Count == 3 && I32(pay, a.Off) == enc(ev01) && I32(pay, a.Off + 8) == enc(ev02) && I32(pay, a.Off + 16) == enc(cred)
                                  && Enumerable.Range(0, 3).All(k => I.Contains(a.Off + 8 * k))).ToList();
        if (was.Count != 1) throw new Exception("graph: Waves found " + was.Count);
        Arr wa = was[0];
        var wfs = ptr0.Where(fp => fp + I32(pay, fp) == wa.Off).ToList();
        if (wfs.Count != 1) throw new Exception("graph: Waves field found " + wfs.Count);
        int wf = wfs[0];
        int owner = -1;
        for (int k = 0; k < rda.Count; k++) if (I32(pay, rda.Off + 16 * k + 8) == enc(ev02)) owner = rda.Off + 16 * k + I32(pay, rda.Off + 16 * k);
        int nxt = dc.Where(d => d > owner).DefaultIfEmpty(arrOff).Min();
        if (owner < 0 || !dc.Contains(owner) || !(owner < wf && wf < nxt)) throw new Exception("graph: WaveSwitcherNodeData not found");
        // новые импорты
        var newk = new List<int>();
        foreach (var bk in banks) { imp.Add(bk.Item1.ToByteArray().Concat(bk.Item2.ToByteArray()).ToArray()); newk.Add(imp.Count - 1); }
        // новые массивы — в конец области массивов (перед строками): счетчик за 4 байта до данных, данные по 8
        int S = strOff; if (S > pend) throw new Exception("graph: strings");
        var ins = new MemoryStream(); int pos = S;
        Func<int, int, int> place = (count, len) =>
        {
            int d = (pos + 4 + 7) & ~7;
            ins.Write(new byte[d - 4 - pos], 0, d - 4 - pos); ins.Write(BitConverter.GetBytes(count), 0, 4); ins.Write(new byte[len], 0, len);
            pos = d + len; return d;
        };
        int nrd = rda.Count + banks.Count, nw = wa.Count + banks.Count;
        int rdNew = place(nrd, 16 * nrd), wNew = place(nw, 8 * nw);
        int pad = ((pos + 15) & ~15) - pos; ins.Write(new byte[pad], 0, pad); pos += pad;
        int delta = pos - S;
        byte[] np = new byte[pend + delta];
        Buffer.BlockCopy(pay, 0, np, 0, S); ins.ToArray().CopyTo(np, S); Buffer.BlockCopy(pay, S, np, S + delta, pend - S);
        Action<int, int> put = (at, v) => { BitConverter.GetBytes(v).CopyTo(np, at); BitConverter.GetBytes(0).CopyTo(np, at + 4); };
        for (int k = 0; k < rda.Count; k++)
        {
            int so = rda.Off + 16 * k, no = rdNew + 16 * k;
            put(no, (so + I32(pay, so)) - no); put(no + 8, I32(pay, so + 8));
            P.Remove(so); P.Add(no); I.Remove(so + 8); I.Add(no + 8);
        }
        for (int j = 0; j < newk.Count; j++) { int no = rdNew + 16 * (rda.Count + j); put(no, owner - no); put(no + 8, enc(newk[j])); P.Add(no); I.Add(no + 8); }
        for (int k = 0; k < wa.Count; k++) { int so = wa.Off + 8 * k, no = wNew + 8 * k; put(no, I32(pay, so)); I.Remove(so); I.Add(no); }
        for (int j = 0; j < newk.Count; j++) { int no = wNew + 8 * (wa.Count + j); put(no, enc(newk[j])); I.Add(no); }
        put(rdf, rdNew - rdf); put(wf, wNew - wf);
        foreach (int fp in ptr0)   // указатели в строки (за точкой вставки) — сдвиг
        {
            if (fp >= S) throw new Exception("graph: pointer after strings");
            if (fp == rdf || fp == wf) continue;
            if (fp + I32(pay, fp) >= S) put(fp, I32(pay, fp) + delta);
        }
        arrs.Remove(rda); arrs.Remove(wa);
        arrs.Add(new Arr { Off = rdNew, Count = nrd, Rest = rda.Rest }); arrs.Add(new Arr { Off = wNew, Count = nw, Rest = wa.Rest });
        for (int i = 1; i < arrs.Count; i++) if (arrs[i].Off < arrs[i - 1].Off) throw new Exception("graph: EBXX order");
        boxOff += delta; strOff += delta;
        // сборка
        var e = new MemoryStream(); var ew = new BinaryWriter(e);
        ew.Write(part); ew.Write(ntg); ew.Write(tg); ew.Write(nsig); ew.Write(sig); ew.Write(exp);
        foreach (var l in new[] { dc, P.OrderBy(x => x).ToList(), res }) { ew.Write(l.Count); foreach (int v in l) ew.Write(v); }
        ew.Write(imp.Count); foreach (var x in imp) ew.Write(x);
        foreach (var l in new[] { I.OrderBy(x => x).ToList(), typeoff }) { ew.Write(l.Count); foreach (int v in l) ew.Write(v); }
        ew.Write(arrOff); ew.Write(boxOff); ew.Write(strOff); ew.Write(etail); ew.Flush();
        byte[] efx = e.ToArray();
        var x2 = new MemoryStream(); var xw = new BinaryWriter(x2);
        xw.Write(arrs.Count); xw.Write(0); foreach (var a in arrs) { xw.Write(a.Off); xw.Write(a.Count); xw.Write(a.Rest); } xw.Write(boxs); xw.Flush();
        byte[] ebxx = x2.ToArray();
        var outS = new MemoryStream(); var w = new BinaryWriter(outS);
        w.Write(Encoding.ASCII.GetBytes("EBX\0EBXD")); w.Write(12 + np.Length); w.Write(new byte[12]); w.Write(np);
        if (outS.Length % 2 != 0) w.Write((byte)0);   // RIFF: EBXD нечетной длины добить нулем перед EFIX (22.11)
        w.Write(Encoding.ASCII.GetBytes("EFIX")); w.Write(efx.Length); w.Write(efx);
        if (outS.Length % 2 != 0) w.Write((byte)0);
        w.Write(Encoding.ASCII.GetBytes("EBXX")); w.Write(ebxx.Length); w.Write(ebxx); w.Write(tail); w.Flush();
        byte[] body = outS.ToArray();
        var full = new MemoryStream(); var fw = new BinaryWriter(full);
        fw.Write(Encoding.ASCII.GetBytes("RIFF")); fw.Write(body.Length); fw.Write(body); fw.Flush();
        App.Log("graph patch: payload " + pend + " -> " + np.Length + " B, banks +" + banks.Count + ", pointers " + P.Count + ", imports " + imp.Count);
        return full.ToArray();
    }

    // данные одного EBX в готовом .fbmod -> наши байты (на месте: новые данные в конец файла, запись таблицы данных, sha1 и size ресурса)
    // возвращает откат (старые запись таблицы, sha1 / size и длина файла) — на случай, если проверка после подмены не пройдет
    public static Action ReplaceInMod(string modPath, string name, byte[] raw)
    {
        Frosty.Core.Mod.BaseModResource res; long dataOffset; int dataCount; byte[] oldData;
        using (Stream s = File.OpenRead(modPath))
        {
            var r = new Frosty.Core.IO.FrostyModReader(s);
            if (!r.IsValid) throw new Exception("mod: not valid");
            r.ReadModDetails();
            var all = r.ReadResources();
            var hits = all.Where(x => x.Type == Frosty.Core.Mod.ModResourceType.Ebx && string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)).ToList();
            if (hits.Count != 1) throw new Exception("mod: " + name + " found " + hits.Count);
            res = hits[0];
            if (all.Count(x => x.ResourceIndex == res.ResourceIndex) != 1) throw new Exception("mod: data index shared");
            var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            dataOffset = (long)typeof(Frosty.Core.IO.FrostyModReader).GetField("dataOffset", bf).GetValue(r);
            dataCount = (int)typeof(Frosty.Core.IO.FrostyModReader).GetField("dataCount", bf).GetValue(r);
            oldData = r.GetResourceData(res);
        }
        long tablePos = dataOffset + (long)res.ResourceIndex * 16, dataStart = dataOffset + (long)dataCount * 16;
        byte[] head;
        using (var fs = File.OpenRead(modPath))
        {
            var br = new BinaryReader(fs); fs.Position = tablePos; long off = br.ReadInt64(), size = br.ReadInt64();
            fs.Position = dataStart + off; if (!br.ReadBytes((int)size).SequenceEqual(oldData)) throw new Exception("mod: data table not as expected");
            head = new byte[(int)dataOffset]; fs.Position = 0; if (fs.Read(head, 0, head.Length) != head.Length) throw new Exception("mod: short header");
        }
        // как Frosty: sha1 ресурса — от сжатых данных, size — несжатый размер
        string st = res.Sha1.ToString();
        if (st != Utils.GenerateSha1(oldData).ToString()) throw new Exception("mod: sha1 rule");
        byte[] plain; using (var cr = new CasReader(new MemoryStream(oldData), null)) plain = cr.Read();
        if (res.Size != plain.Length) throw new Exception("mod: size rule");
        byte[] nd = Utils.CompressFile(raw);
        byte[] back; using (var cr = new CasReader(new MemoryStream(nd), null)) back = cr.Read();
        if (!back.SequenceEqual(raw)) throw new Exception("mod: compress roundtrip");
        byte[] key = Encoding.ASCII.GetBytes(res.Name + "\0").Concat(Hex(st)).ToArray();
        var at = new List<int>();
        for (int i = 0; i + key.Length <= head.Length; i++) { int k = 0; while (k < key.Length && head[i + k] == key[k]) k++; if (k == key.Length) at.Add(i); }
        if (at.Count != 1) throw new Exception("mod: resource header found " + at.Count);
        int shaPos = at[0] + res.Name.Length + 1;
        if (BitConverter.ToInt64(head, shaPos + 20) != res.Size) throw new Exception("mod: size field");
        long oldLen = new FileInfo(modPath).Length;
        byte[] oldTab = new byte[16], oldSha = Sub(head, shaPos, 28);
        using (var fs = File.OpenRead(modPath)) { fs.Position = tablePos; fs.Read(oldTab, 0, 16); }
        Action undo = () =>
        {
            using (var fs = new FileStream(modPath, FileMode.Open, FileAccess.ReadWrite))
            { fs.Position = tablePos; fs.Write(oldTab, 0, 16); fs.Position = shaPos; fs.Write(oldSha, 0, 28); fs.SetLength(oldLen); }
            App.Log("mod: " + name + " restored (Frosty graph)");
        };
        using (var fs = new FileStream(modPath, FileMode.Open, FileAccess.ReadWrite))
        {
            var bw = new BinaryWriter(fs);
            long newOff = fs.Length - dataStart;
            fs.Position = fs.Length; bw.Write(nd); bw.Flush();                     // сначала данные: упало дальше — мод остается прежним
            fs.Position = tablePos; bw.Write(newOff); bw.Write((long)nd.Length);
            fs.Position = shaPos; bw.Write(Hex(Utils.GenerateSha1(nd).ToString())); bw.Write((long)raw.Length); bw.Flush();
        }
        App.Log("mod: " + name + " replaced (" + plain.Length + " -> " + raw.Length + " B)");
        return undo;
    }

    static byte[] Hex(string h) { h = h.Replace("-", ""); var b = new byte[h.Length / 2]; for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(h.Substring(2 * i, 2), 16); return b; }

    // данные одного EBX из .fbmod (распакованные)
    public static byte[] ModEbx(string modPath, string name)
    {
        using (Stream s = File.OpenRead(modPath))
        {
            var r = new Frosty.Core.IO.FrostyModReader(s); r.ReadModDetails();
            var e = r.ReadResources().First(x => x.Type == Frosty.Core.Mod.ModResourceType.Ebx && string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
            using (var cr = new CasReader(new MemoryStream(r.GetResourceData(e)), null)) return cr.Read();
        }
    }

    // 1.0.6 (22.11, тест Вани в игре — «работает»): одна новая EventConnection в граф логики, побайтно (= tools/unbound-reader/evpatch.py).
    // Source — как у связи номер sc (ее SourceEvent должен быть sev), Target — как у связи tc (ее TargetEvent = tev); новая: Source.sev -> Target.tev.
    // EventConnection в файле — 32 Б: указатель Source, указатель Target, TargetType u32, TargetEvent u32, SourceEvent u32, 4 нуля.
    // Массив корня перекладывается в конец области массивов — перед boxed-значениями (старый остается мертвыми байтами, как в Patch);
    // boxed и строки сдвигаются: указатели на них, таблица boxed в EBXX, смещения box / str в EFIX. Указатель внутри boxed (CString -> строка)
    // едет вместе с целью: значение то же, меняется место в списке ptr.
    public static byte[] AddEvent(byte[] b, int count, int sc, uint sev, int tc, uint tev)
    {
        const int ES = 32;
        if (Encoding.ASCII.GetString(b, 0, 4) != "RIFF" || Encoding.ASCII.GetString(b, 8, 4) != "EBX\0") throw new Exception("logic: not RIFF EBX");
        Tag(b, 12, "EBXD");
        const int B = 0x20;
        int dsz = I32(b, 16), pend = 20 + dsz - B;
        byte[] pay = Sub(b, B, pend);
        int o = (20 + dsz + 1) & ~1; Tag(b, o, "EFIX"); int fsz = I32(b, o + 4), f0 = o + 8;   // RIFF: блок нечетной длины добит нулем
        o = f0 + fsz; Tag(b, o, "EBXX"); int xsz = I32(b, o + 4), x0 = o + 8;
        if (x0 + xsz != b.Length) throw new Exception("logic: bytes after EBXX");
        int p = f0;
        byte[] part = Sub(b, p, 16); p += 16;
        int ntg = I32(b, p); p += 4; byte[] tg = Sub(b, p, 16 * ntg); p += 16 * ntg;
        int nsig = I32(b, p); p += 4; byte[] sig = Sub(b, p, 4 * nsig); p += 4 * nsig;
        int exp = I32(b, p); p += 4;
        List<int> dc = RList(b, ref p), ptr0 = RList(b, ref p), res = RList(b, ref p);
        int nimp = I32(b, p); p += 4; byte[] imp = Sub(b, p, 32 * nimp); p += 32 * nimp;
        List<int> impoff = RList(b, ref p), typeoff = RList(b, ref p);
        int arrOff = I32(b, p), boxOff = I32(b, p + 4), strOff = I32(b, p + 8); p += 12;
        byte[] etail = Sub(b, p, f0 + fsz - p);
        if (!(etail.Length == 0 || (etail.Length == 4 && etail.All(x => x == 0)))) throw new Exception("logic: EFIX tail " + etail.Length);
        int na = I32(b, x0), nb = I32(b, x0 + 4);
        if (8 + 16 * (na + nb) != xsz || res.Count != 0) throw new Exception("logic: layout");
        var arrs = new List<Arr>();
        for (int i = 0; i < na; i++) { int q = x0 + 8 + 16 * i; arrs.Add(new Arr { Off = I32(b, q), Count = I32(b, q + 4), Rest = Sub(b, q + 8, 8) }); }
        var boxs = new List<Arr>();
        for (int i = 0; i < nb; i++) { int q = x0 + 8 + 16 * (na + i); boxs.Add(new Arr { Off = I32(b, q), Count = I32(b, q + 4), Rest = Sub(b, q + 8, 8) }); }
        var P = new HashSet<int>(ptr0);
        Func<int, int> abs = at => at + I32(pay, at);
        Func<int, int, uint> U = (at, k) => BitConverter.ToUInt32(pay, at + k);
        // EventConnections: поле корня -> массив из count элементов по 32 Б, указатели на +0 и +8, TargetType малый, хвост нулевой
        int root = dc[0], ecf = -1; Arr ea = null;
        foreach (int fp in ptr0.OrderBy(x => x))
        {
            if (fp < root || fp >= root + 0x80) continue;
            int t = abs(fp);
            foreach (var a in arrs)
                if (a.Off == t && a.Count == count && Enumerable.Range(0, a.Count).All(k => P.Contains(t + ES * k) && P.Contains(t + ES * k + 8) && U(t + ES * k, 16) < 8 && U(t + ES * k, 28) == 0))
                { if (ea != null) throw new Exception("logic: EventConnections twice"); ecf = fp; ea = a; }
        }
        if (ea == null) throw new Exception("logic: EventConnections not found");
        int n0 = ea.Count; Func<int, int> el = k => ea.Off + ES * k;
        if (sc < 0 || sc >= n0 || tc < 0 || tc >= n0) throw new Exception("logic: connection index");
        if (U(el(sc), 24) != sev) throw new Exception("logic: source event " + U(el(sc), 24).ToString("x8"));
        if (U(el(tc), 20) != tev) throw new Exception("logic: target event " + U(el(tc), 20).ToString("x8"));
        int sObj = abs(el(sc)), tObj = abs(el(tc) + 8); uint tt = U(el(tc), 16);
        if (!dc.Contains(sObj) || !dc.Contains(tObj)) throw new Exception("logic: source / target not objects");
        for (int k = 0; k < n0; k++)
            if (abs(el(k)) == sObj && abs(el(k) + 8) == tObj && U(el(k), 20) == tev && U(el(k), 24) == sev) throw new Exception("logic: connection already there");
        // вставка перед boxed (= конец области массивов)
        int X = boxOff;
        if (!(arrOff <= X && X <= strOff && strOff <= pend) || arrs.Any(a => a.Off >= X) || dc.Any(d => d >= X)) throw new Exception("logic: regions");
        if (impoff.Any(v => v >= X) || typeoff.Any(v => v >= X)) throw new Exception("logic: import / type field after arrays");
        var far = ptr0.Where(fp => fp >= X).ToList();
        if (far.Any(fp => abs(fp) < X)) throw new Exception("logic: pointer from boxed back into arrays");
        int nn = n0 + 1, d0 = (X + 4 + 15) & ~15, end = d0 + ES * nn, delta = ((end + 15) & ~15) - X;
        byte[] np = new byte[pend + delta];
        Buffer.BlockCopy(pay, 0, np, 0, X); Buffer.BlockCopy(pay, X, np, X + delta, pend - X);
        BitConverter.GetBytes(nn).CopyTo(np, d0 - 4);
        Action<int, int> put = (at, v) => { BitConverter.GetBytes(v).CopyTo(np, at); BitConverter.GetBytes(0).CopyTo(np, at + 4); };
        int moved = 0;
        foreach (int fp in ptr0) if (fp < X && fp != ecf && abs(fp) >= X) { put(fp, I32(pay, fp) + delta); moved++; }
        foreach (int fp in far) { P.Remove(fp); P.Add(fp + delta); }
        for (int k = 0; k < n0; k++)
        {
            int so = el(k), no = d0 + ES * k;
            put(no, abs(so) - no); put(no + 8, abs(so + 8) - (no + 8));
            Buffer.BlockCopy(pay, so + 16, np, no + 16, 16);
            P.Remove(so); P.Remove(so + 8); P.Add(no); P.Add(no + 8);
        }
        int nw = d0 + ES * n0;
        put(nw, sObj - nw); put(nw + 8, tObj - (nw + 8));
        BitConverter.GetBytes(tt).CopyTo(np, nw + 16); BitConverter.GetBytes(tev).CopyTo(np, nw + 20); BitConverter.GetBytes(sev).CopyTo(np, nw + 24); BitConverter.GetBytes(0).CopyTo(np, nw + 28);
        P.Add(nw); P.Add(nw + 8);
        put(ecf, d0 - ecf);
        arrs.Remove(ea); arrs.Add(new Arr { Off = d0, Count = nn, Rest = ea.Rest });
        for (int i = 1; i < arrs.Count; i++) if (arrs[i].Off < arrs[i - 1].Off) throw new Exception("logic: EBXX order");
        foreach (var x in boxs) { if (x.Off < X) throw new Exception("logic: boxed before arrays end"); x.Off += delta; }
        boxOff += delta; strOff += delta;
        // сборка (как Patch)
        var e = new MemoryStream(); var ew = new BinaryWriter(e);
        ew.Write(part); ew.Write(ntg); ew.Write(tg); ew.Write(nsig); ew.Write(sig); ew.Write(exp);
        foreach (var l in new[] { dc, P.OrderBy(x => x).ToList(), res }) { ew.Write(l.Count); foreach (int v in l) ew.Write(v); }
        ew.Write(nimp); ew.Write(imp);
        foreach (var l in new[] { impoff, typeoff }) { ew.Write(l.Count); foreach (int v in l) ew.Write(v); }
        ew.Write(arrOff); ew.Write(boxOff); ew.Write(strOff); ew.Write(etail); ew.Flush();
        byte[] efx = e.ToArray();
        var x2 = new MemoryStream(); var xw = new BinaryWriter(x2);
        xw.Write(arrs.Count); xw.Write(boxs.Count);
        foreach (var a in arrs.Concat(boxs)) { xw.Write(a.Off); xw.Write(a.Count); xw.Write(a.Rest); }
        xw.Flush();
        byte[] ebxx = x2.ToArray();
        var outS = new MemoryStream(); var w = new BinaryWriter(outS);
        w.Write(Encoding.ASCII.GetBytes("EBX\0EBXD")); w.Write(12 + np.Length); w.Write(new byte[12]); w.Write(np);
        if (outS.Length % 2 != 0) w.Write((byte)0);   // RIFF: EBXD нечетной длины добить нулем перед EFIX
        w.Write(Encoding.ASCII.GetBytes("EFIX")); w.Write(efx.Length); w.Write(efx);
        if (outS.Length % 2 != 0) w.Write((byte)0);
        w.Write(Encoding.ASCII.GetBytes("EBXX")); w.Write(ebxx.Length); w.Write(ebxx); w.Flush();
        byte[] body = outS.ToArray();
        var full = new MemoryStream(); var fw = new BinaryWriter(full);
        fw.Write(Encoding.ASCII.GetBytes("RIFF")); fw.Write(body.Length); fw.Write(body); fw.Flush();
        App.Log("logic patch: EventConnections " + n0 + " -> " + nn + " (#" + sc + " source ." + sev.ToString("x8") + " -> #" + tc + " target ." + tev.ToString("x8") + "), payload " + pend + " -> " + np.Length + " B, moved " + moved);
        return full.ToArray();
    }

    // ---------- 1.0.6: предзагрузка и затухания в exc_music_control (22.11, TEST_PRELOAD в игре — «прелоад помог … пропал рассинхрон») ----------
    // Побайтно, размер файла не меняется (= tools/unbound-reader/portpatch.py и fpatch.py). Объект — номер как в дампе (порядок EFIX), граф игры 1.0.8.2549.
    // Порт узла (AudioGraphNodePort) = 8 Б: float UnconnectedValue, u16 ValueIndex, u8 IsConnected, u8 0. Провод = общий ValueIndex:
    // подключить порт = номер ячейки выхода + IsConnected 1.
    // Голос куска B [731] / [785]: Buffer <- тот же CaseTrigger, что запускает голос ([253] VI201 / [684] VI208), Delay 0 -> 1,0 с:
    // голос сначала подгружает песню и звучит через 1,0 с после события (кусок B поэтому на 1,0 с раньше — Audio.B_LEAD).
    // Затухание старого голоса при перезапуске после пропуска [410] / [416]: 0,2 -> 1,0 с — догасает ровно к старту нового.
    // 24.11 (Ваня «давай»): кусок B выбирает [516] и из банков игры -> треки игры тоже звучали бы на 1 с позже. Смещение старта куска B (селектор [229],
    // ветка case 0 = запись [100], Input не подключен) 0 -> B_LEAD: голос начинает кусок с 1-й секунды -> дроп на 20,45 с после события у всех.
    // Clean (FADE_CLEAN, 22.11 — ЖДЕТ ПРОВЕРКИ ВАНИ 24.11; не подтвердится — false): предзагрузка у всех 3 пар (+ город [30]/[506], «следующая песня» / митап
    // [484]/[604]) и все 14 затуханий наших пар = 1,0 с — старая уходит в ноль ровно к старту новой (против «пробки» при переключении).
    public static bool Clean = true;
    const int SAMPLER_SIZE = 0xf0, PORT_DELAY = 0x80, PORT_BUFFER = 0xc0;   // смещения портов SamplerNodeData (сверено portpatch.py check: 262 порта, 0 расхождений)
    const int SELENTRY_SIZE = 0x38, SELENTRY_INPUT = 0x18, SELENTRY_CASE = 0x20, OFFSET_CASE0 = 100;   // ValueSelectorEntry: порт Input, float CaseValue
    static readonly int[][] PortsB = { new[] { 731, 201 }, new[] { 785, 208 } };   // {проигрыватель, ячейка события}
    static readonly int[][] PortsOther = { new[] { 30, 156 }, new[] { 506, 155 }, new[] { 484, 182 }, new[] { 604, 181 } };
    public static int[][] PreloadPorts { get { return Clean ? PortsB.Concat(PortsOther).ToArray() : PortsB; } }
    static readonly float[][] FadesB = { new[] { 410f, 0.2f, 1.0f }, new[] { 416f, 0.2f, 1.0f } };   // {объект, было, стало}
    static readonly float[][] FadesClean = { new[] { 410f, 0.2f, 1f }, new[] { 416f, 0.2f, 1f }, new[] { 3f, 3f, 1f }, new[] { 163f, 3f, 1f }, new[] { 735f, 0.3f, 1f }, new[] { 633f, 0.3f, 1f },
        new[] { 172f, 1.5f, 1f }, new[] { 241f, 1.5f, 1f }, new[] { 637f, 3f, 1f }, new[] { 782f, 3f, 1f }, new[] { 727f, 0.2f, 1f }, new[] { 158f, 0.2f, 1f }, new[] { 498f, 3f, 1f }, new[] { 75f, 3f, 1f } };
    static float[][] Fades { get { return Clean ? FadesClean : FadesB; } }
    // 24.11 (Ваня в игре: тейковер после пропуска — «как будто с резкого обрывка» -> тест атаки 2 с: «вход мягче, тайминг тот же, гонка ок»):
    // огибающие голосов куска B [108] / [467] (DiceAdsrNodeData, 0x78 Б) — атака A (порт +0x48, у игры 0, не подключен) -> ATTACK_B с.
    // Голос звучит через B_LEAD после запуска, атака идет с запуска -> слышно: вход ~на половине громкости и за ~1 с до полной. Запуск не задерживает.
    // Общая для гонки и тейковера, с пропуском и без (без пропуска — на вступлении за 19 с до дропа, не слышно).
    public const float ATTACK_B = 2.0f;
    const int ADSR_SIZE = 0x78, ADSR_TRIGGER = 0x20, ADSR_A = 0x48, ADSR_VALUE = 0x58;
    static readonly int[][] AdsrB = { new[] { 108, 201, 476 }, new[] { 467, 208, 473 } };   // {огибающая, ячейка Trigger, ячейка Value} — сверка, что это они
    public static byte[] Preload(byte[] src)
    {
        byte[] b = (byte[])src.Clone();
        if (Encoding.ASCII.GetString(b, 0, 4) != "RIFF" || Encoding.ASCII.GetString(b, 8, 4) != "EBX\0") throw new Exception("preload: not RIFF EBX");
        Tag(b, 12, "EBXD");
        const int B = 0x20;
        int dsz = I32(b, 16), pend = dsz - 12;
        int o = (20 + dsz + 1) & ~1; Tag(b, o, "EFIX");
        int p = o + 8 + 16;
        p += 4 + 16 * I32(b, p); p += 4 + 4 * I32(b, p); p += 4;
        List<int> dc = RList(b, ref p);
        var ends = dc.OrderBy(x => x).Concat(new[] { pend }).ToList();
        Func<int, int> start = k => { if (k < 0 || k >= dc.Count) throw new Exception("preload: no object [" + k + "]"); return dc[k]; };
        Func<int, int> end = k => ends.First(x => x > dc[k]);
        foreach (var pp in PreloadPorts)
        {
            int k = pp[0], s = start(k);
            if (end(k) - s != SAMPLER_SIZE) throw new Exception("preload: [" + k + "] size " + (end(k) - s) + ", not a sampler");
            int bu = B + s + PORT_BUFFER, de = B + s + PORT_DELAY;
            if (BitConverter.ToUInt16(b, bu + 4) != 0 || b[bu + 6] != 0 || b[bu + 7] != 0) throw new Exception("preload: [" + k + "].Buffer already connected");
            if (BitConverter.ToSingle(b, de) != 0f || b[de + 6] != 0) throw new Exception("preload: [" + k + "].Delay is " + BitConverter.ToSingle(b, de));
            BitConverter.GetBytes((ushort)pp[1]).CopyTo(b, bu + 4); b[bu + 6] = 1;
            BitConverter.GetBytes((float)Audio.B_LEAD).CopyTo(b, de);
        }
        foreach (var f in Fades)
        {
            int k = (int)f[0], s = start(k), e = end(k);
            byte[] old = BitConverter.GetBytes(f[1]);
            var hits = Enumerable.Range(s, Math.Max(0, e - s - 3)).Where(i => b[B + i] == old[0] && b[B + i + 1] == old[1] && b[B + i + 2] == old[2] && b[B + i + 3] == old[3]).ToList();
            if (hits.Count != 1) throw new Exception("preload: fade [" + k + "] " + f[1] + " found " + hits.Count);
            BitConverter.GetBytes(f[2]).CopyTo(b, B + hits[0]);
        }
        {
            int k = OFFSET_CASE0, s = start(k), a = B + s + SELENTRY_INPUT;
            if (end(k) - s != SELENTRY_SIZE) throw new Exception("preload: [" + k + "] size " + (end(k) - s) + ", not a selector entry");
            if (BitConverter.ToSingle(b, a) != 0f || BitConverter.ToUInt16(b, a + 4) != 0 || b[a + 6] != 0 || BitConverter.ToSingle(b, B + s + SELENTRY_CASE) != 0f) throw new Exception("preload: [" + k + "] is not offset case 0");
            BitConverter.GetBytes((float)Audio.B_LEAD).CopyTo(b, a);
        }
        foreach (var ad in AdsrB)
        {
            int k = ad[0], s = start(k), a = B + s + ADSR_A;
            if (end(k) - s != ADSR_SIZE) throw new Exception("preload: [" + k + "] size " + (end(k) - s) + ", not an envelope");
            Func<int, int, bool> wired = (off, vi) => BitConverter.ToUInt16(b, B + s + off + 4) == vi && b[B + s + off + 6] == 1;
            if (!wired(ADSR_TRIGGER, ad[1]) || !wired(ADSR_VALUE, ad[2])) throw new Exception("preload: [" + k + "] is not the start voice envelope");
            for (int i = 0; i < 8; i++) if (b[a + i] != 0) throw new Exception("preload: [" + k + "].A is not 0 / connected");
            BitConverter.GetBytes(ATTACK_B).CopyTo(b, a);
        }
        App.Log("graph preload: " + string.Join(", ", PreloadPorts.Select(x => "[" + x[0] + "] Buffer <- " + x[1] + " Delay " + Audio.B_LEAD)) + "; offset [" + OFFSET_CASE0 + "] 0 -> " + Audio.B_LEAD
            + "; fades " + string.Join(", ", Fades.Select(x => "[" + x[0] + "] " + x[1] + " -> " + x[2]))
            + "; attack " + string.Join(", ", AdsrB.Select(x => "[" + x[0] + "]")) + " 0 -> " + ATTACK_B);
        return b;
    }
    // граф из мода (Frosty) — у голосов куска B Buffer подключен к своей ячейке и Delay = B_LEAD, у остальных проигрывателей Delay как у игры
    public static void PreloadCheck(EbxAsset got, EbxAsset was)
    {
        Func<EbxAsset, List<object>> smp = a => a.Objects.Where(x => x.GetType().Name == "SamplerNodeData").ToList();
        Func<object, string, object> port = (x, n) => x.GetType().GetProperty(n).GetValue(x);
        Func<object, string, object> fld = (x, n) => x.GetType().GetProperty(n).GetValue(x);
        var g = smp(got); var w = smp(was);
        if (g.Count != w.Count) throw new Exception("preload check: samplers " + g.Count + " != " + w.Count);
        var hit = new List<int>();
        for (int i = 0; i < g.Count; i++)
        {
            object gb = port(g[i], "Buffer"), gd = port(g[i], "Delay"), wd = port(w[i], "Delay");
            float dg = Convert.ToSingle(fld(gd, "UnconnectedValue")), dw = Convert.ToSingle(fld(wd, "UnconnectedValue"));
            if (Math.Abs(dg - dw) < 1e-6) continue;
            if (Math.Abs(dg - Audio.B_LEAD) > 1e-6 || !Convert.ToBoolean(fld(gb, "IsConnected"))) throw new Exception("preload check: sampler #" + i + " Delay " + dg);
            hit.Add(Convert.ToInt32(fld(gb, "ValueIndex")));
        }
        if (!hit.OrderBy(x => x).SequenceEqual(PreloadPorts.Select(x => x[1]).OrderBy(x => x))) throw new Exception("preload check: buffered voices " + string.Join(",", hit));
        Func<EbxAsset, List<object>> ent = a => a.Objects.Where(x => x.GetType().Name == "ValueSelectorEntry").ToList();
        var ge = ent(got); var we = ent(was); int off = 0;
        if (ge.Count != we.Count) throw new Exception("preload check: selector entries " + ge.Count + " != " + we.Count);
        for (int i = 0; i < ge.Count; i++)
        {
            float vg = Convert.ToSingle(fld(port(ge[i], "Input"), "UnconnectedValue")), vw = Convert.ToSingle(fld(port(we[i], "Input"), "UnconnectedValue"));
            if (Math.Abs(vg - vw) < 1e-6) continue;
            if (Math.Abs(vg - Audio.B_LEAD) > 1e-6 || Convert.ToSingle(fld(ge[i], "CaseValue")) != 0f) throw new Exception("preload check: selector entry #" + i + " " + vg);
            off++;
        }
        if (off != 1) throw new Exception("preload check: offset entries " + off);
        Func<EbxAsset, List<object>> env = a => a.Objects.Where(x => x.GetType().Name == "DiceAdsrNodeData").ToList();
        var gv = env(got); var wv = env(was); int att = 0;
        if (gv.Count != wv.Count) throw new Exception("preload check: envelopes " + gv.Count + " != " + wv.Count);
        for (int i = 0; i < gv.Count; i++)
        {
            float ag = Convert.ToSingle(fld(port(gv[i], "A"), "UnconnectedValue")), aw = Convert.ToSingle(fld(port(wv[i], "A"), "UnconnectedValue"));
            if (Math.Abs(ag - aw) < 1e-6) continue;
            if (Math.Abs(ag - ATTACK_B) > 1e-6 || Convert.ToBoolean(fld(port(gv[i], "A"), "IsConnected"))) throw new Exception("preload check: envelope #" + i + " A " + ag);
            att++;
        }
        if (att != AdsrB.Length) throw new Exception("preload check: envelopes with attack " + att);
        App.Log("preload check: ok, voices with Buffer + Delay " + Audio.B_LEAD + ": " + hit.Count + ", offset case 0 = " + Audio.B_LEAD + ", attack " + ATTACK_B + ": " + att);
    }

    // проверка мода: граф читается, банков в Waves сколько надо, у проигрывателей не меньше плагинов, чем у игры
    public static void Check(string modPath, string name, byte[] orig, int waves, bool preload)
    {
        byte[] data = null;
        using (Stream s = File.OpenRead(modPath))
        {
            var r = new Frosty.Core.IO.FrostyModReader(s); r.ReadModDetails();
            var e = r.ReadResources().First(x => x.Type == Frosty.Core.Mod.ModResourceType.Ebx && string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
            using (var cr = new CasReader(new MemoryStream(r.GetResourceData(e)), null)) data = cr.Read();
        }
        Func<byte[], EbxAsset> read = bytes => { using (var er = EbxReader.CreateReader(new MemoryStream(bytes), Frosty.Core.App.FileSystemManager, true)) return er.ReadAsset<EbxAsset>(); };
        Func<EbxAsset, int[]> plugins = a => a.Objects.Where(x => x.GetType().Name == "SamplerNodeData")
            .Select(x => ((System.Collections.IList)x.GetType().GetProperty("Plugins").GetValue(x)).Count).ToArray();
        EbxAsset got = read(data), was = read(orig);
        int[] pg = plugins(got), pw = plugins(was);
        if (pg.Length != pw.Length || pg.Where((n, i) => n < pw[i]).Any()) throw new Exception("mod check: Plugins lost (" + pg.Sum() + " of " + pw.Sum() + ")");
        object sw = got.Objects.First(x => x.GetType().Name == "WaveSwitcherNodeData");
        int wn = ((System.Collections.IList)sw.GetType().GetProperty("Waves").GetValue(sw)).Count;
        if (wn != waves) throw new Exception("mod check: Waves " + wn + " != " + waves);
        if (preload) PreloadCheck(got, was);
        App.Log("mod check: graph ok, samplers " + pg.Length + ", plugins " + pg.Sum() + ", banks in WaveSwitcherNodeData " + wn);
    }
}
