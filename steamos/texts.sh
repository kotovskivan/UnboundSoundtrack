# Unbound Soundtrack — тексты лаунчера SteamOS на 14 языках окна программы (порядок и коды — web/i18n.js LANGS; переводы — ИИ, как в программе).
# Подключает app/steamos/start.sh: t <ключ> — на языке $L, нет ключа — English.
# Ключи: intro_title intro intro_yes intro_no first start running running_open moved(одной строкой — уходит в Exec пункта меню) noexe nowrite(%s папка) nosteam noproton failed(%s код, %s лог) crashed(%s код, %s лог; работала и упала)

LANG_CODES="en uk de es fr it pl pt tr zh ja ko fi ru"
lang_name() {
  case "$1" in
    en) echo "English";; uk) echo "Українська";; de) echo "Deutsch";; es) echo "Español";; fr) echo "Français";; it) echo "Italiano";;
    pl) echo "Polski";; pt) echo "Português (Brasil)";; tr) echo "Türkçe";; zh) echo "简体中文";; ja) echo "日本語";; ko) echo "한국어";;
    fi) echo "Suomi";; ru) echo "Русский";;
  esac
}
lang_of() {   # код языка из LANG / settings.json → один из 14, иначе en
  case "$1" in
    uk*) echo uk;; de*) echo de;; es*) echo es;; fr*) echo fr;; it*) echo it;; pl*) echo pl;; pt*) echo pt;;
    tr*) echo tr;; zh*) echo zh;; ja*) echo ja;; ko*) echo ko;; fi*) echo fi;; ru*) echo ru;; *) echo en;;
  esac
}

t() { local v; v="$(tl "$L" "$1")"; [ -n "$v" ] || v="$(tl en "$1")"; printf '%s' "$v"; }

tl() {
  case "$1.$2" in
    # ---------- English ----------
    en.intro_title) echo "Unbound Soundtrack — first start";;
    en.intro) echo "Unbound Soundtrack is a Windows program. On Steam Deck it runs through Proton, just like Need for Speed Unbound itself.

What happens now:
•  I find Proton in your Steam — nothing is downloaded or installed;
•  I prepare a separate Windows folder for the program (data/steamos-prefix inside the program folder, ~400 MB, up to a minute);
•  I add Unbound Soundtrack to the app menu (Games);
•  I open the program window.

Starting changes nothing in Steam or in the game — you install the mod into the game yourself, with a button in the program.
To remove the program, delete its folder and the Unbound Soundtrack entry in the app menu.";;
    en.intro_yes) echo "Start";; en.intro_no) echo "Cancel";;
    en.first) echo "First start: Proton is preparing the program, this takes up to a minute. The window will open by itself — no need to click again.";;
    en.start) echo "Starting… the window will open in a few seconds.";;
    en.running) echo "Already running — opening the window.";;
    en.running_open) echo "The program is already open — its window is on the taskbar.";;
    en.moved) echo "The Unbound Soundtrack folder was moved or deleted (or the SD card with it isn't inserted) — this menu entry leads nowhere. Moved it — double-click Launch in the new folder, and the entry will update itself. Deleted it — remove this entry from the app menu too.";;
    en.noexe) echo "“Unbound Soundtrack.exe” or the app folder is missing. Extract the whole archive first, then start it from the extracted folder.";;
    en.nowrite) echo "Can't write to the program folder:\n%s\n\nMove the folder, for example, to Desktop or Downloads.";;
    en.nosteam) echo "Steam not found. The program runs through Proton from Steam — install and start Steam.";;
    en.noproton) echo "Proton not found. In Steam: Library → search “Proton Experimental” → Install. Then start again.";;
    en.failed) echo "The program didn't start (code %s). Details are in the file:\n%s";;
    en.crashed) echo "The program closed unexpectedly (code %s). Details are in the file:\n%s";;

    # ---------- Українська ----------
    uk.intro_title) echo "Unbound Soundtrack — перший запуск";;
    uk.intro) echo "Unbound Soundtrack — програма для Windows. На Steam Deck вона працює через Proton, так само як сама Need for Speed Unbound.

Що зараз зроблю:
•  знайду Proton у твоєму Steam — нічого не завантажую і не встановлюю;
•  підготую для програми окрему папку Windows (data/steamos-prefix у папці програми, ~400 МБ, до хвилини);
•  додам Unbound Soundtrack у меню програм (Ігри);
•  відкрию вікно програми.

