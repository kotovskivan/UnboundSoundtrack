// Строка запуска в Steam на SteamOS / Linux: объяснение для игрока + «Вписати в Steam» (программа вписывает сама — src/LinuxLaunch.cs).
// 02.12.2026, обновление после 1.0.6. Ваня: «надо объяснять, а то я нихуя не понял как игрок», «чтоб программа сама вписывала».
// Подключается в index.html после i18n.js и dialog.js. Окна — обычные askYesNo / showBusy программы (без своих полос и цветов).
// Тексты ×14 — здесь же, при загрузке добавляются в I18N. Названия пунктов Steam — из файлов клиента Steam на Deck
// (tools/stend-soundtrack/polirovka-steamos-deck/steam-nazvaniya-punktov.json).
"use strict";

const LX_TEXT = {
  en: {
    lxLaunchT: `Steam launch option`,
    lxNeedHtml: `<p><b>Last step, once:</b> Steam has to start the game with a line that turns the mod on. Without this line the game won't see the mod's music.</p><p><b>Add to Steam</b> — the tool does it all: closes Steam for a minute, adds the line and opens Steam again. Your other Steam settings stay as they were, with a backup copy next to them.</p><p><b>Manually</b> — we'll show you step by step where to paste the line.</p>`,
    lxAuto: `Add to Steam`, lxHand: `Manually`, lxLaunchBtn: `Launch option`,
    lxStateOk: `<p>Steam launch option: ✓</p>`,
    lxStateNo: `<p>Steam launch option: <span class="warn">not set yet</span> — without it the game won't see the mod's music.</p>`,
    lxWorkT: `Adding the line to Steam`,
    lxStep_check: `Checking Steam settings…`, lxStep_stop: `Closing Steam — up to a minute…`, lxStep_write: `Adding the line…`, lxStep_start: `Opening Steam again…`, lxStep_done: `Done`,
    lxDoneT: `Line is in Steam`,
    lxDoneHtml: `<p>✓ Done: Steam now starts the game with the mod.</p><p>Launch Options now: <code>{line}</code></p>`,
    lxDoneWas: `<p><small>Before: <code>{a}</code> — yours is kept, ours is added.</small></p>`,
    lxDoneSteam: `<p>Steam is opening again — wait until it shows up. Then <b>Gaming Mode</b> → start the game as usual.</p>`,
    lxDoneClosed: `<p>Steam was closed — it stays closed. Then <b>Gaming Mode</b> → start the game as usual.</p>`,
    lxDoneBak: `Backup of the old Steam settings: {p}`,
    lxHandT: `Launch option — manually`,
    lxHandHtml: `<p>Without this line the game won't see the mod's music. You only paste it once.</p><ol class="lx-steps"><li><b>Copy the line</b> with the Copy button:{copy}</li><li>Open <b>Steam</b> here, in Desktop Mode (the Steam icon on the panel at the bottom, or in the app menu). Once you switch to Gaming Mode, the copied line is gone.</li><li><b>Library</b> → <b>Need for Speed Unbound</b> → ⚙ (gear on the right) → <b>Properties...</b></li><li><b>General</b> → the <b>Launch Options</b> field → paste the line: <b>Ctrl+V</b> or right-click → Paste (on the Deck, right-click is the left trigger <b>L2</b>). If the field already had something — clear it, or better press “Add to Steam”: the tool keeps yours.</li><li>Close the Properties window — Steam saves it by itself. Then <b>Gaming Mode</b> → start the game as usual.</li></ol>`,
    lxWait: `The tool will see the line by itself once Steam writes it to its file. Steam doesn't save settings right away (sometimes only when it closes), so the ✓ may not show up here. If the line is in the field — you're all set.`,
    lxSeen: `✓ Got it: the line is in Steam.`,
    lxWhy_gameRunning: `Close the game first: Steam can't be closed while it's running.`,
    lxWhy_fromSteam: `The tool was started from Steam: closing Steam would close it too. Paste the line manually — see below.`,
    lxWhy_steamBusy: `Steam didn't close within a minute — nothing was changed. Close Steam yourself and press “Add to Steam” again — or paste the line manually.`,
    lxWhy_noSteam: `Couldn't close Steam from here — nothing was changed. Paste the line manually.`,
    lxWhy_noConfig: `Couldn't find your account's Steam settings — nothing was changed. Paste the line manually.`,
    lxWhy_writeFail: `Couldn't write the line — Steam settings were put back as they were. Paste the line manually.`,
  },
  uk: {
    lxLaunchT: `Рядок запуску в Steam`,
    lxNeedHtml: `<p><b>Останній крок, один раз:</b> Steam має запускати гру з рядком, який вмикає мод. Без цього рядка гра не побачить музику мода.</p><p><b>Вписати в Steam</b> — програма все зробить сама: на хвилину закриє Steam, впише рядок і відкриє Steam знову. Решта налаштувань Steam лишається як була, копія — поруч.</p><p><b>Вручну</b> — покажемо по кроках, куди вставити рядок.</p>`,
    lxAuto: `Вписати в Steam`, lxHand: `Вручну`, lxLaunchBtn: `Рядок запуску`,
    lxStateOk: `<p>Рядок запуску в Steam: ✓</p>`,
    lxStateNo: `<p>Рядок запуску в Steam: <span class="warn">ще не вписаний</span> — без нього гра не побачить музику мода.</p>`,
    lxWorkT: `Вписую рядок у Steam`,
    lxStep_check: `Перевіряю налаштування Steam…`, lxStep_stop: `Закриваю Steam — до хвилини…`, lxStep_write: `Вписую рядок…`, lxStep_start: `Відкриваю Steam знову…`, lxStep_done: `Готово`,
    lxDoneT: `Рядок у Steam`,
    lxDoneHtml: `<p>✓ Готово: тепер Steam запускає гру з модом.</p><p>У параметрах запуску тепер: <code>{line}</code></p>`,
    lxDoneWas: `<p><small>Було: <code>{a}</code> — твоє лишилося, наше дописано.</small></p>`,
    lxDoneSteam: `<p>Steam відкривається знову — зачекай, поки з'явиться. Потім <b>Ігровий режим</b> → запускай гру як завжди.</p>`,
    lxDoneClosed: `<p>Steam був закритий — так і лишився. Потім <b>Ігровий режим</b> → запускай гру як завжди.</p>`,
    lxDoneBak: `Копія старих налаштувань Steam: {p}`,
    lxHandT: `Рядок запуску — вручну`,
    lxHandHtml: `<p>Без цього рядка гра не побачить музику мода. Вставити треба один раз.</p><ol class="lx-steps"><li><b>Скопіюй рядок</b> кнопкою «Копіювати»:{copy}</li><li>Відкрий <b>Steam</b> тут, у режимі робочого столу (значок Steam на панелі внизу або в меню програм). Після переходу в Ігровий режим скопійований рядок пропаде.</li><li><b>Бібліотека</b> → <b>Need for Speed Unbound</b> → ⚙ (шестерня праворуч) → <b>Властивості…</b></li><li><b>Загальне</b> → поле <b>Параметри запуску</b> → встав рядок: <b>Ctrl+V</b> або права кнопка → «Вставити» (на Deck права кнопка — лівий тригер <b>L2</b>). Якщо в полі вже щось було — зітри, або краще натисни «Вписати в Steam»: програма збереже твоє.</li><li>Закрий вікно властивостей — Steam запам'ятає сам. Далі <b>Ігровий режим</b> → запускай гру як завжди.</li></ol>`,
    lxWait: `Програма сама побачить рядок, коли Steam запише його у файл. Steam записує налаштування не одразу (буває — лише коли закривається), тож ✓ тут може й не з'явитися. Якщо рядок у полі стоїть — усе гаразд.`,
    lxSeen: `✓ Бачу: рядок у Steam є.`,
    lxWhy_gameRunning: `Спершу закрий гру: поки вона працює, Steam закривати не можна.`,
    lxWhy_fromSteam: `Програму запущено зі Steam: якщо закрити Steam, закриється й вона. Впиши рядок вручну — як нижче.`,
    lxWhy_steamBusy: `Steam не закрився за хвилину — нічого не змінено. Закрий Steam сам і натисни «Вписати в Steam» ще раз — або впиши вручну.`,
    lxWhy_noSteam: `Звідси не вийшло закрити Steam — нічого не змінено. Впиши рядок вручну.`,
    lxWhy_noConfig: `Не знайшлося налаштувань Steam твого акаунта — нічого не змінено. Впиши рядок вручну.`,
    lxWhy_writeFail: `Не вийшло записати рядок — налаштування Steam повернуто як були. Впиши рядок вручну.`,
  },
  ru: {
    lxLaunchT: `Строка запуска в Steam`,
    lxNeedHtml: `<p><b>Последний шаг, один раз:</b> Steam должен запускать игру со строкой, которая включает мод. Без этой строки игра не увидит музыку мода.</p><p><b>Вписать в Steam</b> — программа все сделает сама: на минуту закроет Steam, впишет строку и откроет Steam снова. Остальные настройки Steam останутся как были, копия — рядом.</p><p><b>Вручную</b> — покажем по шагам, куда вставить строку.</p>`,
    lxAuto: `Вписать в Steam`, lxHand: `Вручную`, lxLaunchBtn: `Строка запуска`,
    lxStateOk: `<p>Строка запуска в Steam: ✓</p>`,
    lxStateNo: `<p>Строка запуска в Steam: <span class="warn">еще не вписана</span> — без нее игра не увидит музыку мода.</p>`,
    lxWorkT: `Вписываю строку в Steam`,
    lxStep_check: `Проверяю настройки Steam…`, lxStep_stop: `Закрываю Steam — до минуты…`, lxStep_write: `Вписываю строку…`, lxStep_start: `Открываю Steam снова…`, lxStep_done: `Готово`,
    lxDoneT: `Строка в Steam`,
    lxDoneHtml: `<p>✓ Готово: теперь Steam запускает игру с модом.</p><p>В параметрах запуска теперь: <code>{line}</code></p>`,
    lxDoneWas: `<p><small>Было: <code>{a}</code> — твое осталось, наше дописано.</small></p>`,
    lxDoneSteam: `<p>Steam открывается снова — подожди, пока появится. Потом <b>Игровой режим</b> → запускай игру как обычно.</p>`,
    lxDoneClosed: `<p>Steam был закрыт — так и остался. Потом <b>Игровой режим</b> → запускай игру как обычно.</p>`,
    lxDoneBak: `Копия старых настроек Steam: {p}`,
    lxHandT: `Строка запуска — вручную`,
    lxHandHtml: `<p>Без этой строки игра не увидит музыку мода. Вставить нужно один раз.</p><ol class="lx-steps"><li><b>Скопируй строку</b> кнопкой «Копировать»:{copy}</li><li>Открой <b>Steam</b> здесь, в режиме рабочего стола (значок Steam на панели внизу или в меню программ). После перехода в Игровой режим скопированная строка пропадет.</li><li><b>Библиотека</b> → <b>Need for Speed Unbound</b> → ⚙ (шестеренка справа) → <b>Свойства...</b></li><li><b>Общие</b> → поле <b>Параметры запуска</b> → вставь строку: <b>Ctrl+V</b> или правая кнопка → «Вставить» (на Deck правая кнопка — левый триггер <b>L2</b>). Если в поле уже что-то было — сотри, или лучше нажми «Вписать в Steam»: программа сохранит твое.</li><li>Закрой окно свойств — Steam запомнит сам. Дальше <b>Игровой режим</b> → запускай игру как обычно.</li></ol>`,
    lxWait: `Программа сама увидит строку, когда Steam запишет ее в файл. Steam записывает настройки не сразу (бывает — только когда закрывается), так что ✓ здесь может и не появиться. Если строка в поле стоит — все в порядке.`,
    lxSeen: `✓ Вижу: строка в Steam есть.`,
    lxWhy_gameRunning: `Сначала закрой игру: пока она работает, Steam закрывать нельзя.`,
    lxWhy_fromSteam: `Программа запущена из Steam: если закрыть Steam, закроется и она. Впиши строку вручную — как ниже.`,
    lxWhy_steamBusy: `Steam не закрылся за минуту — ничего не изменено. Закрой Steam сам и нажми «Вписать в Steam» еще раз — или впиши вручную.`,
    lxWhy_noSteam: `Отсюда не получилось закрыть Steam — ничего не изменено. Впиши строку вручную.`,
    lxWhy_noConfig: `Не нашлось настроек Steam твоего аккаунта — ничего не изменено. Впиши строку вручную.`,
    lxWhy_writeFail: `Не получилось записать строку — настройки Steam возвращены как были. Впиши строку вручную.`,
  },
  pl: {
    lxLaunchT: `Opcja uruchamiania w Steam`,
    lxNeedHtml: `<p><b>Ostatni krok, jeden raz:</b> Steam musi uruchamiać grę z linią, która włącza moda. Bez tej linii gra nie zobaczy muzyki z moda.</p><p><b>Wpisz do Steam</b> — program zrobi wszystko sam: na minutę zamknie Steam, wpisze linię i otworzy Steam ponownie. Pozostałe ustawienia Steam zostają bez zmian, kopia — obok.</p><p><b>Ręcznie</b> — pokażemy krok po kroku, gdzie wkleić linię.</p>`,
    lxAuto: `Wpisz do Steam`, lxHand: `Ręcznie`, lxLaunchBtn: `Opcja uruchamiania`,
    lxStateOk: `<p>Opcja uruchamiania w Steam: ✓</p>`,
    lxStateNo: `<p>Opcja uruchamiania w Steam: <span class="warn">jeszcze nie wpisana</span> — bez niej gra nie zobaczy muzyki z moda.</p>`,
    lxWorkT: `Wpisuję linię do Steam`,
    lxStep_check: `Sprawdzam ustawienia Steam…`, lxStep_stop: `Zamykam Steam — do minuty…`, lxStep_write: `Wpisuję linię…`, lxStep_start: `Otwieram Steam ponownie…`, lxStep_done: `Gotowe`,
    lxDoneT: `Linia jest w Steam`,
    lxDoneHtml: `<p>✓ Gotowe: Steam uruchamia teraz grę z modem.</p><p>Opcje uruchamiania teraz: <code>{line}</code></p>`,
    lxDoneWas: `<p><small>Było: <code>{a}</code> — twoje zostało, nasze dopisane.</small></p>`,
    lxDoneSteam: `<p>Steam otwiera się ponownie — poczekaj, aż się pojawi. Potem <b>Tryb gry</b> → uruchom grę jak zwykle.</p>`,
    lxDoneClosed: `<p>Steam był zamknięty — i tak zostaje. Potem <b>Tryb gry</b> → uruchom grę jak zwykle.</p>`,
    lxDoneBak: `Kopia starych ustawień Steam: {p}`,
    lxHandT: `Opcja uruchamiania — ręcznie`,
    lxHandHtml: `<p>Bez tej linii gra nie zobaczy muzyki z moda. Wkleić trzeba tylko raz.</p><ol class="lx-steps"><li><b>Skopiuj linię</b> przyciskiem „Kopiuj”:{copy}</li><li>Otwórz <b>Steam</b> tutaj, w trybie pulpitu (ikona Steam na panelu na dole albo w menu aplikacji). Po przejściu do Trybu gry skopiowana linia zniknie.</li><li><b>Biblioteka</b> → <b>Need for Speed Unbound</b> → ⚙ (zębatka po prawej) → <b>Właściwości…</b></li><li><b>Ogólne</b> → pole <b>Opcje uruchamiania</b> → wklej linię: <b>Ctrl+V</b> albo prawy przycisk → „Wklej” (na Decku prawy przycisk to lewy spust <b>L2</b>). Jeśli w polu już coś było — usuń to albo lepiej naciśnij „Wpisz do Steam”: program zachowa twoje.</li><li>Zamknij okno właściwości — Steam zapamięta sam. Dalej <b>Tryb gry</b> → uruchom grę jak zwykle.</li></ol>`,
    lxWait: `Program sam zobaczy linię, gdy Steam zapisze ją do pliku. Steam nie zapisuje ustawień od razu (bywa, że dopiero przy zamykaniu), więc ✓ może się tu nie pojawić. Jeśli linia jest w polu — wszystko w porządku.`,
    lxSeen: `✓ Widzę: linia jest w Steam.`,
    lxWhy_gameRunning: `Najpierw zamknij grę: dopóki działa, Steam nie można zamknąć.`,
    lxWhy_fromSteam: `Program uruchomiono ze Steam: zamknięcie Steam zamknie też jego. Wklej linię ręcznie — jak niżej.`,
    lxWhy_steamBusy: `Steam nie zamknął się w ciągu minuty — nic nie zmieniono. Zamknij Steam sam i naciśnij „Wpisz do Steam” jeszcze raz — albo wklej ręcznie.`,
    lxWhy_noSteam: `Nie udało się stąd zamknąć Steam — nic nie zmieniono. Wklej linię ręcznie.`,
    lxWhy_noConfig: `Nie znaleziono ustawień Steam twojego konta — nic nie zmieniono. Wklej linię ręcznie.`,
    lxWhy_writeFail: `Nie udało się zapisać linii — ustawienia Steam przywrócono. Wklej linię ręcznie.`,
  },
  de: {
    lxLaunchT: `Startoption in Steam`,
    lxNeedHtml: `<p><b>Letzter Schritt, einmalig:</b> Steam muss das Spiel mit einer Zeile starten, die den Mod einschaltet. Ohne diese Zeile sieht das Spiel die Musik des Mods nicht.</p><p><b>In Steam eintragen</b> — das Programm macht alles selbst: schließt Steam für eine Minute, trägt die Zeile ein und öffnet Steam wieder. Deine übrigen Steam-Einstellungen bleiben, wie sie sind, eine Kopie liegt daneben.</p><p><b>Manuell</b> — wir zeigen dir Schritt für Schritt, wo die Zeile hinkommt.</p>`,
    lxAuto: `In Steam eintragen`, lxHand: `Manuell`, lxLaunchBtn: `Startoption`,
    lxStateOk: `<p>Startoption in Steam: ✓</p>`,
    lxStateNo: `<p>Startoption in Steam: <span class="warn">noch nicht eingetragen</span> — ohne sie sieht das Spiel die Musik des Mods nicht.</p>`,
    lxWorkT: `Trage die Zeile in Steam ein`,
    lxStep_check: `Prüfe die Steam-Einstellungen…`, lxStep_stop: `Schließe Steam — bis zu einer Minute…`, lxStep_write: `Trage die Zeile ein…`, lxStep_start: `Öffne Steam wieder…`, lxStep_done: `Fertig`,
    lxDoneT: `Zeile ist in Steam`,
    lxDoneHtml: `<p>✓ Fertig: Steam startet das Spiel jetzt mit dem Mod.</p><p>Startoptionen jetzt: <code>{line}</code></p>`,
    lxDoneWas: `<p><small>Vorher: <code>{a}</code> — deins bleibt, unseres ist dazugekommen.</small></p>`,
    lxDoneSteam: `<p>Steam öffnet sich wieder — warte, bis es da ist. Dann <b>Spielmodus</b> → starte das Spiel wie gewohnt.</p>`,
    lxDoneClosed: `<p>Steam war geschlossen — und bleibt es. Dann <b>Spielmodus</b> → starte das Spiel wie gewohnt.</p>`,
    lxDoneBak: `Kopie der alten Steam-Einstellungen: {p}`,
    lxHandT: `Startoption — manuell`,
    lxHandHtml: `<p>Ohne diese Zeile sieht das Spiel die Musik des Mods nicht. Einfügen musst du sie nur einmal.</p><ol class="lx-steps"><li><b>Kopiere die Zeile</b> mit „Kopieren“:{copy}</li><li>Öffne <b>Steam</b> hier im Desktop-Modus (Steam-Symbol in der Leiste unten oder im Anwendungsmenü). Nach dem Wechsel in den Spielmodus ist die kopierte Zeile weg.</li><li><b>Bibliothek</b> → <b>Need for Speed Unbound</b> → ⚙ (Zahnrad rechts) → <b>Eigenschaften</b></li><li><b>Allgemein</b> → Feld <b>Startoptionen</b> → Zeile einfügen: <b>Strg+V</b> oder Rechtsklick → „Einfügen“ (auf dem Deck ist der Rechtsklick der linke Trigger <b>L2</b>). Stand im Feld schon etwas — lösche es, oder besser: drücke „In Steam eintragen“, das Programm behält deins.</li><li>Schließe das Eigenschaften-Fenster — Steam speichert selbst. Dann <b>Spielmodus</b> → starte das Spiel wie gewohnt.</li></ol>`,
    lxWait: `Das Programm sieht die Zeile von selbst, sobald Steam sie in seine Datei schreibt. Steam speichert Einstellungen nicht sofort (manchmal erst beim Schließen), daher erscheint das ✓ hier vielleicht nicht. Steht die Zeile im Feld — passt alles.`,
    lxSeen: `✓ Gefunden: die Zeile ist in Steam.`,
    lxWhy_gameRunning: `Schließe zuerst das Spiel: solange es läuft, darf Steam nicht geschlossen werden.`,
    lxWhy_fromSteam: `Das Programm wurde aus Steam gestartet: schließt man Steam, schließt es sich mit. Füge die Zeile manuell ein — siehe unten.`,
    lxWhy_steamBusy: `Steam hat sich nicht innerhalb einer Minute geschlossen — nichts wurde geändert. Schließe Steam selbst und drücke noch einmal „In Steam eintragen“ — oder füge die Zeile manuell ein.`,
    lxWhy_noSteam: `Steam ließ sich von hier aus nicht schließen — nichts wurde geändert. Füge die Zeile manuell ein.`,
    lxWhy_noConfig: `Die Steam-Einstellungen deines Kontos wurden nicht gefunden — nichts wurde geändert. Füge die Zeile manuell ein.`,
    lxWhy_writeFail: `Die Zeile ließ sich nicht schreiben — die Steam-Einstellungen sind wieder wie vorher. Füge die Zeile manuell ein.`,
  },
  pt: {
    lxLaunchT: `Opção de inicialização na Steam`,
    lxNeedHtml: `<p><b>Último passo, uma vez só:</b> a Steam precisa abrir o jogo com uma linha que liga o mod. Sem essa linha, o jogo não enxerga a música do mod.</p><p><b>Colocar na Steam</b> — o programa faz tudo sozinho: fecha a Steam por um minuto, coloca a linha e abre a Steam de novo. As outras configurações da Steam ficam como estavam, com uma cópia ao lado.</p><p><b>Manualmente</b> — mostramos passo a passo onde colar a linha.</p>`,
    lxAuto: `Colocar na Steam`, lxHand: `Manualmente`, lxLaunchBtn: `Opção de inicialização`,
    lxStateOk: `<p>Opção de inicialização na Steam: ✓</p>`,
    lxStateNo: `<p>Opção de inicialização na Steam: <span class="warn">ainda não colocada</span> — sem ela, o jogo não enxerga a música do mod.</p>`,
    lxWorkT: `Colocando a linha na Steam`,
    lxStep_check: `Verificando as configurações da Steam…`, lxStep_stop: `Fechando a Steam — até um minuto…`, lxStep_write: `Colocando a linha…`, lxStep_start: `Abrindo a Steam de novo…`, lxStep_done: `Pronto`,
    lxDoneT: `Linha na Steam`,
    lxDoneHtml: `<p>✓ Pronto: agora a Steam abre o jogo com o mod.</p><p>Opções de inicialização agora: <code>{line}</code></p>`,
    lxDoneWas: `<p><small>Antes: <code>{a}</code> — o seu ficou, o nosso foi acrescentado.</small></p>`,
    lxDoneSteam: `<p>A Steam está abrindo de novo — espere ela aparecer. Depois <b>Modo de Jogo</b> → abra o jogo como sempre.</p>`,
    lxDoneClosed: `<p>A Steam estava fechada — e continua assim. Depois <b>Modo de Jogo</b> → abra o jogo como sempre.</p>`,
    lxDoneBak: `Cópia das configurações antigas da Steam: {p}`,
    lxHandT: `Opção de inicialização — manualmente`,
    lxHandHtml: `<p>Sem essa linha, o jogo não enxerga a música do mod. Basta colar uma vez.</p><ol class="lx-steps"><li><b>Copie a linha</b> com o botão “Copiar”:{copy}</li><li>Abra a <b>Steam</b> aqui, no Modo Área de Trabalho (ícone da Steam no painel embaixo ou no menu de aplicativos). Ao passar para o Modo de Jogo, a linha copiada se perde.</li><li><b>Biblioteca</b> → <b>Need for Speed Unbound</b> → ⚙ (engrenagem à direita) → <b>Propriedades...</b></li><li><b>Geral</b> → campo <b>Opções de inicialização</b> → cole a linha: <b>Ctrl+V</b> ou botão direito → “Colar” (no Deck, o botão direito é o gatilho esquerdo <b>L2</b>). Se o campo já tinha algo — apague, ou melhor, aperte “Colocar na Steam”: o programa mantém o seu.</li><li>Feche a janela de propriedades — a Steam salva sozinha. Depois <b>Modo de Jogo</b> → abra o jogo como sempre.</li></ol>`,
    lxWait: `O programa vê a linha sozinho quando a Steam gravar no arquivo. A Steam não grava as configurações na hora (às vezes só quando fecha), então o ✓ pode não aparecer aqui. Se a linha está no campo — está tudo certo.`,
    lxSeen: `✓ Achei: a linha está na Steam.`,
    lxWhy_gameRunning: `Feche o jogo primeiro: enquanto ele roda, a Steam não pode ser fechada.`,
    lxWhy_fromSteam: `O programa foi aberto pela Steam: fechar a Steam fecharia ele também. Cole a linha manualmente — veja abaixo.`,
    lxWhy_steamBusy: `A Steam não fechou em um minuto — nada foi alterado. Feche a Steam você mesmo e aperte “Colocar na Steam” de novo — ou cole manualmente.`,
    lxWhy_noSteam: `Não deu para fechar a Steam daqui — nada foi alterado. Cole a linha manualmente.`,
    lxWhy_noConfig: `Não encontrei as configurações da Steam da sua conta — nada foi alterado. Cole a linha manualmente.`,
    lxWhy_writeFail: `Não deu para gravar a linha — as configurações da Steam voltaram ao que eram. Cole a linha manualmente.`,
  },
  es: {
    lxLaunchT: `Parámetro de inicio en Steam`,
    lxNeedHtml: `<p><b>Último paso, una sola vez:</b> Steam tiene que iniciar el juego con una línea que activa el mod. Sin esta línea, el juego no verá la música del mod.</p><p><b>Poner en Steam</b> — el programa lo hace todo: cierra Steam un minuto, pone la línea y vuelve a abrir Steam. El resto de tus ajustes de Steam quedan igual, con una copia al lado.</p><p><b>A mano</b> — te mostramos paso a paso dónde pegar la línea.</p>`,
    lxAuto: `Poner en Steam`, lxHand: `A mano`, lxLaunchBtn: `Parámetro de inicio`,
    lxStateOk: `<p>Parámetro de inicio en Steam: ✓</p>`,
    lxStateNo: `<p>Parámetro de inicio en Steam: <span class="warn">aún no puesto</span> — sin él, el juego no verá la música del mod.</p>`,
    lxWorkT: `Poniendo la línea en Steam`,
    lxStep_check: `Revisando los ajustes de Steam…`, lxStep_stop: `Cerrando Steam — hasta un minuto…`, lxStep_write: `Poniendo la línea…`, lxStep_start: `Abriendo Steam de nuevo…`, lxStep_done: `Listo`,
    lxDoneT: `La línea está en Steam`,
    lxDoneHtml: `<p>✓ Listo: ahora Steam inicia el juego con el mod.</p><p>Parámetros de inicio ahora: <code>{line}</code></p>`,
    lxDoneWas: `<p><small>Antes: <code>{a}</code> — lo tuyo se queda, lo nuestro se añadió.</small></p>`,
    lxDoneSteam: `<p>Steam se está abriendo de nuevo — espera a que aparezca. Luego <b>Modo de juego</b> → inicia el juego como siempre.</p>`,
    lxDoneClosed: `<p>Steam estaba cerrado — y así se queda. Luego <b>Modo de juego</b> → inicia el juego como siempre.</p>`,
    lxDoneBak: `Copia de los ajustes anteriores de Steam: {p}`,
    lxHandT: `Parámetro de inicio — a mano`,
    lxHandHtml: `<p>Sin esta línea, el juego no verá la música del mod. Solo hay que pegarla una vez.</p><ol class="lx-steps"><li><b>Copia la línea</b> con el botón «Copiar»:{copy}</li><li>Abre <b>Steam</b> aquí, en el Modo escritorio (icono de Steam en el panel de abajo o en el menú de aplicaciones). Al pasar al Modo de juego, la línea copiada se pierde.</li><li><b>Biblioteca</b> → <b>Need for Speed Unbound</b> → ⚙ (engranaje a la derecha) → <b>Propiedades...</b></li><li><b>General</b> → campo <b>Parámetros de inicio</b> → pega la línea: <b>Ctrl+V</b> o clic derecho → «Pegar» (en la Deck, el clic derecho es el gatillo izquierdo <b>L2</b>). Si el campo ya tenía algo — bórralo, o mejor pulsa «Poner en Steam»: el programa conserva lo tuyo.</li><li>Cierra la ventana de propiedades — Steam lo guarda solo. Luego <b>Modo de juego</b> → inicia el juego como siempre.</li></ol>`,
    lxWait: `El programa verá la línea solo cuando Steam la escriba en su archivo. Steam no guarda los ajustes al momento (a veces solo al cerrarse), así que el ✓ puede no aparecer aquí. Si la línea está en el campo, todo está bien.`,
    lxSeen: `✓ Listo: la línea está en Steam.`,
    lxWhy_gameRunning: `Cierra el juego primero: mientras está abierto, no se puede cerrar Steam.`,
    lxWhy_fromSteam: `El programa se abrió desde Steam: al cerrar Steam, se cerraría también. Pega la línea a mano, como abajo.`,
    lxWhy_steamBusy: `Steam no se cerró en un minuto — no se cambió nada. Cierra Steam tú mismo y pulsa «Poner en Steam» otra vez, o pégala a mano.`,
    lxWhy_noSteam: `No se pudo cerrar Steam desde aquí — no se cambió nada. Pega la línea a mano.`,
    lxWhy_noConfig: `No se encontraron los ajustes de Steam de tu cuenta — no se cambió nada. Pega la línea a mano.`,
    lxWhy_writeFail: `No se pudo escribir la línea — los ajustes de Steam quedaron como estaban. Pega la línea a mano.`,
  },
  fr: {
    lxLaunchT: `Option de lancement Steam`,
    lxNeedHtml: `<p><b>Dernière étape, une seule fois :</b> Steam doit lancer le jeu avec une ligne qui active le mod. Sans cette ligne, le jeu ne verra pas la musique du mod.</p><p><b>Mettre dans Steam</b> — le programme fait tout : il ferme Steam une minute, ajoute la ligne et rouvre Steam. Tes autres réglages Steam restent tels quels, avec une copie à côté.</p><p><b>À la main</b> — on te montre étape par étape où coller la ligne.</p>`,
    lxAuto: `Mettre dans Steam`, lxHand: `À la main`, lxLaunchBtn: `Option de lancement`,
    lxStateOk: `<p>Option de lancement Steam : ✓</p>`,
    lxStateNo: `<p>Option de lancement Steam : <span class="warn">pas encore ajoutée</span> — sans elle, le jeu ne verra pas la musique du mod.</p>`,
    lxWorkT: `Ajout de la ligne dans Steam`,
    lxStep_check: `Vérification des réglages Steam…`, lxStep_stop: `Fermeture de Steam — jusqu'à une minute…`, lxStep_write: `Ajout de la ligne…`, lxStep_start: `Réouverture de Steam…`, lxStep_done: `Terminé`,
    lxDoneT: `Ligne ajoutée dans Steam`,
    lxDoneHtml: `<p>✓ Terminé : Steam lance maintenant le jeu avec le mod.</p><p>Options de lancement maintenant : <code>{line}</code></p>`,
    lxDoneWas: `<p><small>Avant : <code>{a}</code> — le tien est gardé, le nôtre est ajouté.</small></p>`,
    lxDoneSteam: `<p>Steam se rouvre — attends qu'il apparaisse. Ensuite <b>Mode Jeu</b> → lance le jeu comme d'habitude.</p>`,
    lxDoneClosed: `<p>Steam était fermé — il le reste. Ensuite <b>Mode Jeu</b> → lance le jeu comme d'habitude.</p>`,
    lxDoneBak: `Copie des anciens réglages Steam : {p}`,
    lxHandT: `Option de lancement — à la main`,
    lxHandHtml: `<p>Sans cette ligne, le jeu ne verra pas la musique du mod. Il suffit de la coller une fois.</p><ol class="lx-steps"><li><b>Copie la ligne</b> avec le bouton « Copier » :{copy}</li><li>Ouvre <b>Steam</b> ici, en Mode Bureau (icône Steam dans le panneau en bas ou dans le menu des applications). En passant en Mode Jeu, la ligne copiée est perdue.</li><li><b>Bibliothèque</b> → <b>Need for Speed Unbound</b> → ⚙ (roue dentée à droite) → <b>Propriétés...</b></li><li><b>Général</b> → champ <b>Options de lancement</b> → colle la ligne : <b>Ctrl+V</b> ou clic droit → « Coller » (sur le Deck, le clic droit, c'est la gâchette gauche <b>L2</b>). S'il y avait déjà quelque chose — efface-le, ou mieux, appuie sur « Mettre dans Steam » : le programme garde le tien.</li><li>Ferme la fenêtre des propriétés — Steam enregistre tout seul. Ensuite <b>Mode Jeu</b> → lance le jeu comme d'habitude.</li></ol>`,
    lxWait: `Le programme verra la ligne tout seul dès que Steam l'écrira dans son fichier. Steam n'enregistre pas ses réglages tout de suite (parfois seulement à la fermeture), donc le ✓ peut ne pas apparaître ici. Si la ligne est dans le champ, tout va bien.`,
    lxSeen: `✓ C'est bon : la ligne est dans Steam.`,
    lxWhy_gameRunning: `Ferme d'abord le jeu : tant qu'il tourne, on ne peut pas fermer Steam.`,
    lxWhy_fromSteam: `Le programme a été lancé depuis Steam : fermer Steam le fermerait aussi. Colle la ligne à la main — voir ci-dessous.`,
    lxWhy_steamBusy: `Steam ne s'est pas fermé en une minute — rien n'a été modifié. Ferme Steam toi-même et appuie encore sur « Mettre dans Steam » — ou colle la ligne à la main.`,
    lxWhy_noSteam: `Impossible de fermer Steam d'ici — rien n'a été modifié. Colle la ligne à la main.`,
    lxWhy_noConfig: `Réglages Steam de ton compte introuvables — rien n'a été modifié. Colle la ligne à la main.`,
    lxWhy_writeFail: `Impossible d'écrire la ligne — les réglages Steam ont été remis comme avant. Colle la ligne à la main.`,
  },
  it: {
    lxLaunchT: `Opzione di avvio in Steam`,
    lxNeedHtml: `<p><b>Ultimo passo, una volta sola:</b> Steam deve avviare il gioco con una riga che attiva il mod. Senza questa riga il gioco non vede la musica del mod.</p><p><b>Inserisci in Steam</b> — il programma fa tutto da solo: chiude Steam per un minuto, inserisce la riga e riapre Steam. Le altre impostazioni di Steam restano come sono, con una copia accanto.</p><p><b>A mano</b> — ti mostriamo passo per passo dove incollare la riga.</p>`,
    lxAuto: `Inserisci in Steam`, lxHand: `A mano`, lxLaunchBtn: `Opzione di avvio`,
    lxStateOk: `<p>Opzione di avvio in Steam: ✓</p>`,
    lxStateNo: `<p>Opzione di avvio in Steam: <span class="warn">non ancora inserita</span> — senza, il gioco non vede la musica del mod.</p>`,
    lxWorkT: `Inserisco la riga in Steam`,
    lxStep_check: `Controllo le impostazioni di Steam…`, lxStep_stop: `Chiudo Steam — fino a un minuto…`, lxStep_write: `Inserisco la riga…`, lxStep_start: `Riapro Steam…`, lxStep_done: `Fatto`,
    lxDoneT: `Riga in Steam`,
    lxDoneHtml: `<p>✓ Fatto: ora Steam avvia il gioco con il mod.</p><p>Opzioni di avvio ora: <code>{line}</code></p>`,
    lxDoneWas: `<p><small>Prima: <code>{a}</code> — il tuo è rimasto, il nostro è stato aggiunto.</small></p>`,
    lxDoneSteam: `<p>Steam si sta riaprendo — aspetta che compaia. Poi <b>Modalità gioco</b> → avvia il gioco come al solito.</p>`,
    lxDoneClosed: `<p>Steam era chiuso — e resta così. Poi <b>Modalità gioco</b> → avvia il gioco come al solito.</p>`,
    lxDoneBak: `Copia delle vecchie impostazioni di Steam: {p}`,
    lxHandT: `Opzione di avvio — a mano`,
    lxHandHtml: `<p>Senza questa riga il gioco non vede la musica del mod. Va incollata una volta sola.</p><ol class="lx-steps"><li><b>Copia la riga</b> con il pulsante «Copia»:{copy}</li><li>Apri <b>Steam</b> qui, in Modalità desktop (icona di Steam nel pannello in basso o nel menu delle applicazioni). Passando alla Modalità gioco, la riga copiata si perde.</li><li><b>Libreria</b> → <b>Need for Speed Unbound</b> → ⚙ (ingranaggio a destra) → <b>Proprietà...</b></li><li><b>Generali</b> → campo <b>Opzioni di avvio</b> → incolla la riga: <b>Ctrl+V</b> o clic destro → «Incolla» (sul Deck il clic destro è il grilletto sinistro <b>L2</b>). Se nel campo c'era già qualcosa — cancellalo, o meglio premi «Inserisci in Steam»: il programma tiene il tuo.</li><li>Chiudi la finestra delle proprietà — Steam salva da solo. Poi <b>Modalità gioco</b> → avvia il gioco come al solito.</li></ol>`,
    lxWait: `Il programma vedrà la riga da solo quando Steam la scriverà nel suo file. Steam non salva subito le impostazioni (a volte solo alla chiusura), quindi il ✓ qui potrebbe non comparire. Se la riga è nel campo, va tutto bene.`,
    lxSeen: `✓ Trovata: la riga è in Steam.`,
    lxWhy_gameRunning: `Prima chiudi il gioco: finché è aperto, Steam non si può chiudere.`,
    lxWhy_fromSteam: `Il programma è stato avviato da Steam: chiudendo Steam si chiuderebbe anche lui. Incolla la riga a mano — come sotto.`,
    lxWhy_steamBusy: `Steam non si è chiuso entro un minuto — nulla è stato cambiato. Chiudi Steam tu e premi di nuovo «Inserisci in Steam» — oppure incolla a mano.`,
    lxWhy_noSteam: `Non è stato possibile chiudere Steam da qui — nulla è stato cambiato. Incolla la riga a mano.`,
    lxWhy_noConfig: `Impostazioni di Steam del tuo account non trovate — nulla è stato cambiato. Incolla la riga a mano.`,
    lxWhy_writeFail: `Non è stato possibile scrivere la riga — le impostazioni di Steam sono tornate com'erano. Incolla la riga a mano.`,
  },
  tr: {
    lxLaunchT: `Steam başlatma seçeneği`,
    lxNeedHtml: `<p><b>Son adım, bir kerelik:</b> Steam oyunu modu açan bir satırla başlatmalı. Bu satır olmadan oyun modun müziğini görmez.</p><p><b>Steam'e yaz</b> — program her şeyi kendisi yapar: Steam'i bir dakikalığına kapatır, satırı yazar ve Steam'i yeniden açar. Diğer Steam ayarların olduğu gibi kalır, yedeği yanında durur.</p><p><b>Elle</b> — satırı nereye yapıştıracağını adım adım gösteririz.</p>`,
    lxAuto: `Steam'e yaz`, lxHand: `Elle`, lxLaunchBtn: `Başlatma seçeneği`,
    lxStateOk: `<p>Steam başlatma seçeneği: ✓</p>`,
    lxStateNo: `<p>Steam başlatma seçeneği: <span class="warn">henüz yazılmadı</span> — o olmadan oyun modun müziğini görmez.</p>`,
    lxWorkT: `Satır Steam'e yazılıyor`,
    lxStep_check: `Steam ayarları kontrol ediliyor…`, lxStep_stop: `Steam kapatılıyor — bir dakikaya kadar…`, lxStep_write: `Satır yazılıyor…`, lxStep_start: `Steam yeniden açılıyor…`, lxStep_done: `Tamam`,
    lxDoneT: `Satır Steam'de`,
    lxDoneHtml: `<p>✓ Tamam: Steam artık oyunu modla başlatıyor.</p><p>Başlatma seçenekleri şimdi: <code>{line}</code></p>`,
    lxDoneWas: `<p><small>Önceden: <code>{a}</code> — seninki kaldı, bizimki eklendi.</small></p>`,
    lxDoneSteam: `<p>Steam yeniden açılıyor — görünmesini bekle. Sonra <b>Oyun Modu</b> → oyunu her zamanki gibi başlat.</p>`,
    lxDoneClosed: `<p>Steam kapalıydı — öyle kaldı. Sonra <b>Oyun Modu</b> → oyunu her zamanki gibi başlat.</p>`,
    lxDoneBak: `Eski Steam ayarlarının yedeği: {p}`,
    lxHandT: `Başlatma seçeneği — elle`,
    lxHandHtml: `<p>Bu satır olmadan oyun modun müziğini görmez. Yalnızca bir kez yapıştırman yeter.</p><ol class="lx-steps"><li><b>Satırı kopyala</b> — “Kopyala” düğmesiyle:{copy}</li><li><b>Steam</b>'i burada, Masaüstü Modu'nda aç (alttaki paneldeki Steam simgesi ya da uygulama menüsü). Oyun Modu'na geçince kopyalanan satır kaybolur.</li><li><b>Kütüphane</b> → <b>Need for Speed Unbound</b> → ⚙ (sağdaki çark) → <b>Özellikler...</b></li><li><b>Genel</b> → <b>Başlatma Seçenekleri</b> alanı → satırı yapıştır: <b>Ctrl+V</b> ya da sağ tık → “Yapıştır” (Deck'te sağ tık sol tetik <b>L2</b>'dir). Alanda zaten bir şey varsa — sil ya da daha iyisi “Steam'e yaz”a bas: program seninkini korur.</li><li>Özellikler penceresini kapat — Steam kendisi kaydeder. Sonra <b>Oyun Modu</b> → oyunu her zamanki gibi başlat.</li></ol>`,
    lxWait: `Steam satırı dosyasına yazınca program onu kendisi görür. Steam ayarları hemen kaydetmez (bazen yalnızca kapanırken), bu yüzden ✓ burada görünmeyebilir. Satır alanda duruyorsa her şey yolunda.`,
    lxSeen: `✓ Gördüm: satır Steam'de.`,
    lxWhy_gameRunning: `Önce oyunu kapat: oyun açıkken Steam kapatılamaz.`,
    lxWhy_fromSteam: `Program Steam'den başlatıldı: Steam'i kapatmak onu da kapatır. Satırı elle yapıştır — aşağıdaki gibi.`,
    lxWhy_steamBusy: `Steam bir dakika içinde kapanmadı — hiçbir şey değişmedi. Steam'i kendin kapat ve “Steam'e yaz”a yeniden bas — ya da elle yapıştır.`,
    lxWhy_noSteam: `Steam buradan kapatılamadı — hiçbir şey değişmedi. Satırı elle yapıştır.`,
    lxWhy_noConfig: `Hesabının Steam ayarları bulunamadı — hiçbir şey değişmedi. Satırı elle yapıştır.`,
    lxWhy_writeFail: `Satır yazılamadı — Steam ayarları eski haline döndürüldü. Satırı elle yapıştır.`,
  },
  zh: {
    lxLaunchT: `Steam 启动选项`,
    lxNeedHtml: `<p><b>最后一步，只需一次：</b>Steam 需要带着一行开启模组的参数来启动游戏。没有这一行，游戏就看不到模组里的音乐。</p><p><b>写入 Steam</b> —— 程序全部自动完成：把 Steam 关闭一分钟左右，写入这一行，再重新打开 Steam。Steam 的其他设置保持不变，旧设置的备份放在旁边。</p><p><b>手动</b> —— 我们一步步告诉你把这一行粘贴到哪里。</p>`,
    lxAuto: `写入 Steam`, lxHand: `手动`, lxLaunchBtn: `启动选项`,
    lxStateOk: `<p>Steam 启动选项：✓</p>`,
    lxStateNo: `<p>Steam 启动选项：<span class="warn">还没写入</span> —— 没有它，游戏就看不到模组里的音乐。</p>`,
    lxWorkT: `正在把这一行写入 Steam`,
    lxStep_check: `正在检查 Steam 设置…`, lxStep_stop: `正在关闭 Steam —— 最多一分钟…`, lxStep_write: `正在写入…`, lxStep_start: `正在重新打开 Steam…`, lxStep_done: `完成`,
    lxDoneT: `已写入 Steam`,
    lxDoneHtml: `<p>✓ 完成：现在 Steam 会带着模组启动游戏。</p><p>现在的启动选项：<code>{line}</code></p>`,
    lxDoneWas: `<p><small>原来是：<code>{a}</code> —— 你的内容保留了，我们的已补上。</small></p>`,
    lxDoneSteam: `<p>Steam 正在重新打开 —— 等它出现。然后进入<b>游戏模式</b> → 像平常一样启动游戏。</p>`,
    lxDoneClosed: `<p>Steam 原本是关着的 —— 现在也保持关闭。之后进入<b>游戏模式</b> → 像平常一样启动游戏。</p>`,
    lxDoneBak: `旧 Steam 设置的备份：{p}`,
    lxHandT: `启动选项 —— 手动`,
    lxHandHtml: `<p>没有这一行，游戏就看不到模组里的音乐。只需粘贴一次。</p><ol class="lx-steps"><li>用“复制”按钮<b>复制这一行</b>：{copy}</li><li>就在这里、在桌面模式中打开 <b>Steam</b>（底部面板上的 Steam 图标，或应用程序菜单）。切换到游戏模式后，复制的内容会丢失。</li><li><b>库</b> → <b>Need for Speed Unbound</b> → ⚙（右侧齿轮）→ <b>属性…</b></li><li><b>通用</b> → <b>启动选项</b> 输入框 → 粘贴：<b>Ctrl+V</b> 或右键 → “粘贴”（在 Deck 上，右键是左扳机 <b>L2</b>）。如果框里原本有内容 —— 删掉它，或者更好的办法：按“写入 Steam”，程序会保留你原来的内容。</li><li>关闭属性窗口 —— Steam 会自动保存。之后进入<b>游戏模式</b> → 像平常一样启动游戏。</li></ol>`,
    lxWait: `Steam 把这一行写进文件后，程序会自己看到。Steam 不会立刻保存设置（有时要等它关闭时才保存），所以这里可能不会出现 ✓。只要输入框里有这一行，就没问题。`,
    lxSeen: `✓ 看到了：这一行已在 Steam 里。`,
    lxWhy_gameRunning: `请先关闭游戏：游戏运行时不能关闭 Steam。`,
    lxWhy_fromSteam: `程序是从 Steam 启动的：关闭 Steam 会把它也关掉。请按下面的方法手动粘贴。`,
    lxWhy_steamBusy: `Steam 一分钟内没有关闭 —— 什么都没改。请自己关闭 Steam，再按一次“写入 Steam” —— 或者手动粘贴。`,
    lxWhy_noSteam: `无法从这里关闭 Steam —— 什么都没改。请手动粘贴这一行。`,
    lxWhy_noConfig: `找不到你账户的 Steam 设置 —— 什么都没改。请手动粘贴这一行。`,
    lxWhy_writeFail: `写入失败 —— Steam 设置已恢复原样。请手动粘贴这一行。`,
  },
  ja: {
    lxLaunchT: `Steam の起動オプション`,
    lxNeedHtml: `<p><b>最後のステップ（一度だけ）：</b>Steam が MOD を有効にする行を付けてゲームを起動する必要があります。この行がないと、ゲームは MOD の音楽を認識しません。</p><p><b>Steam に書き込む</b> — プログラムがすべて自動で行います：Steam を1分ほど閉じ、行を書き込み、Steam をもう一度開きます。Steam のほかの設定はそのまま。古い設定のコピーもそばに残します。</p><p><b>手動</b> — 行をどこに貼り付けるか、手順をひとつずつ説明します。</p>`,
    lxAuto: `Steam に書き込む`, lxHand: `手動`, lxLaunchBtn: `起動オプション`,
    lxStateOk: `<p>Steam の起動オプション：✓</p>`,
    lxStateNo: `<p>Steam の起動オプション：<span class="warn">まだ未設定</span> — これがないと、ゲームは MOD の音楽を認識しません。</p>`,
    lxWorkT: `Steam に行を書き込み中`,
    lxStep_check: `Steam の設定を確認中…`, lxStep_stop: `Steam を終了中（最大1分）…`, lxStep_write: `行を書き込み中…`, lxStep_start: `Steam をもう一度起動中…`, lxStep_done: `完了`,
    lxDoneT: `Steam に書き込みました`,
    lxDoneHtml: `<p>✓ 完了：これで Steam は MOD 付きでゲームを起動します。</p><p>現在の起動オプション：<code>{line}</code></p>`,
    lxDoneWas: `<p><small>以前：<code>{a}</code> — 元の内容は残し、こちらの分を追加しました。</small></p>`,
    lxDoneSteam: `<p>Steam がもう一度開きます。表示されるまで待ってください。そのあと <b>ゲームモード</b> → いつもどおりゲームを起動してください。</p>`,
    lxDoneClosed: `<p>Steam は閉じていたので、そのままにしました。そのあと <b>ゲームモード</b> → いつもどおりゲームを起動してください。</p>`,
    lxDoneBak: `古い Steam 設定のコピー：{p}`,
    lxHandT: `起動オプション — 手動`,
    lxHandHtml: `<p>この行がないと、ゲームは MOD の音楽を認識しません。貼り付けは一度だけで大丈夫です。</p><ol class="lx-steps"><li>「コピー」ボタンで<b>行をコピー</b>：{copy}</li><li>ここ、デスクトップモードのまま <b>Steam</b> を開きます（下のパネルの Steam アイコン、またはアプリケーションメニュー）。ゲームモードに切り替えると、コピーした行は消えてしまいます。</li><li><b>ライブラリ</b> → <b>Need for Speed Unbound</b> → ⚙（右側の歯車）→ <b>プロパティ...</b></li><li><b>一般</b> → <b>起動オプション</b> の欄 → 行を貼り付け：<b>Ctrl+V</b> または右クリック → 「貼り付け」（Deck では右クリックは左トリガー <b>L2</b>）。欄にすでに何か入っていたら消すか、「Steam に書き込む」を押してください。プログラムが元の内容を残します。</li><li>プロパティのウィンドウを閉じます。Steam が自動で保存します。そのあと <b>ゲームモード</b> → いつもどおりゲームを起動してください。</li></ol>`,
    lxWait: `Steam が行をファイルに書き込めば、プログラムが自動で確認します。Steam は設定をすぐには保存しません（閉じるときだけのこともあります）。そのため、ここに ✓ が出ないこともあります。欄に行が入っていれば大丈夫です。`,
    lxSeen: `✓ 確認しました：行は Steam に入っています。`,
    lxWhy_gameRunning: `先にゲームを閉じてください。ゲームの実行中は Steam を閉じられません。`,
    lxWhy_fromSteam: `このプログラムは Steam から起動されています。Steam を閉じるとプログラムも閉じてしまいます。下の手順で手動で貼り付けてください。`,
    lxWhy_steamBusy: `Steam が1分以内に閉じませんでした。何も変更していません。Steam を自分で閉じてから、もう一度「Steam に書き込む」を押すか、手動で貼り付けてください。`,
    lxWhy_noSteam: `ここから Steam を閉じられませんでした。何も変更していません。手動で貼り付けてください。`,
    lxWhy_noConfig: `あなたのアカウントの Steam 設定が見つかりませんでした。何も変更していません。手動で貼り付けてください。`,
    lxWhy_writeFail: `行を書き込めませんでした。Steam の設定は元に戻しました。手動で貼り付けてください。`,
  },
  ko: {
    lxLaunchT: `Steam 실행 옵션`,
    lxNeedHtml: `<p><b>마지막 단계, 한 번만:</b> Steam이 모드를 켜는 줄과 함께 게임을 실행해야 해요. 이 줄이 없으면 게임이 모드의 음악을 못 봐요.</p><p><b>Steam에 넣기</b> — 프로그램이 다 알아서 해요: Steam을 1분쯤 닫고, 줄을 넣고, Steam을 다시 열어요. 다른 Steam 설정은 그대로이고, 예전 설정의 복사본도 옆에 남겨요.</p><p><b>직접</b> — 줄을 어디에 붙여 넣는지 단계별로 보여 드려요.</p>`,
    lxAuto: `Steam에 넣기`, lxHand: `직접`, lxLaunchBtn: `실행 옵션`,
    lxStateOk: `<p>Steam 실행 옵션: ✓</p>`,
    lxStateNo: `<p>Steam 실행 옵션: <span class="warn">아직 안 넣음</span> — 이게 없으면 게임이 모드의 음악을 못 봐요.</p>`,
    lxWorkT: `Steam에 줄을 넣는 중`,
    lxStep_check: `Steam 설정을 확인하는 중…`, lxStep_stop: `Steam을 닫는 중 — 최대 1분…`, lxStep_write: `줄을 넣는 중…`, lxStep_start: `Steam을 다시 여는 중…`, lxStep_done: `완료`,
    lxDoneT: `Steam에 넣었어요`,
    lxDoneHtml: `<p>✓ 완료: 이제 Steam이 모드와 함께 게임을 실행해요.</p><p>지금 실행 옵션: <code>{line}</code></p>`,
    lxDoneWas: `<p><small>예전: <code>{a}</code> — 원래 내용은 그대로 두고 우리 것을 덧붙였어요.</small></p>`,
    lxDoneSteam: `<p>Steam이 다시 열리고 있어요 — 나타날 때까지 기다리세요. 그다음 <b>게임 모드</b> → 평소처럼 게임을 실행하세요.</p>`,
    lxDoneClosed: `<p>Steam이 닫혀 있었어요 — 그대로 두었어요. 그다음 <b>게임 모드</b> → 평소처럼 게임을 실행하세요.</p>`,
    lxDoneBak: `예전 Steam 설정 복사본: {p}`,
    lxHandT: `실행 옵션 — 직접`,
    lxHandHtml: `<p>이 줄이 없으면 게임이 모드의 음악을 못 봐요. 한 번만 붙여 넣으면 돼요.</p><ol class="lx-steps"><li>"복사" 버튼으로 <b>줄을 복사</b>하세요:{copy}</li><li>여기 데스크톱 모드에서 <b>Steam</b>을 여세요(아래 패널의 Steam 아이콘이나 앱 메뉴). 게임 모드로 넘어가면 복사한 줄이 사라져요.</li><li><b>라이브러리</b> → <b>Need for Speed Unbound</b> → ⚙(오른쪽 톱니바퀴) → <b>속성...</b></li><li><b>일반</b> → <b>실행 옵션</b> 칸 → 줄을 붙여 넣기: <b>Ctrl+V</b> 또는 오른쪽 클릭 → "붙여넣기"(Deck에서 오른쪽 클릭은 왼쪽 트리거 <b>L2</b>). 칸에 이미 뭔가 있었다면 지우거나, 그보다 "Steam에 넣기"를 누르세요. 프로그램이 원래 내용을 지켜요.</li><li>속성 창을 닫으세요 — Steam이 알아서 저장해요. 그다음 <b>게임 모드</b> → 평소처럼 게임을 실행하세요.</li></ol>`,
    lxWait: `Steam이 줄을 파일에 쓰면 프로그램이 알아서 확인해요. Steam은 설정을 바로 저장하지 않아서(닫힐 때만 저장할 때도 있어요) 여기에 ✓가 안 뜰 수도 있어요. 칸에 줄이 들어가 있으면 괜찮아요.`,
    lxSeen: `✓ 확인했어요: 줄이 Steam에 있어요.`,
    lxWhy_gameRunning: `먼저 게임을 닫으세요: 게임이 켜져 있는 동안에는 Steam을 닫을 수 없어요.`,
    lxWhy_fromSteam: `프로그램이 Steam에서 실행됐어요: Steam을 닫으면 프로그램도 닫혀요. 아래처럼 직접 붙여 넣으세요.`,
    lxWhy_steamBusy: `Steam이 1분 안에 닫히지 않았어요 — 아무것도 바꾸지 않았어요. Steam을 직접 닫고 "Steam에 넣기"를 다시 누르거나, 직접 붙여 넣으세요.`,
    lxWhy_noSteam: `여기서 Steam을 닫지 못했어요 — 아무것도 바꾸지 않았어요. 줄을 직접 붙여 넣으세요.`,
    lxWhy_noConfig: `계정의 Steam 설정을 찾지 못했어요 — 아무것도 바꾸지 않았어요. 줄을 직접 붙여 넣으세요.`,
    lxWhy_writeFail: `줄을 쓰지 못했어요 — Steam 설정은 원래대로 돌려놓았어요. 줄을 직접 붙여 넣으세요.`,
  },
  fi: {
    lxLaunchT: `Steamin käynnistysasetus`,
    lxNeedHtml: `<p><b>Viimeinen vaihe, kerran:</b> Steamin pitää käynnistää peli rivillä, joka kytkee modin päälle. Ilman tätä riviä peli ei näe modin musiikkia.</p><p><b>Lisää Steamiin</b> — ohjelma tekee kaiken itse: sulkee Steamin minuutiksi, lisää rivin ja avaa Steamin uudelleen. Muut Steam-asetuksesi pysyvät ennallaan, ja vanhoista jää kopio viereen.</p><p><b>Käsin</b> — näytämme vaihe vaiheelta, mihin rivi liitetään.</p>`,
    lxAuto: `Lisää Steamiin`, lxHand: `Käsin`, lxLaunchBtn: `Käynnistysasetus`,
    lxStateOk: `<p>Steamin käynnistysasetus: ✓</p>`,
    lxStateNo: `<p>Steamin käynnistysasetus: <span class="warn">ei vielä lisätty</span> — ilman sitä peli ei näe modin musiikkia.</p>`,
    lxWorkT: `Lisätään rivi Steamiin`,
    lxStep_check: `Tarkistetaan Steamin asetukset…`, lxStep_stop: `Suljetaan Steam — enintään minuutti…`, lxStep_write: `Lisätään rivi…`, lxStep_start: `Avataan Steam uudelleen…`, lxStep_done: `Valmis`,
    lxDoneT: `Rivi on Steamissa`,
    lxDoneHtml: `<p>✓ Valmis: Steam käynnistää nyt pelin modin kanssa.</p><p>Käynnistysasetukset nyt: <code>{line}</code></p>`,
    lxDoneWas: `<p><small>Ennen: <code>{a}</code> — sinun omasi jäi, meidän lisättiin.</small></p>`,
    lxDoneSteam: `<p>Steam avautuu uudelleen — odota, kunnes se näkyy. Sitten <b>Pelitila</b> → käynnistä peli tavalliseen tapaan.</p>`,
    lxDoneClosed: `<p>Steam oli suljettuna — ja jäi niin. Sitten <b>Pelitila</b> → käynnistä peli tavalliseen tapaan.</p>`,
    lxDoneBak: `Kopio vanhoista Steam-asetuksista: {p}`,
    lxHandT: `Käynnistysasetus — käsin`,
    lxHandHtml: `<p>Ilman tätä riviä peli ei näe modin musiikkia. Riittää liittää se kerran.</p><ol class="lx-steps"><li><b>Kopioi rivi</b> Kopioi-painikkeella:{copy}</li><li>Avaa <b>Steam</b> tässä, Työpöytätilassa (Steam-kuvake alapaneelissa tai sovellusvalikossa). Kun siirryt Pelitilaan, kopioitu rivi katoaa.</li><li><b>Kirjasto</b> → <b>Need for Speed Unbound</b> → ⚙ (ratas oikealla) → <b>Ominaisuudet</b></li><li><b>Yleistä</b> → kenttä <b>Käynnistysasetukset</b> → liitä rivi: <b>Ctrl+V</b> tai oikea painike → ”Liitä” (Deckillä oikea painike on vasen liipaisin <b>L2</b>). Jos kentässä oli jo jotain — poista se, tai mieluummin paina ”Lisää Steamiin”: ohjelma säilyttää omasi.</li><li>Sulje ominaisuusikkuna — Steam tallentaa itse. Sitten <b>Pelitila</b> → käynnistä peli tavalliseen tapaan.</li></ol>`,
    lxWait: `Ohjelma näkee rivin itse, kun Steam kirjoittaa sen tiedostoonsa. Steam ei tallenna asetuksia heti (joskus vasta sulkeutuessaan), joten ✓ ei ehkä näy tässä. Jos rivi on kentässä — kaikki on kunnossa.`,
    lxSeen: `✓ Näen: rivi on Steamissa.`,
    lxWhy_gameRunning: `Sulje ensin peli: kun se on käynnissä, Steamia ei voi sulkea.`,
    lxWhy_fromSteam: `Ohjelma käynnistettiin Steamista: Steamin sulkeminen sulkisi myös sen. Liitä rivi käsin — kuten alla.`,
    lxWhy_steamBusy: `Steam ei sulkeutunut minuutissa — mitään ei muutettu. Sulje Steam itse ja paina ”Lisää Steamiin” uudelleen — tai liitä käsin.`,
    lxWhy_noSteam: `Steamia ei saatu suljettua täältä — mitään ei muutettu. Liitä rivi käsin.`,
    lxWhy_noConfig: `Tilisi Steam-asetuksia ei löytynyt — mitään ei muutettu. Liitä rivi käsin.`,
    lxWhy_writeFail: `Riviä ei saatu kirjoitettua — Steam-asetukset palautettiin ennalleen. Liitä rivi käsin.`,
  },
};
for (const l in LX_TEXT) if (I18N[l]) Object.assign(I18N[l], LX_TEXT[l]);

