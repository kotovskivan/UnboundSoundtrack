# pack-zip.py <папка> <zip> — zip для Linux / SteamOS: пути через «/» (Compress-Archive в PowerShell 5.1 пишет «\» — Ark на Deck выкладывает
# плоские файлы «Unbound Soundtrack\app\...»), права Unix: файлы 644, папки 755, лаунчер (.desktop, *.sh) 755 — Dolphin запускает без вопроса «доверять?».
# Предложение для build.sh pack (SteamOS-zip): python -I pack-zip.py "$STAGE" "$ZIPL". Песочница SteamOS 29.11.
import os, sys, zipfile, time
src, out = os.path.abspath(sys.argv[1]), sys.argv[2]
base = os.path.dirname(src)
def info(rel, mode, isdir=False):
    zi = zipfile.ZipInfo(rel + ("/" if isdir else ""), time.localtime(os.path.getmtime(os.path.join(base, rel)))[:6])
    zi.create_system = 3; zi.external_attr = (mode << 16) | (0x10 if isdir else 0)
    zi.compress_type = zipfile.ZIP_STORED if isdir else zipfile.ZIP_DEFLATED
    return zi
with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
    for root, dirs, files in os.walk(src):
        dirs.sort(); files.sort()
        rel_root = os.path.relpath(root, base).replace(os.sep, "/")
        z.writestr(info(rel_root, 0o40755, True), b"")
        for f in files:
            rel = rel_root + "/" + f
            ex = f.endswith(".desktop") or f.endswith(".sh")
            with open(os.path.join(root, f), "rb") as fh: z.writestr(info(rel, 0o100755 if ex else 0o100644), fh.read())
print("zip:", out, len(z.namelist()) if False else "")