Сам запуск нічого не змінює ні в Steam, ні в грі — мод у гру ставиш ти, кнопкою в програмі.
Видалити програму — видалити її папку і пункт Unbound Soundtrack у меню програм.";;
    uk.intro_yes) echo "Запустити";; uk.intro_no) echo "Скасувати";;
    uk.first) echo "Перший запуск: Proton готує програму, це до хвилини. Вікно відкриється саме — нічого не натискай.";;
    uk.start) echo "Запускаю… вікно відкриється за кілька секунд.";;
    uk.running) echo "Програма вже працює — відкриваю вікно.";;
    uk.running_open) echo "Програма вже відкрита — її вікно на панелі завдань.";;
    uk.moved) echo "Папку Unbound Soundtrack перенесли або видалили (або не вставлена SD-карта з нею) — цей пункт меню веде в нікуди. Перенесли — двічі клацни Launch у новій папці, і пункт оновиться сам. Видалили — прибери й цей пункт із меню програм.";;
    uk.noexe) echo "Поруч немає «Unbound Soundtrack.exe» або папки app. Спершу розпакуй увесь архів, потім запускай із розпакованої папки.";;
    uk.nowrite) echo "Не можу писати в папку програми:\n%s\n\nПеремісти папку, наприклад, на Робочий стіл або в Завантаження.";;
    uk.nosteam) echo "Не знайдено Steam. Програма працює через Proton зі Steam — встанови й запусти Steam.";;
    uk.noproton) echo "Не знайдено Proton. У Steam: Бібліотека → пошук «Proton Experimental» → Встановити. Потім запусти знову.";;
    uk.failed) echo "Програма не запустилася (код %s). Подробиці — у файлі:\n%s";;
    uk.crashed) echo "Програма несподівано закрилася (код %s). Подробиці — у файлі:\n%s";;

    # ---------- Deutsch ----------
    de.intro_title) echo "Unbound Soundtrack — erster Start";;
    de.intro) echo "Unbound Soundtrack ist ein Windows-Programm. Auf dem Steam Deck läuft es über Proton, genau wie Need for Speed Unbound selbst.

Was jetzt passiert:
•  Ich suche Proton in deinem Steam — es wird nichts heruntergeladen oder installiert;
•  ich bereite einen eigenen Windows-Ordner für das Programm vor (data/steamos-prefix im Programmordner, ~400 MB, bis zu einer Minute);
•  ich füge Unbound Soundtrack zum Anwendungsmenü hinzu (Spiele);
•  ich öffne das Programmfenster.

Der Start ändert nichts an Steam oder am Spiel — den Mod installierst du selbst, per Knopf im Programm.
Programm entfernen: seinen Ordner und den Eintrag Unbound Soundtrack im Anwendungsmenü löschen.";;
    de.intro_yes) echo "Starten";; de.intro_no) echo "Abbrechen";;
    de.first) echo "Erster Start: Proton bereitet das Programm vor, das dauert bis zu einer Minute. Das Fenster öffnet sich von selbst — nicht noch einmal klicken.";;
    de.start) echo "Starte… das Fenster öffnet sich in ein paar Sekunden.";;
    de.running) echo "Läuft bereits — öffne das Fenster.";;
    de.running_open) echo "Das Programm ist bereits offen — sein Fenster ist in der Taskleiste.";;
    de.moved) echo "Der Ordner Unbound Soundtrack wurde verschoben oder gelöscht (oder die SD-Karte damit steckt nicht) — dieser Menüeintrag führt ins Leere. Verschoben — doppelklicke Launch im neuen Ordner, dann aktualisiert sich der Eintrag selbst. Gelöscht — entferne auch diesen Eintrag aus dem Anwendungsmenü.";;
    de.noexe) echo "„Unbound Soundtrack.exe“ oder der Ordner app fehlt. Entpacke zuerst das ganze Archiv und starte dann aus dem entpackten Ordner.";;
    de.nowrite) echo "Kann nicht in den Programmordner schreiben:\n%s\n\nVerschiebe den Ordner, z. B. auf den Desktop oder in Downloads.";;
    de.nosteam) echo "Steam nicht gefunden. Das Programm läuft über Proton aus Steam — installiere und starte Steam.";;
    de.noproton) echo "Proton nicht gefunden. In Steam: Bibliothek → nach „Proton Experimental“ suchen → Installieren. Dann erneut starten.";;
    de.failed) echo "Das Programm ist nicht gestartet (Code %s). Details in der Datei:\n%s";;
    de.crashed) echo "Das Programm wurde unerwartet beendet (Code %s). Details in der Datei:\n%s";;

    # ---------- Español ----------
    es.intro_title) echo "Unbound Soundtrack — primer inicio";;
    es.intro) echo "Unbound Soundtrack es un programa de Windows. En Steam Deck funciona con Proton, igual que el propio Need for Speed Unbound.

Qué pasará ahora:
•  busco Proton en tu Steam — no se descarga ni se instala nada;
•  preparo una carpeta de Windows aparte para el programa (data/steamos-prefix dentro de la carpeta del programa, ~400 MB, hasta un minuto);
•  añado Unbound Soundtrack al menú de aplicaciones (Juegos);
•  abro la ventana del programa.

