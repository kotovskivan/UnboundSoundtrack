UNBOUND SOUNDTRACK  v1.0.6 — STEAM DECK / STEAMOS
把你自己的歌放进 Need for Speed Unbound —— 作为带你自己封面的新曲目。
免费的粉丝自制工具，作者 Kitivski + Claude。与 Electronic Arts 或 Criterion Games 没有任何关联。
网站：https://kotovskivan.github.io/UnboundSoundtrack/
English — 见本文件夹中的 README-EN.txt。翻译由 AI（Claude）完成。

需要
  - Steam Deck（SteamOS），桌面模式。
  - Steam 上的 Need for Speed Unbound。
  - 浏览器：Firefox 或 Chrome（从 Discover 安装）。
  - 游戏的加密密钥：https://www.nexusmods.com/needforspeedunbound/mods/97
  不需要 Frosty Mod Manager —— 程序会自己安装模组。

使用方法
  1. 把整个 zip 全部解压（右键 → 解压）到桌面或下载文件夹。
  2. 双击 "First Launch"。如果系统询问是否运行 —— 选是。
     在 SteamOS 上双击 "Unbound Soundtrack.exe" 打不开 —— 这是正常的。
  3. 语言 → 启动。首次启动最多需要一分钟，然后窗口会打开。
     之后：应用程序菜单 → 游戏 → Unbound Soundtrack（或此文件夹中的 "Launch"）。
  4. 粘贴密钥（或选择 nfsunbound.key 文件）。
  5. 添加歌曲 → 生成模组。模组会装进游戏（ModData 文件夹），不修改游戏文件。
  6. 只需一次：复制窗口里的那一行 → Steam → Need for Speed Unbound → ⚙ → 属性 →
     启动选项 → 粘贴。
  7. 游戏模式 → 像平常一样启动游戏。

仅限离线
  模组只用于单人游戏。带模组玩 Online 可能导致你的 EA 账号被封。

关闭 / 卸载
  关闭：从启动选项中删掉那一行 —— 游戏就会不带模组启动。
  卸载：再删除这个文件夹。
  + 应用程序菜单项：~/.local/share/applications/unbound-soundtrack.desktop
  + 浏览器窗口配置文件（Discover 里的 Firefox）：~/.var/app/org.mozilla.firefox/data/unbound-soundtrack-window —— Chrome 则是：~/.var/app/com.google.Chrome/data/unbound-soundtrack-window

出现问题时
  - 日志：data/log.txt 和 data/steamos-start.log。
  - 重新开始：关闭程序，删除 "data" 文件夹。
  - 报告 bug：https://forms.gle/StNa4GFZRHckFVpi8 （你做了什么 + 日志的末尾）。

---------------------------------------------------------------------
Need for Speed 和 NFS Unbound 是 Electronic Arts Inc. 的商标。
本程序并非由 Electronic Arts 或 Criterion Games 制作、认可或支持。
源代码："source" 文件夹（GPL v3）。致谢与许可证：THIRD-PARTY.txt。
