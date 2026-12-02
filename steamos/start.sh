#!/usr/bin/env bash
# Unbound Soundtrack — запуск на SteamOS / Linux (29.11.2026).
# Программа под Windows (Frosty, кодировщик EA, Oodle игры) — поэтому идет через Proton из Steam, как и сама игра.
# Человек щелкает «First Launch.desktop» в папке программы (после первого удачного запуска — «Launch.desktop»),
# тот зовет: bash app/steamos/start.sh <путь к .desktop> [аргументы exe].
# Первый запуск: выбор языка (14, как в программе; язык уходит программе — второй раз не спросит) → окно «что сейчас будет» → Proton.
# Окно открываем сами (программа — с --no-window), «как приложение», как Edge --app на Windows: Chromium-браузер --app,
# иначе Firefox со своим профилем без вкладок и адресной строки, иначе браузер по умолчанию.
# Префикс Proton — data/steamos-prefix (все в папке программы, как на Windows; в zip не попадает — build.sh pack не берет data).
# Лог — data/steamos-start.log. Тексты на 14 языках — texts.sh рядом.

HERE="$(dirname "$(readlink -f "${BASH_SOURCE[0]}")")"
APP="$(cd "$HERE/../.." && pwd)"
EXE="$APP/Unbound Soundtrack.exe"
DATA="$APP/data"
PFX="$DATA/steamos-prefix"
LOG="$DATA/steamos-start.log"
ICON="$APP/app/web/img/icon-256.png"; [ -f "$ICON" ] || ICON=steam
DESK="$1"; shift

if [ -f "$HERE/texts.sh" ]; then . "$HERE/texts.sh"; else t() { echo "$1"; }; lang_of() { echo en; }; LANG_CODES=en; lang_name() { echo English; }; fi

# язык — как выбран в программе (data/settings.json), иначе язык системы
L=""
[ -f "$DATA/settings.json" ] && L="$(grep -o '"lang":"[a-zA-Z-]*"' "$DATA/settings.json" | head -1 | cut -d'"' -f4)"
L="$(lang_of "${L:-${LC_ALL:-${LC_MESSAGES:-$LANG}}}")"

note() {   # текст [секунды] [секунды, если погасить раньше нечем] — уведомление в углу; его номер — в NOTE_ID (note_close гасит раньше срока)
  local s="${2:-8}" q="${3:-${2:-8}}"; NOTE_ID=""
  command -v qdbus6 >/dev/null 2>&1 || command -v qdbus >/dev/null 2>&1 || command -v gdbus >/dev/null 2>&1 || s="$q"
  if command -v notify-send >/dev/null 2>&1; then   # -p — номер (libnotify 0.7.10+); старый notify-send «-p» не знает — тогда без номера, на короткий срок
    NOTE_ID="$(notify-send -p -a "Unbound Soundtrack" -i "$ICON" -t "$(( s * 1000 ))" "Unbound Soundtrack" "$1" 2>/dev/null)" ||
      { NOTE_ID=""; notify-send -a "Unbound Soundtrack" -i "$ICON" -t "$(( q * 1000 ))" "Unbound Soundtrack" "$1" >/dev/null 2>&1; }
    NOTE_ID="${NOTE_ID//[^0-9]/}"
  elif command -v kdialog >/dev/null 2>&1; then kdialog --title "Unbound Soundtrack" --passivepopup "$1" "$q" >/dev/null 2>&1 9>&- &   # номера не дает — короткий срок
  fi
}
note_close() {   # погасить уведомление NOTE_ID раньше срока: окно программы открылось — «вікно відкриється саме» уже лежало бы поверх него (Deck 30.11 «Найдено» 1)
  [ -n "$NOTE_ID" ] || return 0
  local q; q="$(command -v qdbus6 || command -v qdbus)"
  if [ -n "$q" ]; then "$q" org.freedesktop.Notifications /org/freedesktop/Notifications org.freedesktop.Notifications.CloseNotification "$NOTE_ID"
  else gdbus call --session --dest org.freedesktop.Notifications --object-path /org/freedesktop/Notifications --method org.freedesktop.Notifications.CloseNotification "uint32 $NOTE_ID"
  fi >/dev/null 2>&1
  NOTE_ID=""
}
err() {    # окно с ошибкой; после него лаунчер только выходит — замок отпускаем до окна (иначе щелчок «Launch», пока оно открыто, = «вже відкрита»; дебаг 29.11 Н5)
  echo "ERROR: $1"
  exec 9>&-
  if command -v kdialog >/dev/null 2>&1; then kdialog --title "Unbound Soundtrack" --error "$1" >/dev/null 2>&1
  elif command -v zenity >/dev/null 2>&1; then zenity --error --title="Unbound Soundtrack" --text="$1" >/dev/null 2>&1
  else note "$1" 20; fi
}

