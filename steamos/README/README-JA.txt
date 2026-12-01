UNBOUND SOUNDTRACK  v1.0.6 — STEAM DECK / STEAMOS
Need for Speed Unbound に自分の曲を — 自分のジャケット付きの新しい曲として。
Kitivski + Claude による無料のファンメイドツール。Electronic Arts および Criterion Games とは一切関係ありません。
サイト：https://kotovskivan.github.io/UnboundSoundtrack/
English — このフォルダーの README-EN.txt。翻訳は AI（Claude）によるものです。

必要なもの
  - Steam Deck（SteamOS）、デスクトップモード。
  - Steam 版 Need for Speed Unbound。
  - ブラウザー：Firefox または Chrome（Discover から入手）。
  - ゲームの暗号化キー：https://www.nexusmods.com/needforspeedunbound/mods/97
  Frosty Mod Manager は「不要」です — プログラムが自分で MOD をインストールします。

使い方
  1. zip を「まるごと」デスクトップかダウンロードに展開します（右クリック → 展開）。
  2. "First Launch" をダブルクリック。実行するか聞かれたら — はい。
     SteamOS では "Unbound Soundtrack.exe" はダブルクリックで開きません — これは正常です。
  3. 言語 → 起動。初回起動は最大 1 分ほどかかり、そのあとウィンドウが開きます。
     次回から：アプリケーションメニュー → ゲーム → Unbound Soundtrack（またはこのフォルダーの "Launch"）。
  4. キーを貼り付けます（または nfsunbound.key ファイルを選択）。
  5. 曲を追加 → MOD を作成。MOD はゲームに入ります（ModData フォルダー）。ゲームファイルは変更しません。
  6. 一度だけ：ウィンドウの行をコピー → Steam → Need for Speed Unbound → ⚙ → プロパティ →
     起動オプション → 貼り付け。
  7. ゲームモード → いつもどおりゲームを起動。

オフライン専用
  MOD はシングルプレイ用です。MOD を入れてオンラインで遊ぶと、EA アカウントが BAN される恐れがあります。

オフ / 削除
  オフにする：起動オプションからその行を消します — ゲームは MOD なしで起動します。
  削除：さらにこのフォルダーも削除します。
  + アプリケーションメニューの項目：~/.local/share/applications/unbound-soundtrack.desktop
  + ブラウザーのウィンドウ用プロファイル（Discover の Firefox）：~/.var/app/org.mozilla.firefox/data/unbound-soundtrack-window — Chrome の場合：~/.var/app/com.google.Chrome/data/unbound-soundtrack-window

うまく動かないとき
  - ログ：data/log.txt と data/steamos-start.log。
  - 最初からやり直す：プログラムを閉じて "data" フォルダーを削除。
  - バグ報告：https://forms.gle/StNa4GFZRHckFVpi8 （やったこと + ログの最後の部分）。

---------------------------------------------------------------------
Need for Speed および NFS Unbound は Electronic Arts Inc. の商標です。
Electronic Arts および Criterion Games が制作・承認・サポートしたものではありません。
ソースコード："source" フォルダー（GPL v3）。クレジットとライセンス：THIRD-PARTY.txt。