Iniciarlo no cambia nada en Steam ni en el juego: el mod lo instalas tú, con un botón en el programa.
Para quitar el programa, borra su carpeta y la entrada Unbound Soundtrack del menú de aplicaciones.";;
    es.intro_yes) echo "Iniciar";; es.intro_no) echo "Cancelar";;
    es.first) echo "Primer inicio: Proton está preparando el programa, tarda hasta un minuto. La ventana se abrirá sola, no hace falta volver a hacer clic.";;
    es.start) echo "Iniciando… la ventana se abrirá en unos segundos.";;
    es.running) echo "Ya está en marcha: abro la ventana.";;
    es.running_open) echo "El programa ya está abierto: su ventana está en la barra de tareas.";;
    es.moved) echo "La carpeta Unbound Soundtrack se movió o se borró (o la tarjeta SD que la contiene no está puesta): esta entrada del menú no lleva a nada. Si la moviste, haz doble clic en Launch en la carpeta nueva y la entrada se actualizará sola. Si la borraste, quita también esta entrada del menú de aplicaciones.";;
    es.noexe) echo "Falta «Unbound Soundtrack.exe» o la carpeta app. Primero extrae todo el archivo y luego inícialo desde la carpeta extraída.";;
    es.nowrite) echo "No puedo escribir en la carpeta del programa:\n%s\n\nMueve la carpeta, por ejemplo, al Escritorio o a Descargas.";;
    es.nosteam) echo "No se encontró Steam. El programa funciona con Proton de Steam: instala e inicia Steam.";;
    es.noproton) echo "No se encontró Proton. En Steam: Biblioteca → busca «Proton Experimental» → Instalar. Luego inícialo de nuevo.";;
    es.failed) echo "El programa no se inició (código %s). Detalles en el archivo:\n%s";;
    es.crashed) echo "El programa se cerró inesperadamente (código %s). Detalles en el archivo:\n%s";;

    # ---------- Français ----------
    fr.intro_title) echo "Unbound Soundtrack — premier lancement";;
    fr.intro) echo "Unbound Soundtrack est un programme Windows. Sur Steam Deck, il fonctionne avec Proton, comme Need for Speed Unbound lui-même.

Ce qui va se passer :
•  je trouve Proton dans ton Steam — rien n'est téléchargé ni installé ;
•  je prépare un dossier Windows séparé pour le programme (data/steamos-prefix dans le dossier du programme, ~400 Mo, jusqu'à une minute) ;
•  j'ajoute Unbound Soundtrack au menu des applications (Jeux) ;
•  j'ouvre la fenêtre du programme.

Le lancement ne change rien dans Steam ni dans le jeu — c'est toi qui installes le mod, avec un bouton dans le programme.
Pour supprimer le programme, supprime son dossier et l'entrée Unbound Soundtrack du menu des applications.";;
    fr.intro_yes) echo "Lancer";; fr.intro_no) echo "Annuler";;
    fr.first) echo "Premier lancement : Proton prépare le programme, cela prend jusqu'à une minute. La fenêtre s'ouvrira toute seule — inutile de recliquer.";;
    fr.start) echo "Lancement… la fenêtre s'ouvrira dans quelques secondes.";;
    fr.running) echo "Déjà lancé — j'ouvre la fenêtre.";;
    fr.running_open) echo "Le programme est déjà ouvert — sa fenêtre est dans la barre des tâches.";;
    fr.moved) echo "Le dossier Unbound Soundtrack a été déplacé ou supprimé (ou la carte SD qui le contient n'est pas insérée) — cette entrée de menu ne mène nulle part. Déplacé : double-clique sur Launch dans le nouveau dossier, et l'entrée se mettra à jour toute seule. Supprimé : retire aussi cette entrée du menu des applications.";;
    fr.noexe) echo "« Unbound Soundtrack.exe » ou le dossier app est introuvable. Extrais d'abord toute l'archive, puis lance depuis le dossier extrait.";;
    fr.nowrite) echo "Impossible d'écrire dans le dossier du programme :\n%s\n\nDéplace le dossier, par exemple sur le Bureau ou dans Téléchargements.";;
    fr.nosteam) echo "Steam introuvable. Le programme fonctionne avec Proton de Steam — installe et lance Steam.";;
    fr.noproton) echo "Proton introuvable. Dans Steam : Bibliothèque → recherche « Proton Experimental » → Installer. Puis relance.";;
    fr.failed) echo "Le programme n'a pas démarré (code %s). Détails dans le fichier :\n%s";;
    fr.crashed) echo "Le programme s'est fermé de façon inattendue (code %s). Détails dans le fichier :\n%s";;

    # ---------- Italiano ----------
    it.intro_title) echo "Unbound Soundtrack — primo avvio";;
    it.intro) echo "Unbound Soundtrack è un programma per Windows. Su Steam Deck funziona tramite Proton, proprio come Need for Speed Unbound.