// номера шагов в окне «вручную» — как плюсы у списков окон (dialog.css .dlg-text li::before: тот же цвет и место), только цифры
(() => {
  const st = document.createElement("style");
  st.textContent = '.dlg-text ol.lx-steps { margin: 6px 0 10px; padding: 0; list-style: none; counter-reset: lx; }'
    + ' .dlg-text ol.lx-steps li::before { counter-increment: lx; content: counter(lx) "."; }'
    + ' .dlg-text ol.lx-steps .fp-path { margin-top: 8px; }';
  document.head.appendChild(st);
})();

const LX_RETRY = new Set(["steamBusy", "gameRunning"]);   // после этих «Вписати в Steam» еще раз имеет смысл

// окно «Гра і ключ» (changeFolders): строка про строку запуска + кнопки (не вписана — третья «Рядок запуску»)
function launchState(L) { return t(L && L.set ? "lxStateOk" : "lxStateNo"); }
function launchButtons(L) {
  const b = [{ label: t("close"), val: true }, { label: t("whereNo"), val: false }];
  if (L && !L.set) b.push({ label: t("lxLaunchBtn"), val: "lx" });
  return b;
}
function copyRow(line) {
  return `<div class="fp-path"><input data-ll readonly spellcheck="false" value="${esc(line)}"><button data-lc>${esc(t("lxCopy"))}</button></div><div class="fp-st" data-ls></div>`;
}