# профиль Firefox «окно программы»: без вкладок, адресной строки и панелей; без перевода, приветствий, «браузер по умолчанию»
ff_profile() {
  local p="$1"
  mkdir -p "$p/chrome" || return 1
  cat > "$p/user.js" <<'EOF'
// Unbound Soundtrack — окно программы, не браузер. Файл пишет лаунчер (app/steamos/start.sh) при каждом запуске.
user_pref("toolkit.legacyUserProfileCustomizations.stylesheets", true);
user_pref("browser.tabs.inTitlebar", 0);
user_pref("browser.toolbars.bookmarks.visibility", "never");
user_pref("sidebar.revamp", false);
user_pref("sidebar.verticalTabs", false);
user_pref("browser.shell.checkDefaultBrowser", false);
user_pref("browser.startup.page", 0);
user_pref("browser.startup.homepage_override.mstone", "ignore");
user_pref("startup.homepage_welcome_url", "");
user_pref("startup.homepage_welcome_url.additional", "");
user_pref("browser.aboutwelcome.enabled", false);
user_pref("trailhead.firstrun.didSeeAboutWelcome", true);
user_pref("browser.preonboarding.enabled", false);
user_pref("datareporting.policy.dataSubmissionPolicyBypassNotification", true);
user_pref("datareporting.policy.firstRunURL", "");
user_pref("toolkit.telemetry.reportingpolicy.firstRun", false);
user_pref("browser.translations.enable", false);
user_pref("browser.translations.automaticallyPopup", false);
user_pref("browser.sessionstore.resume_from_crash", false);
user_pref("browser.tabs.warnOnClose", false);
user_pref("browser.warnOnQuit", false);
user_pref("browser.newtabpage.enabled", false);
user_pref("extensions.pocket.enabled", false);
user_pref("media.autoplay.default", 0);
EOF
  cat > "$p/chrome/userChrome.css" <<'EOF'
/* Unbound Soundtrack — окно программы: прячем все панели браузера (пишет лаунчер app/steamos/start.sh) */
#TabsToolbar, #nav-bar, #PersonalToolbar, #toolbar-menubar, #sidebar-main, #sidebar-box, #sidebar-splitter,
#notifications-toolbar, #tab-notification-deck { visibility: collapse !important; }
#navigator-toolbox { border-bottom: none !important; }
EOF
  [ -f "$p/xulstore.json" ] || echo '{"chrome://browser/content/browser.xhtml":{"main-window":{"sizemode":"maximized"}}}' > "$p/xulstore.json"
}

open_window() {   # url
  local url="$1" id b prof cr="--no-first-run --no-default-browser-check --disable-features=Translate --window-size=1280,800"
  # 1) Chromium-семейство — режим приложения, как Edge --app на Windows
  for id in com.google.Chrome org.chromium.Chromium com.microsoft.Edge com.brave.Browser io.github.ungoogled_software.ungoogled_chromium com.vivaldi.Vivaldi; do
    if flatpak info "$id" >/dev/null 2>&1; then
      prof="$HOME/.var/app/$id/data/unbound-soundtrack-window"; mkdir -p "$prof"
      echo "window: flatpak $id --app"
      flatpak run "$id" --app="$url" --user-data-dir="$prof" $cr >/dev/null 2>&1 9>&- &
      return
    fi
  done
  for b in chromium chromium-browser google-chrome-stable google-chrome microsoft-edge-stable microsoft-edge brave-browser brave vivaldi-stable; do
    if command -v "$b" >/dev/null 2>&1; then
      prof="$DATA/unbound-soundtrack-window-$b"; mkdir -p "$prof"
      echo "window: $b --app"
      "$b" --app="$url" --user-data-dir="$prof" $cr >/dev/null 2>&1 9>&- &
      return
    fi
  done
  # 2) Firefox — свой профиль без панелей (обычный Firefox человека не трогаем: другой профиль — другой процесс)
  if flatpak info org.mozilla.firefox >/dev/null 2>&1; then
    prof="$HOME/.var/app/org.mozilla.firefox/data/unbound-soundtrack-window"   # своя папка flatpak — песочница Firefox ее видит
    if ff_profile "$prof"; then
      echo "window: flatpak Firefox, profile $prof"
      flatpak run org.mozilla.firefox --profile "$prof" --new-window "$url" >/dev/null 2>&1 9>&- &
      return
    fi
  fi
  if command -v firefox >/dev/null 2>&1; then
    prof="$DATA/unbound-soundtrack-window-firefox"
    if ff_profile "$prof"; then
      echo "window: firefox, profile $prof"
      firefox --profile "$prof" --new-window "$url" >/dev/null 2>&1 9>&- &
      return
    fi
  fi
  # 3) браузер по умолчанию — обычной вкладкой
  echo "window: xdg-open (default browser)"
  xdg-open "$url" >/dev/null 2>&1 9>&- &
}