Cosa succede ora:
•  trovo Proton nel tuo Steam — non scarico e non installo nulla;
•  preparo una cartella Windows separata per il programma (data/steamos-prefix nella cartella del programma, ~400 MB, fino a un minuto);
•  aggiungo Unbound Soundtrack al menu delle applicazioni (Giochi);
•  apro la finestra del programma.

L'avvio non cambia nulla in Steam né nel gioco — la mod la installi tu, con un pulsante nel programma.
Per rimuovere il programma, elimina la sua cartella e la voce Unbound Soundtrack nel menu delle applicazioni.";;
    it.intro_yes) echo "Avvia";; it.intro_no) echo "Annulla";;
    it.first) echo "Primo avvio: Proton sta preparando il programma, ci vuole fino a un minuto. La finestra si aprirà da sola — non serve cliccare di nuovo.";;
    it.start) echo "Avvio… la finestra si aprirà tra pochi secondi.";;
    it.running) echo "Già in esecuzione — apro la finestra.";;
    it.running_open) echo "Il programma è già aperto: la sua finestra è nella barra delle applicazioni.";;
    it.moved) echo "La cartella Unbound Soundtrack è stata spostata o eliminata (o la scheda SD che la contiene non è inserita): questa voce di menu non porta da nessuna parte. Spostata: fai doppio clic su Launch nella nuova cartella e la voce si aggiornerà da sola. Eliminata: rimuovi anche questa voce dal menu delle applicazioni.";;
    it.noexe) echo "Manca «Unbound Soundtrack.exe» o la cartella app. Prima estrai tutto l'archivio, poi avvia dalla cartella estratta.";;
    it.nowrite) echo "Non riesco a scrivere nella cartella del programma:\n%s\n\nSposta la cartella, ad esempio sul Desktop o in Download.";;
    it.nosteam) echo "Steam non trovato. Il programma funziona tramite Proton di Steam — installa e avvia Steam.";;
    it.noproton) echo "Proton non trovato. In Steam: Libreria → cerca «Proton Experimental» → Installa. Poi avvia di nuovo.";;
    it.failed) echo "Il programma non si è avviato (codice %s). Dettagli nel file:\n%s";;
    it.crashed) echo "Il programma si è chiuso in modo imprevisto (codice %s). Dettagli nel file:\n%s";;

    # ---------- Polski ----------
    pl.intro_title) echo "Unbound Soundtrack — pierwsze uruchomienie";;
    pl.intro) echo "Unbound Soundtrack to program dla Windows. Na Steam Deck działa przez Proton, tak samo jak samo Need for Speed Unbound.

Co się teraz stanie:
•  znajdę Proton w twoim Steam — niczego nie pobieram ani nie instaluję;
•  przygotuję dla programu osobny folder Windows (data/steamos-prefix w folderze programu, ~400 MB, do minuty);
•  dodam Unbound Soundtrack do menu aplikacji (Gry);
•  otworzę okno programu.

Samo uruchomienie niczego nie zmienia w Steam ani w grze — moda do gry instalujesz ty, przyciskiem w programie.
Aby usunąć program, usuń jego folder i pozycję Unbound Soundtrack w menu aplikacji.";;
    pl.intro_yes) echo "Uruchom";; pl.intro_no) echo "Anuluj";;
    pl.first) echo "Pierwsze uruchomienie: Proton przygotowuje program, to potrwa do minuty. Okno otworzy się samo — nie klikaj ponownie.";;
    pl.start) echo "Uruchamiam… okno otworzy się za kilka sekund.";;
    pl.running) echo "Program już działa — otwieram okno.";;
    pl.running_open) echo "Program jest już otwarty — jego okno jest na pasku zadań.";;
    pl.moved) echo "Folder Unbound Soundtrack został przeniesiony lub usunięty (albo nie włożono karty SD, na której jest) — ta pozycja menu prowadzi donikąd. Przeniesiony — kliknij dwukrotnie Launch w nowym folderze, a pozycja zaktualizuje się sama. Usunięty — usuń też tę pozycję z menu aplikacji.";;
    pl.noexe) echo "Brak „Unbound Soundtrack.exe” lub folderu app. Najpierw rozpakuj całe archiwum, potem uruchom z rozpakowanego folderu.";;
    pl.nowrite) echo "Nie mogę zapisywać w folderze programu:\n%s\n\nPrzenieś folder, np. na Pulpit lub do Pobranych.";;
    pl.nosteam) echo "Nie znaleziono Steam. Program działa przez Proton ze Steam — zainstaluj i uruchom Steam.";;
    pl.noproton) echo "Nie znaleziono Proton. W Steam: Biblioteka → wyszukaj „Proton Experimental” → Zainstaluj. Potem uruchom ponownie.";;
    pl.failed) echo "Program się nie uruchomił (kod %s). Szczegóły w pliku:\n%s";;
    pl.crashed) echo "Program nieoczekiwanie się zamknął (kod %s). Szczegóły w pliku:\n%s";;

    # ---------- Português (Brasil) ----------
    pt.intro_title) echo "Unbound Soundtrack — primeira execução";;
    pt.intro) echo "Unbound Soundtrack é um programa para Windows. No Steam Deck ele roda pelo Proton, assim como o próprio Need for Speed Unbound.