// окно «строка запуска»: o.title / o.head (сверху — например «Мод у грі» + треки) / o.foot (снизу — путь мода) / o.L (что знает программа)
async function launchFlow(o = {}) {
  const L = o.L || (S && S.launch) || null;
  if (!L) return;
  const title = o.title || t("lxLaunchT"), head = o.head || "", foot = o.foot || "";
  if (L.set) { await askYesNo({ title, html: head + t("lxLaunchOk") + foot, yes: t("close"), no: null, tall: !!head }); return; }
  const v = await askYesNo({ title, html: head + t("lxNeedHtml") + foot, tall: true, buttons: [{ label: t("lxAuto"), val: "auto" }, { label: t("lxHand"), val: "hand" }] });
  if (v === "auto") return launchAuto(L);
  if (v === "hand") return launchHand(L);
  // Esc — закрыть; вписать можно потом: «Налаштування» → «Папки» → «Рядок запуску»
}

// «Вписати в Steam»: программа (LinuxLaunch.cs) закрывает Steam через лаунчер, вписывает, открывает; окно — шаги, потом итог
async function launchAuto(L) {
  let v;
  try { v = await api("/api/launch/write", {}); } catch (e) { await showError(e); return; }
  showBusy(t("lxWorkT"), t("lxStep_" + (v.step || "check")));
  while (v.busy) {
    await new Promise(r => setTimeout(r, 400));
    try { v = await api("/api/launch/step"); } catch (e) { hideBusy(); await showError(e); return; }
    updateBusy(t("lxStep_" + (v.step || "check")), -1);
  }
  hideBusy();
  const r = v.res || { ok: false, why: "noSteam" };
  try { S = await api("/api/state"); } catch (e) {}
  if (!r.ok) return launchHand(L, r.why || "noSteam");
  let h = t("lxDoneHtml", { line: esc(r.line || L.line) });
  if (r.was) h += t("lxDoneWas", { a: esc(r.was) });
  h += t(r.steam === "wasClosed" ? "lxDoneClosed" : "lxDoneSteam");
  if (r.backup) h += `<p><small>${esc(t("lxDoneBak", { p: dp(r.backup) }))}</small></p>`;
  await askYesNo({ title: t("lxDoneT"), html: h, yes: t("close"), no: null, tall: true });
}