read_port() { [ -f "$DATA/port.txt" ] && tr -dc 0-9 < "$DATA/port.txt"; }

# пункт «Unbound Soundtrack» в меню приложений (Ваня 29.11 «да»): Plasma 6 спрашивает «Це запустить програму…» про КАЖДЫЙ .desktop вне меню
# (exec-бит и «#!» не помогают), а из меню запускает без вопроса; там же правой кнопкой — «Добавить в Steam».
# Нет пункта или он ведет в другую папку (перенесли / обновились) — пишем заново.
# Папку потом перенесли / удалили / вынули SD — пункт не молчит: Exec сам проверяет start.sh, нет его — окно с подсказкой (kdialog → zenity → уведомление).
# Текст — в самой строке Exec, на языке L (texts.sh тогда уже нет); сменили язык — строка другая, пункт перепишется (дебаг 29.11 Н9)
MENU="$HOME/.local/share/applications/unbound-soundtrack.desktop"
dq() { printf '%s' "$1" | sed -e 's/[\\"`$]/\\&/g' -e 's/\\/\\\\/g' -e 's/%/%%/g'; }   # путь для Exec .desktop: кавычки по стандарту + экранирование строки; «%» → «%%» (иначе KIO раскроет %k / %f… в пути; дебаг 29.11 Н8)
MENU_MISS='[ -f "$0" ] && exec bash "$0"; t="Unbound Soundtrack"; if command -v kdialog >/dev/null 2>&1; then kdialog --title "$t" --error "$1"; elif command -v zenity >/dev/null 2>&1; then zenity --error --title="$t" --no-markup --text="$1"; else notify-send -a "$t" "$t" "$1"; fi'
install_menu() {
  local ex="Exec=bash -c \"$(dq "$MENU_MISS")\" \"$(dq "$HERE/start.sh")\" \"$(dq "$(t moved | tr '\n' ' ')")\""
  [ -f "$MENU" ] && grep -qxF "$ex" "$MENU" && return 0
  mkdir -p "$(dirname "$MENU")" || return 1
  { echo "[Desktop Entry]"; echo "Type=Application"; echo "Name=Unbound Soundtrack"
    echo "Comment=Your own songs in Need for Speed Unbound"; echo "Comment[uk]=Свої пісні в Need for Speed Unbound"; echo "Comment[ru]=Свои песни в Need for Speed Unbound"
    echo "$ex"; echo "Icon=$ICON"; echo "Terminal=false"; echo "Categories=Game;"
  } > "$MENU.tmp$$" && chmod 755 "$MENU.tmp$$" && mv -f "$MENU.tmp$$" "$MENU" && echo "menu entry: $MENU" || { rm -f "$MENU.tmp$$"; return 1; }
  command -v kbuildsycoca6 >/dev/null 2>&1 && { kbuildsycoca6 >/dev/null 2>&1 9>&- & }
  return 0
}

# 1. папка программы распакована целиком и в нее можно писать
if [ ! -f "$EXE" ] || [ ! -d "$APP/app/frosty" ]; then err "$(t noexe)"; exit 1; fi
if ! mkdir -p "$DATA" 2>/dev/null || ! touch "$DATA/.steamos-write-test" 2>/dev/null; then err "$(printf "$(t nowrite)" "$APP")"; exit 1; fi
rm -f "$DATA/.steamos-write-test"
[ -f "$LOG" ] && [ "$(stat -c %s "$LOG" 2>/dev/null || echo 0)" -gt 2000000 ] && mv -f "$LOG" "$LOG.old"
exec >>"$LOG" 2>&1
echo "=== $(date '+%F %T') start.sh, folder: $APP"