O que vai acontecer agora:
•  vou encontrar o Proton no seu Steam — nada é baixado nem instalado;
•  vou preparar uma pasta do Windows separada para o programa (data/steamos-prefix dentro da pasta do programa, ~400 MB, até um minuto);
•  vou adicionar o Unbound Soundtrack ao menu de aplicativos (Jogos);
•  vou abrir a janela do programa.

Abrir o programa não muda nada no Steam nem no jogo — o mod é você que instala, com um botão no programa.
Para remover o programa, apague a pasta dele e o item Unbound Soundtrack no menu de aplicativos.";;
    pt.intro_yes) echo "Iniciar";; pt.intro_no) echo "Cancelar";;
    pt.first) echo "Primeira execução: o Proton está preparando o programa, leva até um minuto. A janela vai abrir sozinha — não precisa clicar de novo.";;
    pt.start) echo "Iniciando… a janela vai abrir em alguns segundos.";;
    pt.running) echo "Já está aberto — abrindo a janela.";;
    pt.running_open) echo "O programa já está aberto — a janela dele está na barra de tarefas.";;
    pt.moved) echo "A pasta Unbound Soundtrack foi movida ou apagada (ou o cartão SD com ela não está inserido) — este item do menu não leva a lugar nenhum. Se você moveu a pasta, clique duas vezes em Launch na pasta nova e o item se atualiza sozinho. Se apagou, remova também este item do menu de aplicativos.";;
    pt.noexe) echo "Falta o “Unbound Soundtrack.exe” ou a pasta app. Primeiro extraia o arquivo inteiro e depois abra a partir da pasta extraída.";;
    pt.nowrite) echo "Não consigo gravar na pasta do programa:\n%s\n\nMova a pasta, por exemplo, para a Área de Trabalho ou Downloads.";;
    pt.nosteam) echo "Steam não encontrado. O programa roda pelo Proton do Steam — instale e abra o Steam.";;
    pt.noproton) echo "Proton não encontrado. No Steam: Biblioteca → pesquise “Proton Experimental” → Instalar. Depois abra de novo.";;
    pt.failed) echo "O programa não iniciou (código %s). Detalhes no arquivo:\n%s";;
    pt.crashed) echo "O programa fechou inesperadamente (código %s). Detalhes no arquivo:\n%s";;

    # ---------- Türkçe ----------
    tr.intro_title) echo "Unbound Soundtrack — ilk çalıştırma";;
    tr.intro) echo "Unbound Soundtrack bir Windows programıdır. Steam Deck'te, tıpkı Need for Speed Unbound'un kendisi gibi Proton üzerinden çalışır.

Şimdi ne olacak:
•  Steam'inde Proton'u bulacağım — hiçbir şey indirilmez veya kurulmaz;
•  program için ayrı bir Windows klasörü hazırlayacağım (program klasöründe data/steamos-prefix, ~400 MB, bir dakikaya kadar);
•  Unbound Soundtrack'i uygulama menüsüne ekleyeceğim (Oyunlar);
•  program penceresini açacağım.

Çalıştırmak Steam'de veya oyunda hiçbir şeyi değiştirmez — modu oyuna sen kurarsın, programdaki bir düğmeyle.
Programı kaldırmak için klasörünü ve uygulama menüsündeki Unbound Soundtrack kaydını sil.";;
    tr.intro_yes) echo "Başlat";; tr.intro_no) echo "İptal";;
    tr.first) echo "İlk çalıştırma: Proton programı hazırlıyor, bu bir dakikaya kadar sürer. Pencere kendiliğinden açılacak — tekrar tıklamana gerek yok.";;
    tr.start) echo "Başlatılıyor… pencere birkaç saniye içinde açılacak.";;
    tr.running) echo "Zaten çalışıyor — pencereyi açıyorum.";;
    tr.running_open) echo "Program zaten açık — penceresi görev çubuğunda.";;
    tr.moved) echo "Unbound Soundtrack klasörü taşınmış veya silinmiş (ya da klasörün bulunduğu SD kart takılı değil) — bu menü kaydı hiçbir yere götürmüyor. Taşıdıysan yeni klasörde Launch'a çift tıkla, kayıt kendiliğinden güncellenir. Sildiysen bu kaydı da uygulama menüsünden kaldır.";;
    tr.noexe) echo "“Unbound Soundtrack.exe” veya app klasörü yok. Önce arşivin tamamını çıkar, sonra çıkarılan klasörden başlat.";;
    tr.nowrite) echo "Program klasörüne yazamıyorum:\n%s\n\nKlasörü örneğin Masaüstü'ne veya İndirilenler'e taşı.";;
    tr.nosteam) echo "Steam bulunamadı. Program Steam'deki Proton ile çalışır — Steam'i kur ve başlat.";;
    tr.noproton) echo "Proton bulunamadı. Steam'de: Kütüphane → “Proton Experimental” ara → Yükle. Sonra tekrar başlat.";;
    tr.failed) echo "Program başlamadı (kod %s). Ayrıntılar dosyada:\n%s";;
    tr.crashed) echo "Program beklenmedik şekilde kapandı (kod %s). Ayrıntılar dosyada:\n%s";;

    # ---------- 简体中文 ----------
    zh.intro_title) echo "Unbound Soundtrack — 首次启动";;
    zh.intro) echo "Unbound Soundtrack 是一个 Windows 程序。在 Steam Deck 上，它和 Need for Speed Unbound 本身一样，通过 Proton 运行。