// вручную: шаги с названиями пунктов Steam, «Копіювати», и пока окно открыто — раз в 3 с: видит ли программа строку (Steam пишет файл не сразу)
async function launchHand(L, why) {
  const line = (L && L.line) || (S && S.launch && S.launch.line) || "";
  const html = (why ? `<p><span class="warn">${t("lxWhy_" + why)}</span></p>` : "") + t("lxHandHtml", { copy: copyRow(line) })
    + `<div class="fp-st" data-lw>${esc(t("lxWait"))}</div>`;
  const btns = [{ label: t("close"), val: "close" }];
  if (why && LX_RETRY.has(why)) btns.push({ label: t("lxAuto"), val: "auto" });
  const v = await askYesNo({ title: t("lxHandT"), html, buttons: btns, tall: true, onOpen: box => { wireCopy(box, line); watchLaunch(box); } });
  if (v === "auto") return launchAuto(L);
}
function watchLaunch(box) {
  const st = box.querySelector("[data-lw]");
  const tick = async () => {
    if (!box.isConnected) return;
    let s = null; try { s = await api("/api/launch/check"); } catch (e) {}
    if (!box.isConnected) return;
    if (s && s.set) { if (S && S.launch) S.launch.set = true; st.className = "fp-st ok"; st.textContent = t("lxSeen"); return; }
    setTimeout(tick, 3000);
  };
  setTimeout(tick, 1500);
}