# 2. значок в .desktop — абсолютный путь (относительный .desktop не понимает); папку перенесли — поправим снова
if [ -n "$DESK" ] && [ -f "$DESK" ] && [ -w "$DESK" ] && [ "$ICON" != steam ] && ! grep -qxF "Icon=$ICON" "$DESK"; then
  tmp="$DESK.tmp$$"
  while IFS= read -r line || [ -n "$line" ]; do
    case "$line" in Icon=*) printf 'Icon=%s\n' "$ICON";; *) printf '%s\n' "$line";; esac
  done < "$DESK" > "$tmp" && chmod --reference="$DESK" "$tmp" && mv -f "$tmp" "$DESK" || rm -f "$tmp"
fi

# 3. уже запущена — только открыть окно заново (порт пишет сама программа)
exec 9>"$DATA/steamos.lock"
if ! flock -n 9; then
  port="$(read_port)"
  echo "already running, port ${port:-?}"
  if [ -n "$port" ] && curl -sf -m 2 "http://127.0.0.1:$port/api/ping" 2>/dev/null | grep -q '"ok"'; then   # ответ именно программы: на старом порту может сидеть чужой сервер
    # сервер жив; пинг держит программу: окно только что закрыли — без пинга она выйдет через 6 с после /api/bye, раньше нового окна (дебаг 29.11 Н3)
    # окно программы уже открыто (браузер со своим профилем «unbound-soundtrack-window…») — второе не открываем (песочница SteamOS п.8);
    # только что закрытое окно гаснет за 1,1–1,3 с (Deck, и под нагрузкой) — ждем до 2,5 с, прежде чем считать его открытым (Н3)
    w=0; while pgrep -f -- "(--profile|--user-data-dir=).*unbound-soundtrack-window" >/dev/null 2>&1; do
      [ "$w" -ge 5 ] && { echo "window already open"; note "$(t running_open)" 5; exit 0; }
      w=$((w + 1)); sleep 0.5
    done
    open_window "http://127.0.0.1:$port/"
    note "$(t running)" 5
    exit 0
  fi
  # сервер не отвечает и порта нет — идет запуск (окно языка / «что будет» / Proton готовит префикс): молча, окно откроет первый щелчок (Н2)
  [ -n "$port" ] || { echo "starting, no port yet - nothing to do"; exit 0; }
  # порт есть, а сервер молчит — программа как раз выходит: ждем ее и запускаем заново (Н3)
  flock -w 15 9 || { echo "no server, still busy after 15 s"; exit 0; }
  echo "previous run ended - starting again"
fi

# 4. Steam и все его библиотеки (SD-карта и т.п.)
STEAM=""
for d in "$HOME/.local/share/Steam" "$HOME/.steam/steam" "$HOME/.steam/root" "$HOME/.var/app/com.valvesoftware.Steam/.local/share/Steam"; do
  if [ -d "$d/steamapps" ]; then STEAM="$(readlink -f "$d")"; break; fi
done
[ -n "$STEAM" ] || { err "$(t nosteam)"; exit 1; }
LIBS=("$STEAM")
have() { local x; for x in "${LIBS[@]}"; do [ "$x" = "$1" ] && return 0; done; return 1; }
if [ -f "$STEAM/steamapps/libraryfolders.vdf" ]; then
  while IFS= read -r p; do
    p="$(readlink -f "$p" 2>/dev/null)" || continue
    [ -d "$p/steamapps" ] && ! have "$p" && LIBS+=("$p")
  done < <(sed -n 's/^[[:space:]]*"path"[[:space:]]*"\(.*\)"[[:space:]]*$/\1/p' "$STEAM/steamapps/libraryfolders.vdf")
fi