接下来会发生什么：
•  在你的 Steam 中找到 Proton —— 不会下载或安装任何东西；
•  为程序准备一个单独的 Windows 文件夹（程序文件夹中的 data/steamos-prefix，约 400 MB，最多一分钟）；
•  将 Unbound Soundtrack 添加到应用程序菜单（游戏）；
•  打开程序窗口。

启动不会更改 Steam 或游戏中的任何内容 —— 模组由你自己在程序中点击按钮安装。
要删除程序，删除它的文件夹以及应用程序菜单中的 Unbound Soundtrack 项。";;
    zh.intro_yes) echo "启动";; zh.intro_no) echo "取消";;
    zh.first) echo "首次启动：Proton 正在准备程序，最多需要一分钟。窗口会自动打开 —— 无需再次点击。";;
    zh.start) echo "正在启动……窗口将在几秒钟后打开。";;
    zh.running) echo "程序已在运行 —— 正在打开窗口。";;
    zh.running_open) echo "程序已经打开 —— 它的窗口在任务栏上。";;
    zh.moved) echo "Unbound Soundtrack 文件夹已被移动或删除（或存放它的 SD 卡未插入）—— 此菜单项已经打不开任何东西。如果移动了文件夹，请在新文件夹中双击 Launch，菜单项会自动更新。如果已删除，请把此菜单项也从应用程序菜单中移除。";;
    zh.noexe) echo "缺少 “Unbound Soundtrack.exe” 或 app 文件夹。请先解压整个压缩包，再从解压后的文件夹启动。";;
    zh.nowrite) echo "无法写入程序文件夹：\n%s\n\n请把文件夹移到其他位置，例如桌面或下载文件夹。";;
    zh.nosteam) echo "未找到 Steam。本程序通过 Steam 中的 Proton 运行 —— 请安装并启动 Steam。";;
    zh.noproton) echo "未找到 Proton。在 Steam 中：库 → 搜索 “Proton Experimental” → 安装。然后重新启动。";;
    zh.failed) echo "程序未能启动（代码 %s）。详情见文件：\n%s";;
    zh.crashed) echo "程序意外关闭（代码 %s）。详情见文件：\n%s";;

    # ---------- 日本語 ----------
    ja.intro_title) echo "Unbound Soundtrack — 初回起動";;
    ja.intro) echo "Unbound Soundtrack は Windows 用のプログラムです。Steam Deck では、Need for Speed Unbound 本体と同じく Proton で動きます。

これから行うこと：
•  あなたの Steam から Proton を探します（何もダウンロード・インストールしません）
•  プログラム専用の Windows フォルダーを用意します（プログラムフォルダー内の data/steamos-prefix、約 400 MB、最大 1 分）
•  アプリケーションメニュー（ゲーム）に Unbound Soundtrack を追加します
•  プログラムのウィンドウを開きます

