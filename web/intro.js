// intro.js — 1.0.6: своя песня на заставке игры (ролик перед лого, в нем A$AP Rocky — Shittin' Me с 15,0 с; до этого — звуки логотипа).
// Ваня 24.11: «либо полностью перебивать вставку, либо перебивать ее с песней асап роки и типо настроим ползунки».
// 24.11 (2) Ваня: «лучше сделать крутилки как у музыки… может человек хочет начать с другого места» — ползунки «откуда / затухание / граница / переход»
// заменены волной песни, как в редакторе песни: зеленый кусок = что прозвучит в ролике (тянуть), квадратики по краям — нарастание / переход (зеленый)
// и затухание (желтый): вправо / влево — дольше, вниз — тише (как ручки у музыки), метки GO песни и 0:15 ролика, зум / линейка / обзор,
// колесо — листать, Ctrl + колесо — зум, ← → — кусок на 0,1 с. Граница «песня с» — белая метка на полосе под видео. Громкость — ползунок + «Авто».
// 24.11 (3) Ваня: «почему цвета как у Heat?» — окно в цветах редактора песни Unbound (кислотный + желтый), место «Заставка» — оранжевый из палитры Unbound.
// Звук смешивается здесь (48 кГц стерео), кодируется в Vorbis wasm-media-encoders (vendor/, libvorbis 1.3.7 — как у ffmpeg) и уходит программе;
// программа вставляет его в ролик игры (src/Intro.cs, Worker «introBuild»). Видео и звук ролика окну дает извлечение (data/ui/intro/).
(() => {
  const SR = 48000, ASAP = 15.0, PPS = 200, Z_MIN = 3;
  document.head.insertAdjacentHTML("beforeend", `<style>
:root { --intro: #ff5a1f; }
.c-intro { --cc: var(--intro); }
.stats .intro-row { display: flex; align-items: baseline; width: 240px; cursor: pointer; }
.stats .intro-row:hover b, .stats .intro-row:focus-visible b { color: var(--intro); }
.stats .intro-row em { font-style: normal; margin-left: auto; padding-left: 10px; max-width: 128px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; color: var(--paper); text-transform: none; letter-spacing: .02em; }
.stats .intro-row em.none { color: var(--mute); }
.stats .intro-row:hover em, .stats .intro-row:focus-visible em { color: var(--intro); }
.stats .intro-row + .bar i { background: var(--intro); }
.dlg-intro .dlg-text { padding-right: 6px; max-height: 74vh; overflow-x: hidden; }
.it { display: grid; grid-template-columns: minmax(300px, 1.2fr) minmax(300px, 1fr); gap: 22px 30px; align-items: start; }
.it-lead { margin: 0 0 14px; color: #cfcfca; }
.it-vid { position: relative; aspect-ratio: 16 / 9; background: #000; border: 1px solid var(--line); overflow: hidden; }
.it-vid video { width: 100%; height: 100%; display: block; object-fit: cover; }
.it-play { position: absolute; left: 14px; bottom: 14px; border: 0; background: var(--acid); color: #0a0a0a; font: 700 14px var(--font); letter-spacing: .1em;
  text-transform: uppercase; padding: 9px 18px; transform: skewX(-12deg); cursor: pointer; }
.it-play:hover { background: #fff; }
.it-tl { position: relative; height: 22px; margin-top: 14px; background: rgba(255,255,255,.08); transform: skewX(-20deg); cursor: pointer; }
.it-tl i { position: absolute; top: 0; bottom: 0; display: block; }
.it-tl .logo { background: rgba(244,244,240,.3); }
.it-tl .song { background: var(--acid); }
.it-tl .asap { width: 2px; top: -6px; bottom: -6px; background: var(--sun); }
.it-tl .head { width: 2px; top: -4px; bottom: -4px; background: #fff; box-shadow: 0 0 6px #fff; pointer-events: none; }
.it-tl .bd { width: 8px; margin-left: -4px; top: -7px; bottom: -7px; background: #fff; box-shadow: 0 0 0 2px #0b0b0b; cursor: ew-resize; z-index: 1; }
.it-tl .bd:hover { background: var(--acid); }
.it-tlt { position: relative; height: 16px; margin-top: 7px; font-size: 12px; color: var(--mute); letter-spacing: .06em; }
.it-tlt span { position: absolute; top: 0; white-space: nowrap; }
.it-tlt .a { color: var(--sun); transform: translateX(-50%); }
.it-tlt .b { color: #fff; transform: translateX(-50%); background: rgba(0,0,0,.85); padding: 0 6px; display: none; z-index: 2; }
.it-leg { display: flex; align-items: center; gap: 18px; margin-top: 10px; font-size: 12px; color: var(--mute); letter-spacing: .06em; }
.it-leg span::before { content: ""; display: inline-block; width: 14px; height: 8px; margin-right: 7px; transform: skewX(-20deg); background: var(--c); }
.it-rs { margin-left: auto; border: 1px solid var(--line); background: transparent; color: var(--paper); font: 12px var(--font); letter-spacing: .06em; padding: 3px 8px; cursor: pointer; white-space: nowrap; }
.it-rs:hover { border-color: var(--acid); color: var(--acid); }
.it-h { font-size: 12px; letter-spacing: .18em; text-transform: uppercase; color: var(--acid); margin: 0 0 8px; }
.it-r > .it-h ~ .it-h { margin-top: 14px; }
.it-q { width: 100%; box-sizing: border-box; background: rgba(255,255,255,.06); border: 1px solid var(--line); color: var(--paper); font: 14px var(--font); padding: 8px 10px; outline: none; }
.it-q:focus { border-color: var(--acid); }
.it-list { max-height: 152px; overflow-y: auto; border: 1px solid var(--line); border-top: 0; }
.it-list::-webkit-scrollbar { width: 6px; } .it-list::-webkit-scrollbar-thumb { background: #3a3a42; }
.it-list .r { display: flex; gap: 10px; align-items: center; padding: 6px 10px; cursor: pointer; font-size: 14px; }
.it-list .r:hover { background: rgba(255,255,255,.05); }
.it-list .r.on { background: rgba(182,255,26,.12); box-shadow: inset 3px 0 0 var(--acid); }
.it-list .r .c { width: 30px; height: 30px; flex: none; background: #1a1a1e center / cover; }
.it-list .r span { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
.it-list .r small { color: var(--mute); margin-left: auto; flex: none; }
.it-modes { display: grid; grid-template-columns: 1fr 1fr; gap: 10px; }
.it-modes button { text-align: left; border: 1px solid var(--line); background: rgba(255,255,255,.04); color: var(--paper); font: 700 14px var(--font); letter-spacing: .04em;
  padding: 10px 12px; cursor: pointer; transform: skewX(-8deg); }
.it-modes button small { display: block; font-weight: 400; color: var(--mute); margin-top: 4px; letter-spacing: 0; line-height: 1.35; }
.it-modes button:hover { border-color: rgba(182,255,26,.6); }
.it-modes button.on { border-color: var(--acid); background: rgba(182,255,26,.12); box-shadow: inset 0 -3px 0 var(--acid); }
.it-row { display: grid; grid-template-columns: 150px minmax(90px, 1fr) 66px 112px; gap: 10px; align-items: center; margin: 5px 0; font-size: 14px; }
.it-row input[type=range] { width: 100%; margin: 0; height: 24px; accent-color: var(--acid); cursor: pointer; }
.it-row b { font-variant-numeric: tabular-nums; text-align: right; color: var(--paper); font-weight: 600; }
.it-row button, .it-btn { border: 1px solid var(--line); background: transparent; color: var(--paper); font: 12px var(--font); letter-spacing: .08em; text-transform: uppercase;
  padding: 5px 9px; cursor: pointer; white-space: nowrap; justify-self: start; }
.it-row button:hover, .it-btn:hover { border-color: var(--acid); color: var(--acid); }
.it-row button.on { background: var(--acid); border-color: var(--acid); color: #0a0a0a; }
.it-size { color: var(--mute); font-size: 12.5px; margin: 10px 0 0; }
/* волна песни (как в редакторе песни, index.html .wave: кислотный — старт и нарастание, желтый — затухание) */
.it-w { grid-column: 1 / -1; }
.it-wh { display: flex; flex-wrap: wrap; align-items: center; gap: 8px 14px; }
.it-wh .it-h { margin: 0 6px 0 0; }
.it-in { display: flex; align-items: center; gap: 8px; font-size: 14px; }
.it-in input { width: 86px; background: rgba(255,255,255,.06); border: 1px solid var(--line); color: var(--paper); font: 14px var(--font); padding: 5px 8px; outline: none; font-variant-numeric: tabular-nums; }
.it-in input:focus { border-color: var(--acid); } .it-in input.bad { border-color: #ff3b3b; }
.it-wh em { font-style: normal; color: var(--mute); font-size: 13px; font-variant-numeric: tabular-nums; white-space: nowrap; }
.it-wh em.fx { margin-left: auto; }
.it-wave { position: relative; height: 112px; margin-top: 22px; background: rgba(255,255,255,.03); border: 1px solid var(--line); cursor: crosshair; user-select: none; outline: none; }
.it-wave:focus-visible { border-color: rgba(182,255,26,.5); }
.it-wave canvas { position: absolute; inset: 0; width: 100%; height: 100%; }
.it-pc { position: absolute; top: 0; bottom: 0; box-sizing: border-box; background: rgba(182,255,26,.14); border: 2px solid var(--acid); cursor: grab; }
.it-clip { position: absolute; inset: 0; overflow: hidden; pointer-events: none; }
.it-clip svg { position: absolute; inset: 0; width: 100%; height: 100%; }
.it-clip .dim { fill: rgba(0,0,0,.6); } .it-clip .ln { fill: none; stroke-width: 2; vector-effect: non-scaling-stroke; }
#itFiS .ln { stroke: var(--acid); } #itFoS .ln { stroke: var(--sun); }
.it-mk, .it-go { position: absolute; top: -8px; bottom: -8px; width: 2px; margin-left: -1px; pointer-events: none; }
.it-mk { background: var(--sun); } .it-go { background: var(--acid); top: 0; bottom: 0; }
.it-mk b, .it-go b { position: absolute; left: 50%; transform: translateX(-50%) skewX(-10deg); font-size: 11px; padding: 1px 6px; letter-spacing: .1em; white-space: nowrap; color: var(--ink); font-weight: 700; }
.it-mk b { top: -12px; background: var(--sun); } .it-go b { bottom: 3px; background: var(--acid); }
.it-mk.l b, .it-go.l b { left: -1px; transform: none; } .it-mk.r b, .it-go.r b { left: auto; right: -1px; transform: none; }
.it-hd { position: absolute; top: 0; width: 14px; height: 14px; margin: -7px 0 0 -7px; box-sizing: border-box; background: var(--acid); border: 2px solid #0b0b0b; cursor: move; z-index: 1; }
.it-hd.fo { background: var(--sun); }
.it-hd:hover { background: #fff; }
.it-ph { position: absolute; top: 0; bottom: 0; width: 2px; background: #fff; box-shadow: 0 0 6px #fff; pointer-events: none; display: none; }
.it-msg { position: absolute; inset: 0; display: grid; place-items: center; font-size: 13px; letter-spacing: .14em; text-transform: uppercase; color: var(--mute); pointer-events: none; }
.it-tt { position: absolute; top: 4px; padding: 1px 5px; background: rgba(0,0,0,.78); color: #fff; font-size: 11px; font-variant-numeric: tabular-nums; white-space: nowrap; pointer-events: none; transform: translateX(-50%); display: none; z-index: 2; }
.it-rul { display: block; width: 100%; height: 18px; }
.it-bar { display: flex; gap: 6px; align-items: center; margin-top: 2px; }
.it-ov { position: relative; flex: 1; height: 28px; background: rgba(255,255,255,.03); border: 1px solid var(--line); user-select: none; }
.it-ov.z { cursor: pointer; }
.it-ov canvas { position: absolute; inset: 0; width: 100%; height: 100%; }
.it-of { position: absolute; top: -1px; bottom: -1px; min-width: 6px; box-sizing: border-box; border: 2px solid var(--acid); background: rgba(182,255,26,.08); pointer-events: none; }
.it-bar .cb { flex: 0 0 34px; height: 30px; }
.it-hint { margin: 6px 0 0; font-size: 11.5px; line-height: 1.4; color: var(--mute); }
body.it-drag, body.it-drag * { cursor: grabbing !important; }
body.it-hand #itWave, body.it-hand #itWave * { cursor: grab !important; }   /* 24.11 держат Space — рука над волной (как в редакторе песни) */
body.it-handgo, body.it-handgo * { cursor: grabbing !important; user-select: none; }
/* узкие окна — в конце, чтобы перебить правила выше */
@media (max-width: 1100px) { .it { gap: 18px 20px; } .it-row { grid-template-columns: 112px minmax(60px, 1fr) 58px 108px; gap: 8px; } .it-row button { font-size: 11px; padding: 4px 6px; letter-spacing: .04em; } }
@media (max-width: 760px) { .it { grid-template-columns: 1fr; } .it-vid { max-height: 34vh; } }
</style>`);

  // ---------- звук ----------
  let ctx = null;
  const AC = () => ctx || (ctx = new AudioContext({ sampleRate: SR }));
  const pcm = new Map();
  async function decode(url) {
    if (pcm.has(url)) return pcm.get(url);
    const r = await fetch(url); if (!r.ok) throw { key: "crash", arg: "HTTP " + r.status + " " + url };
    const a = await AC().decodeAudioData(await r.arrayBuffer());
    const v = { L: a.getChannelData(0), R: a.numberOfChannels > 1 ? a.getChannelData(1) : a.getChannelData(0), n: a.length };
    if (pcm.size > 4) pcm.delete(pcm.keys().next().value);
    pcm.set(url, v); return v;
  }
  const rms = (x, a, b) => { let s = 0, n = 0; for (let i = Math.max(0, a | 0); i < Math.min(b | 0, x.n); i += 4) { s += x.L[i] * x.L[i] + x.R[i] * x.R[i]; n += 2; } return n ? Math.sqrt(s / n) : 0; };
  const N = () => Math.round(((S.intro && S.intro.len) || 54.479) * SR);
  // где песня начинает звучать в ролике (с) и с каким переходом
  const songAt = st => st.mode === "asap" ? Math.max(0, st.bound - st.cross / 2) : 0;
  const fin = st => Math.max(0.02, st.cross);   // нарастание песни (с): «вместо A$AP» — переход со звуками лого, «весь ролик» — с первой секунды
  // где нарастание доходит до полной (время песни), если ручку опустили: GO песни или 0:15 ролика — что первое после ручки; иначе — перед затуханием
  function fullAt(st, go) {
    const a = st.start, h = a + fin(st), e = a + (N() / SR - songAt(st)) - st.fade, m15 = a + (ASAP - songAt(st));
    const c = [go || 0, m15].filter(x => x > h + 0.05 && x < e).sort((p, q) => p - q);
    return c.length ? c[0] : Math.max(h, e);
  }
  // уровень песни во времени ролика v (как ручки у музыки): 0 → inLv за fin, дальше (inLv < 1) до полной к fullAt;
  // затухание: outLv < 1 — тише уже с входа песни до ручки, потом в 0 за fade
  function env(st, go) {
    const a0 = songAt(st), cf = fin(st), li = st.inLv ?? 1, lo = st.outLv ?? 1, Lv = N() / SR, fe = Math.min(Lv, st.fade), f0 = Lv - fe;
    const fv = a0 + (fullAt(st, go) - st.start);
    return v => {
      if (v < a0) return 0;
      let g = v < a0 + cf ? li * (v - a0) / cf : li < 1 ? (v >= fv ? 1 : li + (1 - li) * (v - a0 - cf) / Math.max(0.01, fv - a0 - cf)) : 1;
      if (v >= f0) g *= lo * (Lv - v) / fe;
      else if (lo < 1) g *= 1 - (1 - lo) * (v - a0) / Math.max(0.01, f0 - a0);
      return Math.max(0, Math.min(1, g));
    };
  }

  function mix(o, s, st, go) {
    const n = N(), L = new Float32Array(n), R = new Float32Array(n), g = st.vol, from = Math.round(st.start * SR);
    const a0 = Math.round(songAt(st) * SR), cf = Math.max(1, Math.round(st.cross * SR)), E = env(st, go);
    if (st.mode === "asap")   // звуки логотипа до границы, гаснут за переход
      for (let i = 0; i < Math.min(n, a0 + cf); i++) { const f = i < a0 ? 1 : 1 - (i - a0) / cf; L[i] = (o.L[i] || 0) * f; R[i] = (o.R[i] || 0) * f; }
    for (let i = a0; i < n; i++) {
      const j = from + (i - a0); if (j >= s.n) break;
      const f = E(i / SR); L[i] += s.L[j] * g * f; R[i] += s.R[j] * g * f;
    }
    let pk = 0; for (let i = 0; i < n; i++) { const a = Math.abs(L[i]), b = Math.abs(R[i]); if (a > pk) pk = a; if (b > pk) pk = b; }
    if (pk > 0.89) { const k = 0.89 / pk; for (let i = 0; i < n; i++) { L[i] *= k; R[i] *= k; } }   // пик не выше −1 дБ
    return { L, R, n };
  }
  // АВТО: песня так же громко, как A$AP в ролике (RMS ролика с 15 с до конца против RMS того куска песни, что прозвучит)
  function autoVol(o, s, st) {
    const a = rms(o, ASAP * SR, o.n), from = st.start * SR, len = N() - songAt(st) * SR, b = rms(s, from, from + len);
    return b > 1e-5 ? Math.max(0.05, Math.min(4, a / b)) : 1;
  }

  // 24.11: UMD кодировщика начинается с «var e,t;» — тегом <script> он затирал глобальную t() переводов (после «Зберегти» вся программа писала код
  // вместо слов). Теперь — в своей области: как модуль CommonJS (exports / module), наружу ничего не попадает.
  let WME = null;
  async function encLib() {
    if (WME) return WME;
    const r = await fetch("vendor/WasmMediaEncoder.min.js"); if (!r.ok) throw { key: "crash", arg: "vendor/WasmMediaEncoder.min.js" };
    const mod = { exports: {} };
    new Function("exports", "module", "define", await r.text())(mod.exports, mod, undefined);
    if (!mod.exports || typeof mod.exports.createEncoder !== "function") throw { key: "crash", arg: "vendor/WasmMediaEncoder.min.js: no createEncoder" };
    return WME = mod.exports;
  }
  async function encode(m) {
    const lib = await encLib();
    const r = await fetch("vendor/ogg.wasm"); if (!r.ok) throw { key: "crash", arg: "vendor/ogg.wasm" };
    const enc = await lib.createEncoder("audio/ogg", await r.arrayBuffer());   // свой буфер: сеть не нужна (createOggEncoder качал бы с unpkg)
    enc.configure({ channels: 2, sampleRate: SR, vbrQuality: 5 });
    const parts = []; let len = 0;
    const put = d => { const c = d.slice(); parts.push(c); len += c.length; };   // выход принадлежит кодировщику — копия
    for (let s = 0; s < m.n; s += SR) { const e = Math.min(m.n, s + SR); put(enc.encode([m.L.subarray(s, e), m.R.subarray(s, e)])); }
    put(enc.finalize());
    const out = new Uint8Array(len); let p = 0; for (const x of parts) { out.set(x, p); p += x.length; }
    return out;
  }

  // ---------- строка в боковой панели (24.11: первой строкой, размер как у остальных — Ваня) ----------
  window.fillIntro = function () {
    const row = $("introRow"); if (!row) return;
    const I = S && S.intro, set = I && I.set, v = $("s-intro");
    v.textContent = set ? ((set.title || "") || t("introSong")) : t("introNone"); v.classList.toggle("none", !set);
    v.title = set ? ((set.artist ? set.artist + " — " : "") + (set.title || "")) : "";
    const b = $("b-intro"); if (b) b.style.width = set ? "100%" : "0%";
    const n = $("s-introN"); if (n) n.textContent = set ? "1/1" : "0/1";
  };

  // ---------- окно ----------
  const f1 = x => (Math.round(x * 10) / 10).toFixed(1).replace(".", typeof dsep === "function" ? dsep() : ".");
  const fmt = s => { s = Math.max(0, s || 0); const m = Math.floor(s / 60), r = s - m * 60; return m + ":" + (r < 10 ? "0" : "") + r.toFixed(1).replace(".", typeof dsep === "function" ? dsep() : "."); };
  const dB = v => (v > 0 ? 20 * Math.log10(v) : -60);
  const pc = v => v < 1 ? " · " + Math.round(v * 100) + " %" : "";
  const ZO = '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="10.5" cy="10.5" r="6.5"/><path d="M20 20l-4.8-4.8M7.5 10.5h6"/></svg>';
  const ZI = '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="10.5" cy="10.5" r="6.5"/><path d="M20 20l-4.8-4.8M7.5 10.5h6M10.5 7.5v6"/></svg>';
  const ZA = '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M4 9V4h5M20 9V4h-5M4 15v5h5M20 15v5h-5"/></svg>';

  function html() {
    const L = (S.intro && S.intro.len) || 54.479, pct = x => (100 * x / L).toFixed(3) + "%";
    return `<p class="it-lead">${t("introLead")}</p>
<div class="it">
  <div class="it-l">
    <div class="it-vid"><video id="itV" src="${esc(S.intro.video)}" preload="auto" playsinline muted></video><button class="it-play" id="itPlay">▶ ${t("introPlay")}</button></div>
    <div class="it-tl" id="itTl"><i class="logo" id="itLogo"></i><i class="song" id="itSongBar"></i><i class="asap" style="left:${pct(ASAP)}"></i><i class="bd" id="itBd" title="${esc(t("introBound"))}"></i><i class="head" id="itHead" style="left:0"></i></div>
    <div class="it-tlt"><span style="left:0">0:00</span><span class="a" style="left:${pct(ASAP)}">A$AP · ${fmt(ASAP)}</span><span class="b" id="itBdT"></span><span style="right:0">${fmt(L)}</span></div>
    <div class="it-leg"><span style="--c:rgba(244,244,240,.3)">${t("introLegLogo")}</span><span style="--c:var(--acid)">${t("introLegSong")}</span><button class="it-rs" id="itBoundR">↺ ${t("introBound")} ${fmt(ASAP)}</button></div>
  </div>
  <div class="it-r">
    <div class="it-h">1 · ${t("introSong")}</div>
    <input class="it-q" id="itQ" placeholder="${esc(t("introSearch"))}" spellcheck="false" autocomplete="off">
    <div class="it-list" id="itList"></div>
    <div class="it-h">2 · ${t("introHow")}</div>
    <div class="it-modes">
      <button data-m="asap" id="itMa">${t("introModeAsap")}<small>${t("introModeAsapSub")}</small></button>
      <button data-m="all" id="itMl">${t("introModeAll")}<small>${t("introModeAllSub")}</small></button>
    </div>
    <div class="it-h">3 · ${t("introSet")}</div>
    <div class="it-row"><span>${t("introVol")}</span><input type="range" id="itVol" min="-30" max="9" step="0.5"><b id="itVolV"></b><button id="itAuto" title="${esc(t("introAutoTip"))}">${t("introAuto")}</button></div>
    <p class="it-size">${t("introSize")}</p>
  </div>
  <div class="it-w">
    <div class="it-wh"><div class="it-h">4 · ${t("introPiece")}</div>
      <label class="it-in"><span>${t("introStart")}</span><input id="itStartIn" spellcheck="false" autocomplete="off" title="${esc(t("timeTip"))}"></label>
      <em id="itRange"></em>
      <button class="it-btn" id="itDrop" title="${esc(t("introDropTip"))}">${t("introDrop")}</button>
      <em class="fx" id="itFx"></em></div>
    <div class="it-wave" id="itWave" tabindex="0"><canvas id="itWc"></canvas><div class="it-pc" id="itPc"></div>
      <div class="it-clip"><svg id="itFiS" viewBox="0 0 100 100" preserveAspectRatio="none"><path class="dim" id="itFiD"/><path class="ln" id="itFiL"/></svg><svg id="itFoS" viewBox="0 0 100 100" preserveAspectRatio="none"><path class="dim" id="itFoD"/><path class="ln" id="itFoL"/></svg></div>
      <div class="it-mk" id="itMk"><b>A$AP · ${fmt(ASAP)}</b></div><div class="it-go" id="itGo"><b>GO</b></div>
      <div class="it-hd" id="itFh" title="${esc(t("introCross"))}"></div><div class="it-hd fo" id="itFoh" title="${esc(t("introFade"))}"></div>
      <div class="it-ph" id="itPh"></div><div class="it-msg" id="itMsg"></div><div class="it-tt" id="itTt"></div></div>
    <canvas class="it-rul" id="itR"></canvas>
    <div class="it-bar"><div class="it-ov" id="itO"><canvas id="itOc"></canvas><div class="it-of" id="itOf"></div></div>
      <button class="cb" id="itZo" title="${esc(t("zoomOut"))}">${ZO}</button><button class="cb" id="itZi" title="${esc(t("zoomIn"))}">${ZI}</button><button class="cb" id="itZa" title="${esc(t("zoomAll"))}">${ZA}</button></div>
    <p class="it-hint">${t("introWvHint")} ${t("wvHint")}</p>
  </div>
</div>`;
  }

  let stopPreview = () => {};

  window.openIntro = async function () {
    const I = S.intro || {};
    if (!I.video || !I.audio) { await askYesNo({ title: t("introT"), html: `<p>${t("introNoVideo")}</p>`, yes: t("close"), no: null }); return; }
    const mine = (songs || []).filter(x => x.id && x.audio);
    if (!mine.length) { await askYesNo({ title: t("introT"), html: `<p>${t("introNoSongs")}</p>`, yes: t("close"), no: null }); return; }
    const c = I.set || {};
    const st = { song: mine.some(x => x.id === c.song) ? c.song : mine[0].id, mode: c.mode === "all" ? "all" : "asap", start: c.song ? c.start : null,
      vol: c.vol || 1, auto: c.song ? c.auto !== false : true, fade: c.fade ?? 1.5, bound: c.bound ?? ASAP, cross: c.cross ?? 0.3, inLv: c.inLv ?? 1, outLv: c.outLv ?? 1 };
    const btns = [{ label: t("introSave"), val: "save" }].concat(I.set ? [{ label: t("introClear"), val: "clear" }] : []).concat([{ label: t("close"), val: false }]);
    const v = await askYesNo({ title: t("introT"), tall: true, cls: "dlg-intro", buttons: btns, html: html(), onOpen: box => wire(box, st, mine) });
    stopPreview();
    try {
      if (v === "save") await save(st, mine);
      else if (v === "clear") { S.intro = await api("/api/intro/clear", {}); fillIntro(); note(esc(t("introCleared"))); }
    } catch (e) { hideBusy(); await showError(e); }
  };

  function wire(box, st, mine) {
    const q = id => box.querySelector("#" + id), V = q("itV"), song = () => mine.find(x => x.id === st.song) || mine[0];
    let o = null, s = null, m = null, dirty = true, playing = false, src = null, raf = 0, again = 0;
    let pk = null, zv = null, drag = null, waveSel = false;
    const L = (S.intro && S.intro.len) || 54.479;
    const dropStart = x => Math.max(0, (x.drop || 0) - (ASAP - songAt(st)));   // дроп песни там, где вступал A$AP (15 с)
    const dur = () => s ? s.n / SR : (song().dur || 0);
    const plen = () => L - songAt(st);                                         // сколько песни звучит в ролике
    // кусок целиком внутри песни (короче ролика — с начала); шаг 0,01 с, как у GO
    const clampStart = v => Math.round(Math.max(0, Math.min(Math.max(0, dur() - plen()), v || 0)) * 100) / 100;
    const level = e => { const r = q("itWave").getBoundingClientRect(), lv = 1 - (e.clientY - r.top) / r.height; return lv >= 0.95 ? 1 : Math.round(Math.max(0, lv) * 100) / 100; };   // у верха прилипает к полной

    // ----- волна: пики, вид (зум), линейка, обзор -----
    function peaks() {
      const stp = SR / PPS, n = Math.ceil(s.n / stp), p = new Float32Array(n); let top = 0;
      for (let i = 0; i < n; i++) {
        let mx = 0; const e = Math.min(s.n, Math.round((i + 1) * stp));
        for (let j = Math.round(i * stp); j < e; j += 4) { const v = (Math.abs(s.L[j]) + Math.abs(s.R[j])) / 2; if (v > mx) mx = v; }
        p[i] = mx; if (mx > top) top = mx;
      }
      if (top > 0) for (let i = 0; i < n; i++) p[i] /= top;   // тихую песню тоже видно
      return p;
    }
    const view = () => zv || [0, dur()];
    const xp = sec => { const [a, b] = view(); return 100 * (sec - a) / ((b - a) || 1); };
    function setView(a, span) { const D = dur(); span = Math.max(Z_MIN, span); if (!D || span >= D) { zv = null; return; } a = Math.max(0, Math.min(D - span, a)); zv = [a, a + span]; }
    const zoomAt = (sec, k) => { const [a, b] = view(); setView(sec - (sec - a) * k, (b - a) * k); layout(); };
    const panBy = ds => { const [a, b] = view(); setView(a + ds, b - a); layout(); };
    const keepVisible = sec => { const [a, b] = view(); if (zv && (sec < a || sec > b)) setView(sec - (b - a) / 2, b - a); };
    const waveSec = e => { const r = q("itWave").getBoundingClientRect(), [a, b] = view(); return [a + (e.clientX - r.left) / r.width * (b - a), (b - a) / r.width]; };
    function drawPeaks(c, a, b, col) {
      const dpr = devicePixelRatio || 1, w = Math.round(c.clientWidth * dpr), h = Math.round(c.clientHeight * dpr);
      if (!w) return null;
      c.width = w; c.height = h; const g = c.getContext("2d"); g.clearRect(0, 0, w, h);
      if (!pk || b <= a) return g;
      g.fillStyle = col;
      const n = pk.length, bw = Math.max(1, Math.round(2 * dpr)), stp = bw + Math.round(dpr), k = (b - a) * PPS / w;
      for (let x = 0; x < w; x += stp) {
        const i1 = Math.max(0, Math.floor(a * PPS + x * k)), i2 = Math.min(n, Math.floor(a * PPS + (x + stp) * k) + 1);
        let mx = 0; for (let i = i1; i < i2; i++) if (pk[i] > mx) mx = pk[i];
        const bh = Math.max(dpr, mx * h * .9); g.fillRect(x, (h - bh) / 2, bw, bh);
      }
      return g;
    }
    function drawRuler(a, b) {
      const c = q("itR"), dpr = devicePixelRatio || 1, w = Math.round(c.clientWidth * dpr), h = Math.round(c.clientHeight * dpr);
      if (!w) return;
      c.width = w; c.height = h; const g = c.getContext("2d"); g.clearRect(0, 0, w, h);
      if (!pk || b <= a) return;
      const pps = c.clientWidth / (b - a), [stp, mi] = RUL.find(([x]) => x * pps >= 64) || RUL[RUL.length - 1];
      const R = Math.round(stp / mi), d = stp >= 1 ? 0 : stp >= 0.1 ? 1 : 2;
      g.font = `${11 * dpr}px ${getComputedStyle(document.body).fontFamily}`; g.textBaseline = "top";
      for (let i = Math.ceil(a / mi - 1e-6); i * mi <= b + 1e-6; i++) {
        const big = i % R === 0, x = Math.round((i * mi - a) / (b - a) * w);
        g.fillStyle = big ? "rgba(244,244,240,.55)" : "rgba(244,244,240,.22)"; g.fillRect(x, 0, Math.max(1, Math.round(dpr)), (big ? 6 : 3) * dpr);
        if (big) { const tx = fmtT(i * mi, d); if (x + 3 * dpr + g.measureText(tx).width < w) { g.fillStyle = "rgba(244,244,240,.5)"; g.fillText(tx, x + 3 * dpr, 6 * dpr); } }
      }
    }
    function drawOverview() {
      const D = dur() || 1, g = drawPeaks(q("itOc"), 0, D, "rgba(244,244,240,.32)");
      if (g && pk) {
        const w = g.canvas.width, h = g.canvas.height, X = sec => sec / D * w, dpr = devicePixelRatio || 1, go = song().drop || 0;
        g.fillStyle = "rgba(182,255,26,.28)"; g.fillRect(X(st.start), 0, Math.max(1, X(Math.min(plen(), D))), h);
        if (go > 0) { g.fillStyle = "#b6ff1a"; g.fillRect(Math.round(X(go)), 0, Math.max(1, Math.round(2 * dpr)), h); }
      }
      const [a, b] = view();
      q("itOf").style.left = (100 * a / D) + "%"; q("itOf").style.width = (100 * (b - a) / D) + "%";
      q("itO").classList.toggle("z", !!zv);
    }
    function drawCanvas() { const [a, b] = view(); drawPeaks(q("itWc"), a, b, "rgba(244,244,240,.6)"); drawRuler(a, b); drawOverview(); }
    const tip = (x, txt) => { const el = q("itTt"); el.style.display = txt == null ? "none" : "block"; if (txt != null) { el.style.left = Math.max(5, Math.min(95, x)) + "%"; el.textContent = txt; } };
    const fiTxt = () => "↗ " + (st.mode === "asap" ? t("introCross") + " " : "") + f1(fin(st)) + " s" + pc(st.inLv);
    const foTxt = () => "↘ " + t("introFade") + " " + f1(st.fade) + " s" + pc(st.outLv);

    // ----- раскладка волны: кусок, метки, наклоны, ручки -----
    function layout() {
      const ready = !!pk;
      q("itMsg").textContent = ready ? "" : "· · ·";
      for (const id of ["itPc", "itMk", "itGo", "itFh", "itFoh", "itFiS", "itFoS"]) if (!ready) q(id).style.display = "none";
      if (!ready) { drawCanvas(); return; }
      const D = dur(), a0 = st.start, e0 = a0 + plen(), go = song().drop || 0;
      { const l = Math.max(0, xp(a0)), r = Math.min(100, xp(Math.min(D, e0))), el = q("itPc"); el.style.left = l + "%"; el.style.width = Math.max(0, r - l) + "%"; el.style.display = r > l ? "" : "none"; }
      const mark = (el, sec, show) => { const x = xp(sec); el.style.left = x + "%"; el.style.display = show && x >= 0 && x <= 100 ? "" : "none"; el.classList.toggle("l", x < 8); el.classList.toggle("r", x > 92); };
      const m15 = a0 + (ASAP - songAt(st));
      mark(q("itMk"), m15, st.mode === "all" || m15 - a0 > 0.3);   // «только вместо A$AP» с границей 0:15 — метка на самом краю куска, не нужна
      mark(q("itGo"), go, go > 0);
      const hd = (el, x, y) => { el.style.left = x + "%"; el.style.top = y + "%"; el.style.display = x >= -0.5 && x <= 100.5 ? "" : "none"; };
      // нарастание: тишина → ручка (fin с, уровень inLv) → (ручка ниже верха) полная к GO / 0:15; темное — то, что тише
      const li = st.inLv ?? 1, xs = xp(a0), x1 = xp(a0 + fin(st)), y1 = (1 - li) * 100, xg = xp(fullAt(st, go));
      q("itFiS").style.display = "";
      q("itFiL").setAttribute("d", `M${xs} 100 L${x1} ${y1}` + (li < 1 ? ` L${xg} 0` : ""));
      q("itFiD").setAttribute("d", `M${xs} 0 L${xs} 100 L${x1} ${y1}` + (li < 1 ? ` L${xg} 0` : ` L${x1} 0`) + " Z");
      hd(q("itFh"), x1, y1);
      // затухание: ручка за fade с до конца на высоте outLv; ниже верха — тише уже с входа песни
      const lo = st.outLv ?? 1, fo = Math.min(st.fade, plen()), xe = xp(e0), xf = xp(e0 - fo), yo = (1 - lo) * 100;
      const foL = lo < 1 ? `M${xs} 0 L${xf} ${yo} L${xe} 100` : `M${xf} 0 L${xe} 100`;
      q("itFoS").style.display = fo > 0 || lo < 1 ? "" : "none";
      q("itFoL").setAttribute("d", foL); q("itFoD").setAttribute("d", foL + ` L${xe} 0 Z`);
      hd(q("itFoh"), xf, yo);
      if (document.activeElement !== q("itStartIn")) q("itStartIn").value = fmtP(a0);
      q("itRange").textContent = "→ " + fmtP(Math.min(D, e0));
      q("itFx").textContent = fiTxt() + " · " + foTxt();
      drawCanvas();
    }

    async function load() {
      o = o || await decode(S.intro.audio);
      const x = song(), s1 = await decode(x.audio);
      if (song() !== x) return;   // пока грузили, выбрали другую
      if (s1 !== s) { s = s1; pk = peaks(); zv = null; }
      if (st.start == null) st.start = dropStart(x);
      st.start = clampStart(st.start);
      if (st.auto) st.vol = autoVol(o, s, st);
    }
    function draw() {
      q("itVol").value = Math.max(-30, Math.min(9, dB(st.vol))).toFixed(1); q("itVolV").textContent = (dB(st.vol) >= 0 ? "+" : "") + f1(dB(st.vol)) + " dB";
      q("itAuto").classList.toggle("on", !!st.auto);
      q("itMa").classList.toggle("on", st.mode === "asap"); q("itMl").classList.toggle("on", st.mode === "all");
      const a = songAt(st), asap = st.mode === "asap";
      q("itLogo").style.cssText = asap ? `left:0;width:${(100 * Math.min(L, st.bound) / L).toFixed(3)}%` : "display:none";
      q("itSongBar").style.cssText = `left:${(100 * a / L).toFixed(3)}%;right:0`;
      q("itBd").style.cssText = asap ? `left:${(100 * st.bound / L).toFixed(3)}%` : "display:none";
      q("itBoundR").style.display = asap && Math.abs(st.bound - ASAP) > 0.05 ? "" : "none";
      q("itPlay").textContent = (playing ? "■ " + t("introStop") : "▶ " + t("introPlay"));
      layout();
    }
    function list() {
      const f = q("itQ").value.trim().toLowerCase();
      q("itList").innerHTML = mine.filter(x => !f || ((x.artist || "") + " " + (x.title || "")).toLowerCase().includes(f)).map(x =>
        `<div class="r${x.id === st.song ? " on" : ""}" data-id="${esc(x.id)}"><i class="c"${x.cover ? ` style="background-image:url('${esc(x.cover)}')"` : ""}></i><span>${esc((x.artist ? x.artist + " — " : "") + (x.title || ""))}</span><small>${fmt(x.dur)}</small></div>`).join("")
        || `<div class="r"><small>—</small></div>`;
      const on = q("itList").querySelector(".r.on"); if (on) on.scrollIntoView({ block: "nearest" });
    }
    function stopAudio() { if (src) { try { src.stop(); } catch (e) {} src.disconnect(); src = null; } }
    function stop() { playing = false; stopAudio(); V.pause(); cancelAnimationFrame(raf); q("itPh").style.display = "none"; draw(); }
    async function play(from) {
      await load(); if (dirty || !m) { m = mix(o, s, st, song().drop || 0); dirty = false; }
      stopAudio();
      const b = AC().createBuffer(2, m.n, SR); b.copyToChannel(m.L, 0); b.copyToChannel(m.R, 1);
      await AC().resume();
      const t0 = from != null ? from : (V.currentTime >= L - 0.1 ? 0 : V.currentTime);
      V.muted = true;
      await new Promise(r => { if (Math.abs(V.currentTime - t0) < 0.01) return r(); V.addEventListener("seeked", r, { once: true }); V.currentTime = t0; });
      src = AC().createBufferSource(); src.buffer = b; src.connect(AC().destination);
      const go = AC().currentTime + 0.08; src.start(go, t0);
      setTimeout(() => V.play().catch(() => {}), 80);
      src.onended = () => { if (playing && src && src.buffer === b) stop(); };
      playing = true; draw();
      const tick = () => {
        const vt = V.currentTime, sa = songAt(st), x = xp(st.start + (vt - sa)), ph = q("itPh");
        q("itHead").style.left = (100 * Math.min(L, vt) / L).toFixed(3) + "%";
        ph.style.display = vt >= sa && x >= 0 && x <= 100 ? "block" : "none"; ph.style.left = x + "%";   // где сейчас песня на волне
        if (playing) raf = requestAnimationFrame(tick);
      };
      raf = requestAnimationFrame(tick);
    }
    const playFrom = t0 => play(Math.max(0, Math.min(L - 0.5, t0))).catch(e => { stop(); showError(e); });
    const changed = recalc => { if (recalc && st.auto && o && s) st.vol = autoVol(o, s, st); dirty = true; draw(); if (playing) { clearTimeout(again); again = setTimeout(() => play(V.currentTime), 250); } };

    q("itPlay").onclick = () => playing ? stop() : play().catch(e => { stop(); showError(e); });
    // полоса под видео: белая метка — граница «песня с» (тянуть), остальное — перемотка
    q("itTl").addEventListener("mousedown", e => {
      if (e.button !== 0) return;
      if (e.target === q("itBd")) { drag = { k: "bd", moved: false }; document.body.classList.add("it-drag"); e.preventDefault(); return; }
      const r = q("itTl").getBoundingClientRect(), tt = Math.max(0, Math.min(L, L * (e.clientX - r.left) / r.width));
      if (playing) play(tt); else { V.currentTime = tt; q("itHead").style.left = (100 * tt / L) + "%"; }
    });
    q("itBoundR").onclick = () => { st.bound = ASAP; st.start = clampStart(st.start); changed(true); };
    q("itQ").oninput = list;
    q("itList").onclick = async e => {
      const r = e.target.closest(".r[data-id]"); if (!r || r.dataset.id === st.song) return;
      st.song = r.dataset.id; st.start = null; s = null; pk = null; zv = null; list(); draw(); await load().catch(showError); changed();
    };
    box.querySelectorAll(".it-modes button").forEach(b => b.onclick = async () => {
      if (st.mode === b.dataset.m) return;
      const x = song(), wasDrop = Math.abs((st.start ?? 0) - dropStart(x)) < 0.05;
      st.mode = b.dataset.m; if (wasDrop) st.start = dropStart(x);   // стоял «дроп на 0:15» — держим
      st.start = clampStart(st.start);
      changed(true);
    });
    q("itDrop").onclick = () => { st.start = clampStart(dropStart(song())); keepVisible(st.start); changed(true); playFrom(ASAP - 3); };
    q("itVol").oninput = e => { st.vol = Math.pow(10, +e.target.value / 20); st.auto = false; changed(); };
    q("itAuto").onclick = () => { st.auto = true; changed(true); };
    // поле «откуда в песне»: Enter — применить, Esc — вернуть (Esc ловим раньше окна, иначе оно закроется)
    const inS = q("itStartIn");
    inS.addEventListener("keydown", e => {
      if (e.key !== "Enter") return;
      const v = parseT(inS.value);
      if (v == null || !pk) { inS.classList.add("bad"); setTimeout(() => inS.classList.remove("bad"), 900); inS.value = fmtP(st.start); return; }
      st.start = clampStart(v); keepVisible(st.start); inS.blur(); changed(true);
    });
    inS.addEventListener("blur", () => { inS.value = fmtP(st.start ?? 0); });

    // мышь по волне: тянуть кусок / квадратики; клик мимо куска — кусок начинается там; клик по куску — слушать с этого места
    const W = q("itWave");
    W.addEventListener("mousedown", e => {
      if (!pk || e.button !== 0) return;
      waveSel = true; if (document.activeElement && document.activeElement !== W) document.activeElement.blur(); W.focus({ preventScroll: true });
      const [sec] = waveSec(e);
      if (e.target === q("itFh")) drag = { k: "fi" };
      else if (e.target === q("itFoh")) drag = { k: "fo" };
      else if (sec >= st.start && sec <= st.start + plen()) drag = { k: "pc", off: sec - st.start, inside: true, sec };
      else { st.start = clampStart(sec); drag = { k: "pc", off: sec - st.start }; dirty = true; draw(); }
      drag.moved = false;
      document.body.classList.add("it-drag"); e.preventDefault();
    });
    W.addEventListener("mousemove", e => { if (drag || !pk) return; const [sec] = waveSec(e); tip(xp(sec), fmtP(sec)); });
    W.addEventListener("mouseleave", () => { if (!drag) tip(0, null); });
    // 24.11 как в редакторе песни (Ваня: «перемещение на Space, чтоб рука»): колесо — зум к курсору, Shift + колесо / тачпад вбок — листать, Space + тянуть — рука
    W.addEventListener("wheel", e => {
      if (!pk) return;
      const [sec, px] = waveSec(e), k = e.deltaMode === 1 ? 33 : e.deltaMode === 2 ? 400 : 1;
      const side = Math.abs(e.deltaX) > Math.abs(e.deltaY);
      if ((side || e.shiftKey) && !zv) return;   // без зума листать нечего — колесо листает само окно
      e.preventDefault();
      if (side || e.shiftKey) panBy((side ? e.deltaX : e.deltaY) * k * px);
      else zoomAt(sec, Math.min(2, Math.max(0.5, Math.exp(e.deltaY * k * 0.0022))));
    }, { passive: false });
    let hand = false;
    const handOff = () => { hand = false; if (drag && drag.k === "hand") drag = null; document.body.classList.remove("it-hand", "it-handgo"); };
    const handKey = e => {
      if (!box.isConnected || e.code !== "Space" || (e.target && /^(INPUT|TEXTAREA|SELECT)$/.test(e.target.tagName))) return;
      e.preventDefault(); e.stopPropagation();
      if (e.type === "keydown") { if (!hand) { hand = true; document.body.classList.add("it-hand"); } } else handOff();
    };
    box.addEventListener("mousedown", e => {   // раньше обработчика волны: кусок не хватаем, с места не играем
      if (!hand || !pk || e.button !== 0 || !e.target.closest || !e.target.closest("#itWave")) return;
      e.preventDefault(); e.stopPropagation();
      const x0 = e.clientX, a0 = view()[0];
      drag = { k: "hand", go: ev => { const r = W.getBoundingClientRect(), [a, b] = view(); setView(a0 - (ev.clientX - x0) / r.width * (b - a), b - a); layout(); } };
      document.body.classList.add("it-handgo");
    }, true);
    q("itO").addEventListener("mousedown", e => {
      if (!pk || !zv || e.button !== 0) return;
      const go = ev => { const r = q("itO").getBoundingClientRect(), sec = dur() * (ev.clientX - r.left) / r.width, [a, b] = view(); setView(sec - (b - a) / 2, b - a); layout(); };
      go(e); drag = { k: "ov", go }; e.preventDefault();
    });
    const zc = () => { const [a, b] = view(); return st.start >= a && st.start <= b ? st.start : (a + b) / 2; };   // зум — к началу куска, если он виден
    q("itZo").onclick = () => zoomAt(zc(), 2); q("itZi").onclick = () => zoomAt(zc(), 0.5); q("itZa").onclick = () => { zv = null; layout(); };

    const mm = e => {
      if (!drag) return;
      if (drag.k === "ov" || drag.k === "hand") { drag.go(e); return; }
      drag.moved = true;
      if (drag.k === "bd") {
        const r = q("itTl").getBoundingClientRect();
        st.bound = Math.round(Math.max(1, Math.min(40, L * (e.clientX - r.left) / r.width)) * 10) / 10; st.start = clampStart(st.start);
        const bt = q("itBdT"); bt.style.display = "block"; bt.style.left = (100 * st.bound / L) + "%"; bt.textContent = t("introBound") + " " + fmt(st.bound);
        dirty = true; draw(); return;
      }
      const [s0, px] = waveSec(e), [a, b] = view(), sec = Math.max(a, Math.min(b, s0));   // в зуме не уезжает за край волны
      if (drag.k === "pc") {
        let v = clampStart(sec - drag.off); const x = song(), ds = clampStart(dropStart(x));
        if ((x.drop || 0) > 0 && Math.abs(v - ds) < 8 * px) v = ds;   // магнит: GO песни ровно на 0:15
        st.start = v; tip(xp(v + Math.min(plen(), dur() - v) / 2), fmtP(v) + " → " + fmtP(Math.min(dur(), v + plen())));
      } else if (drag.k === "fi") {   // вправо — дольше, вниз — тише (как у музыки)
        st.cross = Math.round(Math.max(0, Math.min(3, sec - st.start)) * 10) / 10; st.inLv = level(e); st.start = clampStart(st.start);
        tip(xp(st.start + fin(st)), fiTxt());
      } else if (drag.k === "fo") {   // влево — дольше, вниз — тише уже с входа песни
        st.fade = Math.round(Math.max(0, Math.min(8, st.start + plen() - sec)) * 10) / 10; st.outLv = level(e);
        tip(xp(st.start + plen() - st.fade), foTxt());
      }
      dirty = true; draw();
    };
    const mu = () => {
      if (!drag) return;
      const d = drag; drag = null; document.body.classList.remove("it-drag"); tip(0, null); q("itBdT").style.display = "none";
      if (d.k === "ov") return;
      if (d.k === "hand") { document.body.classList.remove("it-handgo"); return; }
      if (st.auto && o && s) st.vol = autoVol(o, s, st);
      dirty = true; draw();
      // как у музыки: отпустил — сразу слышно, что поменял
      if (d.k === "pc" && d.inside && !d.moved) playFrom(songAt(st) + (d.sec - st.start));
      else if (d.k === "fo") playFrom((st.outLv ?? 1) < 1 ? songAt(st) : L - Math.min(st.fade, plen()) - 2.5);
      else if (d.k === "bd" || d.k === "fi") playFrom(st.mode === "asap" ? st.bound - 2.5 : 0);
      else playFrom(st.mode === "asap" ? songAt(st) - 1.5 : 0);
    };
    // ← → — кусок на 0,1 с (Shift — 0,01), если последним трогали волну; ловим раньше окна (у него стрелки ходят по кнопкам)
    const key = e => {
      if (!box.isConnected) return;
      if (e.target === inS && e.key === "Escape") { e.preventDefault(); e.stopPropagation(); inS.value = fmtP(st.start); inS.blur(); return; }
      if (!waveSel || !pk || (e.key !== "ArrowLeft" && e.key !== "ArrowRight") || (e.target && e.target.tagName === "INPUT")) return;
      e.preventDefault(); e.stopPropagation();
      st.start = clampStart(st.start + (e.key === "ArrowLeft" ? -1 : 1) * (e.shiftKey ? 0.01 : 0.1)); keepVisible(st.start); changed(true);
    };
    const offWave = e => { if (!e.target.closest || !e.target.closest("#itWave")) waveSel = false; };
    const rs = () => layout();
    addEventListener("mousemove", mm); addEventListener("mouseup", mu); addEventListener("keydown", key, true); addEventListener("resize", rs);
    addEventListener("keydown", handKey, true); addEventListener("keyup", handKey, true); addEventListener("blur", handOff);
    box.addEventListener("mousedown", offWave, true);
    stopPreview = () => {
      stop(); V.removeAttribute("src"); V.load();
      removeEventListener("mousemove", mm); removeEventListener("mouseup", mu); removeEventListener("keydown", key, true); removeEventListener("resize", rs);
      removeEventListener("keydown", handKey, true); removeEventListener("keyup", handKey, true); removeEventListener("blur", handOff);
      document.body.classList.remove("it-drag", "it-hand", "it-handgo");
    };
    list(); draw();
    requestAnimationFrame(() => layout());
    load().then(draw).catch(showError);
  }

  async function save(st, mine) {
    showBusy(t("introT"), t("introWork"));
    const x = mine.find(y => y.id === st.song);
    const o = await decode(S.intro.audio), s = await decode(x.audio);
    if (st.start == null) st.start = 0;
    if (st.auto) st.vol = autoVol(o, s, st);
    const ogg = await encode(mix(o, s, st, x.drop || 0));
    const qs = new URLSearchParams({ song: st.song, mode: st.mode, start: st.start.toFixed(2), vol: st.vol.toFixed(4), auto: st.auto ? "1" : "0",
      bound: st.bound.toFixed(2), fade: st.fade.toFixed(2), cross: st.cross.toFixed(2), inlv: (st.inLv ?? 1).toFixed(2), outlv: (st.outLv ?? 1).toFixed(2) });
    S.intro = await api("/api/intro/upload?" + qs, ogg.buffer, true);
    hideBusy(); fillIntro(); note(esc(t("introSaved")));
  }

  const row = $("introRow");
  if (row) {
    row.onclick = () => openIntro().catch(showError);
    row.onkeydown = e => { if (e.key === "Enter" || e.key === " ") { e.preventDefault(); row.click(); } };
    const ic = row.querySelector("[data-ic]"); if (ic) ic.innerHTML = '<svg viewBox="0 0 16 16" aria-hidden="true"><path fill-rule="evenodd" d="M1 2.5h14v11H1zm1.5 1.5v8h11V4zM6.3 5.6l4.2 2.4-4.2 2.4z"/></svg>';
  }
  if (typeof S !== "undefined" && S) fillIntro();
})();