# 5. Proton: Experimental (на нем проверено) → самый новый «Proton N» → свой из compatibilitytools.d (GE и т.п.)
PROTON=""
for l in "${LIBS[@]}"; do d="$l/steamapps/common/Proton - Experimental"; [ -f "$d/proton" ] && { PROTON="$d"; break; }; done
[ -n "$PROTON" ] || PROTON="$(for l in "${LIBS[@]}"; do for d in "$l"/steamapps/common/Proton\ [0-9]*; do
  [ -f "$d/proton" ] && printf '%s\t%s\n' "${d##*/Proton }" "$d"; done; done | sort -t"$(printf '\t')" -k1,1 -V -r | head -1 | cut -f2)"
[ -n "$PROTON" ] || PROTON="$(for d in "$STEAM"/compatibilitytools.d/*; do [ -f "$d/proton" ] && printf '%s\n' "$d"; done | sort -V -r | head -1)"
[ -n "$PROTON" ] || { err "$(t noproton)"; exit 1; }

# 6. контейнер, который требует этот Proton (Steam Linux Runtime), — как запускает Steam; нет его — Proton без контейнера
SLR=""
need="$(sed -n 's/.*"require_tool_appid"[[:space:]]*"\([0-9]*\)".*/\1/p' "$PROTON/toolmanifest.vdf" 2>/dev/null | head -1)"
if [ -n "$need" ]; then
  for l in "${LIBS[@]}"; do
    m="$l/steamapps/appmanifest_$need.acf"; [ -f "$m" ] || continue
    dir="$(sed -n 's/.*"installdir"[[:space:]]*"\(.*\)".*/\1/p' "$m" | head -1)"
    [ -n "$dir" ] && [ -f "$l/steamapps/common/$dir/_v2-entry-point" ] && { SLR="$l/steamapps/common/$dir"; break; }
  done
fi

# 7. первый запуск (Ваня 29.11: «ничего не объясняем, не хватает окна первого запуска», «нет выбора языка»):
#    язык (если программа еще не знает) → окно «что сейчас будет» на этом языке → язык в settings.json программы
first=0; [ -d "$PFX/pfx" ] || first=1
# настройки у программы есть: сам settings.json или след оборванного сохранения (.tmp / ~RF*.TMP — с него программа поднимется сама, App.cs Settings.Read);
# тогда язык не спрашиваем и свой settings.json не пишем — он закрыл бы программе дорогу к копии
has_settings() {
  local f; for f in "$DATA/settings.json" "$DATA/settings.json.tmp" "$DATA"/settings.json~RF*.TMP; do [ -f "$f" ] && return 0; done; return 1
}
if [ "$first" = 1 ]; then
  if ! has_settings; then
    items=(); for c in $LANG_CODES; do items+=("$c" "$(lang_name "$c")"); done
    pick=""
    if command -v kdialog >/dev/null 2>&1; then
      pick="$(kdialog --title "Unbound Soundtrack — Language" --icon "$ICON" --menu "Choose your language" "${items[@]}" 2>/dev/null)" || { echo "first start: language cancelled"; exit 0; }
    elif command -v zenity >/dev/null 2>&1; then
      pick="$(zenity --list --title="Unbound Soundtrack — Language" --text="Choose your language" --column=code --column=Language --hide-column=1 --print-column=1 --height=520 "${items[@]}" 2>/dev/null)" || { echo "first start: language cancelled"; exit 0; }
    fi
    [ -n "$pick" ] && L="$(lang_of "$pick")"
    echo "first start: language $L"
  fi
  ans=0
  # окно шире стандартного (656×386): иначе текст fr / pl / ko не влезает и kdialog прячет конец под прокрутку (дебаг 29.11 Н1)
  if command -v kdialog >/dev/null 2>&1; then
    kdialog --title "$(t intro_title)" --icon "$ICON" --yes-label "$(t intro_yes)" --no-label "$(t intro_no)" --geometry 760x400 --yesno "$(t intro)" >/dev/null 2>&1; ans=$?
  elif command -v zenity >/dev/null 2>&1; then
    zenity --question --title="$(t intro_title)" --ok-label="$(t intro_yes)" --cancel-label="$(t intro_no)" --no-markup --width=560 --text="$(t intro)" >/dev/null 2>&1; ans=$?
  fi
  if [ "$ans" != 0 ]; then echo "first start: cancelled ($ans)"; exit 0; fi
  # язык — программе (только если у нее еще нет настроек; остальное программа заполнит сама)
  has_settings || printf '{"lang":"%s"}' "$L" > "$DATA/settings.json"
fi