起動しても Steam やゲームは何も変わりません。MOD はプログラムのボタンで、あなた自身がゲームに入れます。
プログラムを削除するには、フォルダーとアプリケーションメニューの Unbound Soundtrack 項目を削除します。";;
    ja.intro_yes) echo "起動";; ja.intro_no) echo "キャンセル";;
    ja.first) echo "初回起動：Proton がプログラムを準備しています（最大 1 分）。ウィンドウは自動で開きます。もう一度クリックする必要はありません。";;
    ja.start) echo "起動中… 数秒でウィンドウが開きます。";;
    ja.running) echo "すでに起動しています — ウィンドウを開きます。";;
    ja.running_open) echo "プログラムはすでに開いています — ウィンドウはタスクバーにあります。";;
    ja.moved) echo "Unbound Soundtrack のフォルダーが移動または削除されたか、フォルダーのある SD カードが挿入されていないため、このメニュー項目からは何も開けません。移動した場合は、新しいフォルダーで Launch をダブルクリックすると、項目が自動で更新されます。削除した場合は、この項目もアプリケーションメニューから削除してください。";;
    ja.noexe) echo "「Unbound Soundtrack.exe」または app フォルダーが見つかりません。まずアーカイブ全体を展開し、展開したフォルダーから起動してください。";;
    ja.nowrite) echo "プログラムのフォルダーに書き込めません：\n%s\n\nフォルダーをデスクトップやダウンロードなどに移動してください。";;
    ja.nosteam) echo "Steam が見つかりません。このプログラムは Steam の Proton で動きます。Steam をインストールして起動してください。";;
    ja.noproton) echo "Proton が見つかりません。Steam で：ライブラリ →「Proton Experimental」を検索 → インストール。その後もう一度起動してください。";;
    ja.failed) echo "プログラムが起動しませんでした（コード %s）。詳細はファイルを参照：\n%s";;
    ja.crashed) echo "プログラムが予期せず終了しました（コード %s）。詳細はファイルを参照：\n%s";;

    # ---------- 한국어 ----------
    ko.intro_title) echo "Unbound Soundtrack — 첫 실행";;
    ko.intro) echo "Unbound Soundtrack은 Windows용 프로그램입니다. Steam Deck에서는 Need for Speed Unbound 게임과 마찬가지로 Proton으로 실행됩니다.

지금 할 일:
•  Steam에서 Proton을 찾습니다 — 아무것도 다운로드하거나 설치하지 않습니다;
•  프로그램 전용 Windows 폴더를 준비합니다 (프로그램 폴더 안의 data/steamos-prefix, 약 400 MB, 최대 1분);
•  애플리케이션 메뉴(게임)에 Unbound Soundtrack을 추가합니다;
•  프로그램 창을 엽니다.

실행만으로는 Steam이나 게임이 바뀌지 않습니다 — 모드는 프로그램의 버튼으로 직접 설치합니다.
프로그램을 지우려면 폴더와 애플리케이션 메뉴의 Unbound Soundtrack 항목을 삭제하세요.";;
    ko.intro_yes) echo "실행";; ko.intro_no) echo "취소";;
    ko.first) echo "첫 실행: Proton이 프로그램을 준비하고 있습니다. 최대 1분 걸립니다. 창은 자동으로 열리니 다시 클릭하지 마세요.";;
    ko.start) echo "실행 중… 몇 초 후 창이 열립니다.";;
    ko.running) echo "이미 실행 중입니다 — 창을 엽니다.";;
    ko.running_open) echo "프로그램이 이미 열려 있습니다 — 창은 작업 표시줄에 있습니다.";;
    ko.moved) echo "Unbound Soundtrack 폴더가 이동 또는 삭제되었거나 폴더가 있는 SD 카드가 꽂혀 있지 않습니다 — 이 메뉴 항목으로는 아무것도 열 수 없습니다. 폴더를 옮겼다면 새 폴더에서 Launch를 두 번 클릭하세요. 항목이 자동으로 업데이트됩니다. 삭제했다면 애플리케이션 메뉴에서 이 항목도 삭제하세요.";;
    ko.noexe) echo "“Unbound Soundtrack.exe” 또는 app 폴더가 없습니다. 먼저 압축 파일 전체를 풀고, 압축을 푼 폴더에서 실행하세요.";;
    ko.nowrite) echo "프로그램 폴더에 쓸 수 없습니다:\n%s\n\n폴더를 바탕 화면이나 다운로드 등으로 옮기세요.";;
    ko.nosteam) echo "Steam을 찾을 수 없습니다. 이 프로그램은 Steam의 Proton으로 실행됩니다 — Steam을 설치하고 실행하세요.";;
    ko.noproton) echo "Proton을 찾을 수 없습니다. Steam에서: 라이브러리 → “Proton Experimental” 검색 → 설치. 그다음 다시 실행하세요.";;
    ko.failed) echo "프로그램이 시작되지 않았습니다 (코드 %s). 자세한 내용은 파일 참조:\n%s";;
    ko.crashed) echo "프로그램이 예기치 않게 종료되었습니다 (코드 %s). 자세한 내용은 파일 참조:\n%s";;

    # ---------- Suomi ----------
    fi.intro_title) echo "Unbound Soundtrack — ensimmäinen käynnistys";;
    fi.intro) echo "Unbound Soundtrack on Windows-ohjelma. Steam Deckillä se toimii Protonin kautta, aivan kuten itse Need for Speed Unbound.