# >>> host helper (02.12.2026, обновление после 1.0.6: строку запуска в Steam программа вписывает сама — src/LinuxLaunch.cs)
# Программа под Proton (в контейнере Steam Runtime) не может закрыть / открыть Steam сама — просит лаунчер файлом data/host-req
# («<номер> <команда>»), ответ — data/host-ans («<номер> <ответ>»). Команды: ping → pong; steam-stop → stopped / notrunning / timeout /
# fromsteam / nocmd; steam-start → started / startslow / running / nocmd. Steam закрываем только по ее просьбе (кнопка «Вписати в Steam»).
HOST_REQ="$DATA/host-req"; HOST_ANS="$DATA/host-ans"; HOST_STOP_WAIT="${HOST_STOP_WAIT:-60}"; STEAM_FLATPAK=""; HOST_A=""
# программу запустил сам Steam (ярлык «Добавить в Steam», игровой режим): закроем Steam — закроется и она. Тогда Steam не трогаем.
# Переменные Steam смотрим здесь — ниже (шаг 8) лаунчер их убирает
FROM_STEAM=0
if [ -n "$SteamAppId$SteamGameId" ] || [ "$XDG_CURRENT_DESKTOP" = gamescope ] || [ -n "$GAMESCOPE_WAYLAND_DISPLAY" ]; then FROM_STEAM=1; fi
from_steam_tree() {   # среди предков лаунчера — Steam (steam / reaper / steam.sh)?
  local p=$$ c i=0
  while [ "${p:-0}" -gt 1 ] 2>/dev/null && [ "$i" -lt 40 ]; do
    c="$(cat "/proc/$p/comm" 2>/dev/null)"
    case "$c" in steam|reaper|steam.sh) return 0;; esac
    p="$(sed 's/.*) //' "/proc/$p/stat" 2>/dev/null | cut -d' ' -f2)"; i=$((i + 1))
  done
  return 1
}
steam_pids() {   # главный процесс клиента Steam (…/ubuntu12_32/steam) этого пользователя
  local p e
  for p in $(pgrep -u "$(id -u)" -x steam 2>/dev/null); do
    e="$(readlink "/proc/$p/exe" 2>/dev/null)"
    case "$e" in */ubuntu12_32/steam) echo "$p";; esac
  done
}
steam_run() {   # steam <аргументы> отдельно от лаунчера: без переменных Proton лаунчера, своя сессия (лаунчер выйдет — Steam останется), без замка 9
  ( unset STEAM_COMPAT_CLIENT_INSTALL_PATH STEAM_COMPAT_DATA_PATH STEAM_COMPAT_INSTALL_PATH STEAM_COMPAT_TOOL_PATHS
    cd "$HOME" || exit 1
    if [ -n "$STEAM_FLATPAK" ]; then setsid flatpak run com.valvesoftware.Steam "$@" >/dev/null 2>&1 </dev/null 9>&- &
    else setsid steam "$@" >/dev/null 2>&1 </dev/null 9>&- &
    fi )
}
steam_stop() {
  local i=0
  if [ "$FROM_STEAM" = 1 ] || from_steam_tree; then HOST_A=fromsteam; return; fi
  if [ -z "$(steam_pids)" ]; then HOST_A=notrunning; return; fi
  STEAM_FLATPAK=""
  if command -v flatpak >/dev/null 2>&1 && flatpak ps --columns=application 2>/dev/null | grep -qx com.valvesoftware.Steam; then STEAM_FLATPAK=1
  elif ! command -v steam >/dev/null 2>&1; then HOST_A=nocmd; return; fi
  steam_run -shutdown
  while [ -n "$(steam_pids)" ]; do
    [ "$i" -ge $((HOST_STOP_WAIT * 2)) ] && { HOST_A=timeout; return; }
    i=$((i + 1)); sleep 0.5
  done
  sleep 1   # запас: Steam дописал файлы и вышел
  HOST_A=stopped
}
steam_start() {
  local i=0
  [ -n "$(steam_pids)" ] && { HOST_A=running; return; }
  [ -n "$STEAM_FLATPAK" ] || command -v steam >/dev/null 2>&1 || { HOST_A=nocmd; return; }
  steam_run
  while [ -z "$(steam_pids)" ]; do
    [ "$i" -ge 60 ] && { HOST_A=startslow; return; }
    i=$((i + 1)); sleep 0.5
  done
  HOST_A=started
}
host_helper() {   # $1 — PID программы; пока она жива — ждем просьбы
  local n cmd
  rm -f "$HOST_REQ" "$HOST_ANS"
  while kill -0 "$1" 2>/dev/null; do
    if [ -f "$HOST_REQ" ]; then
      n=""; cmd=""; read -r n cmd < "$HOST_REQ"; rm -f "$HOST_REQ"
      case "$cmd" in
        ping) HOST_A=pong;;
        steam-stop) steam_stop;;
        steam-start) steam_start;;
        *) HOST_A=unknown;;
      esac
      echo "host: $cmd -> $HOST_A"
      printf '%s %s\n' "$n" "$HOST_A" > "$HOST_ANS.tmp" && mv -f "$HOST_ANS.tmp" "$HOST_ANS"
    fi
    sleep 0.3
  done
}
# <<< host helper

# 8. запуск: программа без своего окна (--no-window), ждем ее сервер, окно открываем сами
mkdir -p "$PFX"
rm -f "$DATA/port.txt"
export STEAM_COMPAT_CLIENT_INSTALL_PATH="$STEAM" STEAM_COMPAT_DATA_PATH="$PFX" STEAM_COMPAT_INSTALL_PATH="$APP"
unset SteamAppId SteamGameId SteamOverlayGameId
echo "libraries: ${LIBS[*]}"
echo "Proton: $PROTON | runtime: ${SLR:-none (need $need)} | prefix: $PFX (first: $first)"
if [ "$first" = 1 ]; then note "$(t first)" 25 12; else note "$(t start)" 6; fi   # гасим, когда окно открылось (note_close); погасить нечем — 12 с (Deck 30.11: окно через 13,5 с)
cd "$APP" || exit 1
t0=$(date +%s)
if [ -n "$SLR" ]; then
  export STEAM_COMPAT_TOOL_PATHS="$PROTON:$SLR"
  "$SLR/_v2-entry-point" --verb=waitforexitandrun -- "$PROTON/proton" waitforexitandrun "$EXE" --no-window "$@" 9>&- &
else
  "$PROTON/proton" run "$EXE" --no-window "$@" 9>&- &
fi
pid=$!
host_helper "$pid" 9>&- & hpid=$!   # строка запуска: просьбы программы закрыть / открыть Steam (host helper выше)
port=""
for i in $(seq 1 360); do   # до 3 минут: первый запуск — Proton делает префикс
  port="$(read_port)"
  [ -n "$port" ] && curl -s -o /dev/null -m 2 "http://127.0.0.1:$port/" && break
  kill -0 "$pid" 2>/dev/null || { port=""; break; }
  sleep 0.5
done
if [ -n "$port" ]; then
  echo "server up after $(( $(date +%s) - t0 )) s, port $port"; open_window "http://127.0.0.1:$port/"; note_close
  # первый запуск удался — «First Launch.desktop» → «Launch.desktop» (дальше программа запускается им же; Ваня 29.11: «написать, что это First Launch»)
  if [ -n "$DESK" ] && [ "$(basename "$DESK")" = "First Launch.desktop" ] && [ ! -e "$(dirname "$DESK")/Launch.desktop" ]; then
    mv -f "$DESK" "$(dirname "$DESK")/Launch.desktop" && echo "renamed: First Launch.desktop -> Launch.desktop"
  fi
  install_menu
else echo "no server"; note_close; fi
wait "$pid"; rc=$?
kill "$hpid" 2>/dev/null; rm -f "$HOST_REQ" "$HOST_ANS"
# программа вышла (сервер молчит) — убираем ее port.txt, иначе он остается со старым портом (дебаг 29.11 Н3)
[ -n "$port" ] && [ "$(read_port)" = "$port" ] && ! curl -s -o /dev/null -m 2 "http://127.0.0.1:$port/" && rm -f "$DATA/port.txt"
el=$(( $(date +%s) - t0 ))
echo "exit $rc after $el s"
# сервер ответил (окно открывали) — программа работала и упала: «несподівано закрилася», не «не запустилася» (дебаг 29.11 п. 20)
if [ "$rc" -ne 0 ] && [ "$el" -lt 60 ]; then k=failed; [ -n "$port" ] && k=crashed; err "$(printf "$(t "$k")" "$rc" "$LOG")"; fi
exit "$rc"