Mitä nyt tapahtuu:
•  etsin Protonin Steamistäsi — mitään ei ladata eikä asenneta;
•  valmistelen ohjelmalle oman Windows-kansion (data/steamos-prefix ohjelmakansiossa, ~400 Mt, enintään minuutti);
•  lisään Unbound Soundtrackin sovellusvalikkoon (Pelit);
•  avaan ohjelman ikkunan.

Käynnistys ei muuta mitään Steamissä eikä pelissä — modin asennat itse ohjelman painikkeella.
Ohjelman poistaminen: poista sen kansio ja Unbound Soundtrack -kohde sovellusvalikosta.";;
    fi.intro_yes) echo "Käynnistä";; fi.intro_no) echo "Peruuta";;
    fi.first) echo "Ensimmäinen käynnistys: Proton valmistelee ohjelmaa, se kestää enintään minuutin. Ikkuna aukeaa itsestään — älä klikkaa uudelleen.";;
    fi.start) echo "Käynnistetään… ikkuna aukeaa muutamassa sekunnissa.";;
    fi.running) echo "Ohjelma on jo käynnissä — avaan ikkunan.";;
    fi.running_open) echo "Ohjelma on jo auki — sen ikkuna on tehtäväpalkissa.";;
    fi.moved) echo "Unbound Soundtrack -kansio on siirretty tai poistettu (tai SD-kortti, jolla se on, ei ole paikallaan) — tämä valikon kohde ei johda mihinkään. Jos siirsit kansion, kaksoisklikkaa uudessa kansiossa Launch, niin kohde päivittyy itse. Jos poistit sen, poista myös tämä kohde sovellusvalikosta.";;
    fi.noexe) echo "”Unbound Soundtrack.exe” tai app-kansio puuttuu. Pura ensin koko arkisto ja käynnistä sitten puretusta kansiosta.";;
    fi.nowrite) echo "En voi kirjoittaa ohjelmakansioon:\n%s\n\nSiirrä kansio esimerkiksi Työpöydälle tai Latauksiin.";;
    fi.nosteam) echo "Steamia ei löytynyt. Ohjelma toimii Steamin Protonin kautta — asenna ja käynnistä Steam.";;
    fi.noproton) echo "Protonia ei löytynyt. Steamissä: Kirjasto → hae ”Proton Experimental” → Asenna. Käynnistä sitten uudelleen.";;
    fi.failed) echo "Ohjelma ei käynnistynyt (koodi %s). Tiedot tiedostossa:\n%s";;
    fi.crashed) echo "Ohjelma sulkeutui odottamatta (koodi %s). Tiedot tiedostossa:\n%s";;

    # ---------- Русский ----------
    ru.intro_title) echo "Unbound Soundtrack — первый запуск";;
    ru.intro) echo "Unbound Soundtrack — программа для Windows. На Steam Deck она работает через Proton, так же как сама Need for Speed Unbound.

Что сейчас сделаю:
•  найду Proton в твоем Steam — ничего не скачиваю и не устанавливаю;
•  подготовлю для программы отдельную папку Windows (data/steamos-prefix в папке программы, ~400 МБ, до минуты);
•  добавлю Unbound Soundtrack в меню приложений (Игры);
•  открою окно программы.

Сам запуск ничего не меняет ни в Steam, ни в игре — мод в игру ставишь ты, кнопкой в программе.
Удалить программу — удалить ее папку и пункт Unbound Soundtrack в меню приложений.";;
    ru.intro_yes) echo "Запустить";; ru.intro_no) echo "Отмена";;
    ru.first) echo "Первый запуск: Proton готовит программу, это до минуты. Окно откроется само — ничего не нажимай.";;
    ru.start) echo "Запускаю… окно откроется через несколько секунд.";;
    ru.running) echo "Программа уже работает — открываю окно.";;
    ru.running_open) echo "Программа уже открыта — ее окно на панели задач.";;
    ru.moved) echo "Папку Unbound Soundtrack перенесли или удалили (или не вставлена SD-карта с ней) — этот пункт меню ведет в никуда. Перенесли — дважды щелкни Launch в новой папке, и пункт обновится сам. Удалили — убери и этот пункт из меню приложений.";;
    ru.noexe) echo "Рядом нет «Unbound Soundtrack.exe» или папки app. Сначала распакуй весь архив, потом запускай из распакованной папки.";;
    ru.nowrite) echo "Не могу писать в папку программы:\n%s\n\nПереложи папку, например, на Рабочий стол или в Загрузки.";;
    ru.nosteam) echo "Не найден Steam. Программа работает через Proton из Steam — установи и запусти Steam.";;
    ru.noproton) echo "Не найден Proton. В Steam: Библиотека → поиск «Proton Experimental» → Установить. Потом запусти снова.";;
    ru.failed) echo "Программа не запустилась (код %s). Подробности — в файле:\n%s";;
    ru.crashed) echo "Программа неожиданно закрылась (код %s). Подробности — в файле:\n%s";;
  esac
}
