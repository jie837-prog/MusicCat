# Music Cat · 桌面打碟猫

<p align="center">
  <img src="docs/shot-widget-dark-black.png" width="330" alt="Music Cat 1.14.6 desktop widget">
</p>

> 一只坐在桌面上的猫 DJ。它跟着系统里正在播放的音乐打碟、眨眼、按垫子，还会把歌词一句句往上推。
>
> A cat DJ that lives on your desktop. It spins, blinks and hits the pads along with whatever your system is playing — and pushes the lyrics upward, line by line.

**作者 / Author：TXJ（极帧社 FrameLab FY）· 15 岁独立开发者 / 15-year-old independent developer**

**开源协议 / License：MIT**

**最新版本 / Latest：`1.14.6`（2026-12-20）**

[安装包 / Installer](https://aka.doubaocdn.com/s/qkpXGNnC7Y) · [官网 / Website](https://4m2x6h2yhmrpr.doubao.link/app/app_17ec9jcbwrg) · [全部截图 / Screenshots](#截图--screenshots) · [更新日志 / Changelog](#更新日志--changelog)

---

## 1.14.6 更新了什么 / What's New in 1.14.6

这一版只做一件事：把歌词区域彻底修好。

- **右侧不再裁掉半句**：歌词可用宽度按窗口真实客户区封顶，长句不再贴边、不再只露一半。
- **当前句完整三行**：字号按真实加粗字重测量后自动缩放，句尾不再被省略号截断；上一句、下一句保持两行淡出。
- **槽位高度跟随内容**：不再因为固定 52 像素把第三行切掉。
- **换句仍是连续上滑**：下方句子升入中位、原当前句上移缩小变暗、上一句淡出；只有真正换句才触发重排，减少卡顿。

This release is focused on the lyric area:

- **No more half-cut lines on the right** — the usable width is capped by the real client area.
- **Three full lines for the current lyric** — auto-sized with the real semibold typeface, no more ellipsis at the end.
- **Content-driven slot heights** — the third line is no longer clipped by a fixed 52 px box.
- **Continuous three-row slide** — the next line rises into the centre, the current line shrinks and dims upward, the previous line fades out; re-layout happens only on a real line change.

---

## 目录 / Table of Contents

- [这是什么 / What Is This](#这是什么--what-is-this)
- [截图 / Screenshots](#截图--screenshots)
- [功能详解 / Feature Details](#功能详解--feature-details)
- [技术实现 / How It Works](#技术实现--how-it-works)
- [系统要求 / Requirements](#系统要求--requirements)
- [下载与安装 / Download & Install](#下载与安装--download--install)
- [使用说明 / Usage](#使用说明--usage)
- [设置项 / Settings](#设置项--settings)
- [快捷键 / Hotkeys](#快捷键--hotkeys)
- [更新日志 / Changelog](#更新日志--changelog)
- [关于 AI 使用的声明 / AI Usage Disclosure](#关于-ai-使用的声明--ai-usage-disclosure)
- [开源协议 / License](#开源协议--license)

---

## 这是什么 / What Is This

**中文**

Music Cat 是一个 Windows 桌面挂件：一只剪影猫坐在 DJ 控制器后面，两只前爪搭在转盘上。它自己不播放音乐，而是「听」你电脑里正在响的声音——网易云、QQ 音乐、Spotify、浏览器、汽水音乐都行——然后跟着节拍动起来。

它不是录屏，也不是普通的悬浮歌词插件，而是一个**透明分层窗口**：除了猫、打碟机和歌词，周围全是你的壁纸，没有底板、没有边框、没有标题栏。

**English**

Music Cat is a Windows desktop widget: a silhouette cat sitting behind a DJ controller, both front paws resting on the platters. It does not play music — it *listens* to whatever your system is already playing (NetEase Cloud Music, QQ Music, Spotify, any browser, Soda Music, etc.) and moves to the beat.

It is not a screen recorder and not an ordinary floating-lyrics plugin. It is a **layered transparent window**: apart from the cat, the deck and the lyrics, everything is your wallpaper — no panel, no border, no title bar.

---

## 截图 / Screenshots

> 以下全部是 **1.14.6 实机运行截图**，没有渲染图。默认折叠，点开分组后可以并排看；点任意一张可打开原图。
>
> Every image below is a **real 1.14.6 capture**, not a render. Groups are collapsed by default — expand one to see the images side by side, and click any image for the full-size original.

<details open>
<summary><b>主界面 · 三种质感 / Three finishes</b>（3 张）</summary>
<br>
<table>
<tr>
<td align="center"><a href="docs/shot-widget-dark-black.png"><img src="docs/shot-widget-dark-black.png" width="240"></a><br><sub>深色磨砂 / Dark Frosted</sub></td>
<td align="center"><a href="docs/shot-widget-glass-black.png"><img src="docs/shot-widget-glass-black.png" width="240"></a><br><sub>透明玻璃 / Clear Glass</sub></td>
<td align="center"><a href="docs/shot-widget-jelly-black.png"><img src="docs/shot-widget-jelly-black.png" width="240"></a><br><sub>果冻 / Jelly</sub></td>
</tr>
</table>
</details>

<details>
<summary><b>小猫毛色 · 黑猫 / 白猫 / 黑白花纹</b>（3 张）</summary>
<br>
<table>
<tr>
<td align="center"><a href="docs/shot-widget-dark-black.png"><img src="docs/shot-widget-dark-black.png" width="240"></a><br><sub>黑猫 / Black</sub></td>
<td align="center"><a href="docs/shot-widget-white-cat.png"><img src="docs/shot-widget-white-cat.png" width="240"></a><br><sub>白猫 / White</sub></td>
<td align="center"><a href="docs/shot-widget-mixed-cat.png"><img src="docs/shot-widget-mixed-cat.png" width="240"></a><br><sub>黑白花纹 / Mixed</sub></td>
</tr>
</table>
</details>

<details>
<summary><b>主题与歌词配色 / Theme &amp; lyric accents</b>（3 张）</summary>
<br>
<table>
<tr>
<td align="center"><a href="docs/shot-widget-light.png"><img src="docs/shot-widget-light.png" width="240"></a><br><sub>白色主题 / Light theme</sub></td>
<td align="center"><a href="docs/shot-widget-pink.png"><img src="docs/shot-widget-pink.png" width="240"></a><br><sub>粉色歌词 / Pink</sub></td>
<td align="center"><a href="docs/shot-widget-blue.png"><img src="docs/shot-widget-blue.png" width="240"></a><br><sub>蓝色歌词 / Blue</sub></td>
</tr>
</table>
</details>

<details>
<summary><b>十种语言界面 / Ten-language UI</b>（10 张）</summary>
<br>
<table>
<tr>
<td align="center"><a href="docs/shot-settings-language.png"><img src="docs/shot-settings-language.png" width="300"></a><br><sub>简体中文</sub></td>
<td align="center"><a href="docs/shot-settings-language-hant.png"><img src="docs/shot-settings-language-hant.png" width="300"></a><br><sub>繁體中文</sub></td>
<td align="center"><a href="docs/shot-settings-language-en.png"><img src="docs/shot-settings-language-en.png" width="300"></a><br><sub>English</sub></td>
</tr>
<tr>
<td align="center"><a href="docs/shot-settings-language-ko.png"><img src="docs/shot-settings-language-ko.png" width="300"></a><br><sub>한국어</sub></td>
<td align="center"><a href="docs/shot-settings-language-ja.png"><img src="docs/shot-settings-language-ja.png" width="300"></a><br><sub>日本語</sub></td>
<td align="center"><a href="docs/shot-settings-language-ru.png"><img src="docs/shot-settings-language-ru.png" width="300"></a><br><sub>Русский</sub></td>
</tr>
<tr>
<td align="center"><a href="docs/shot-settings-language-es.png"><img src="docs/shot-settings-language-es.png" width="300"></a><br><sub>Español</sub></td>
<td align="center"><a href="docs/shot-settings-language-fr.png"><img src="docs/shot-settings-language-fr.png" width="300"></a><br><sub>Français</sub></td>
<td align="center"><a href="docs/shot-settings-language-de.png"><img src="docs/shot-settings-language-de.png" width="300"></a><br><sub>Deutsch</sub></td>
</tr>
<tr>
<td align="center"><a href="docs/shot-settings-language-pt.png"><img src="docs/shot-settings-language-pt.png" width="300"></a><br><sub>Português</sub></td>
<td align="center"><sub>切换后立即生效<br>设置窗、托盘、挂件同步</sub></td>
<td align="center"><sub>Settings, tray and widget<br>switch together</sub></td>
</tr>
</table>
</details>

<details>
<summary><b>设置窗口 · 五个页面 / Settings, five pages</b>（5 张）</summary>
<br>
<table>
<tr>
<td align="center"><a href="docs/shot-settings-general.png"><img src="docs/shot-settings-general.png" width="300"></a><br><sub>通用 / General</sub></td>
<td align="center"><a href="docs/shot-settings-appearance.png"><img src="docs/shot-settings-appearance.png" width="300"></a><br><sub>外观 / Appearance</sub></td>
</tr>
<tr>
<td align="center"><a href="docs/shot-settings-language.png"><img src="docs/shot-settings-language.png" width="300"></a><br><sub>语言 / Language</sub></td>
<td align="center"><a href="docs/shot-settings-features.png"><img src="docs/shot-settings-features.png" width="300"></a><br><sub>功能 / Features</sub></td>
</tr>
<tr>
<td align="center"><a href="docs/shot-settings-about.png"><img src="docs/shot-settings-about.png" width="300"></a><br><sub>关于 / About</sub></td>
<td align="center"><a href="docs/shot-settings-language-en.png"><img src="docs/shot-settings-language-en.png" width="300"></a><br><sub>Language · English</sub></td>
</tr>
</table>
</details>

<details>
<summary><b>设置窗口 · 白色主题 / Light settings</b>（1 张）</summary>
<br>
<p align="center"><a href="docs/shot-settings-about-light.png"><img src="docs/shot-settings-about-light.png" width="420"></a></p>
</details>

<details>
<summary><b>工具弹窗 / Utility dialogs</b>（2 张）</summary>
<br>
<table>
<tr>
<td align="center"><a href="docs/shot-github_popup.png"><img src="docs/shot-github_popup.png" width="340"></a><br><sub>极速 GitHub / GitHub accelerator</sub></td>
<td align="center"><a href="docs/shot-help_popup.png"><img src="docs/shot-help_popup.png" width="340"></a><br><sub>使用帮助 / Help</sub></td>
</tr>
</table>
</details>

---

## 功能详解 / Feature Details

### 1. 跟着系统音乐动 / Reacts to system audio

**中文**

- 通过 Windows **SMTC（System Media Transport Controls）** 读取当前曲目、歌手、播放状态与进度，不需要账号，也不接入任何平台 SDK。
- 通过 **WASAPI 回环**抓系统输出，算出整体音量与低频（鼓点）两条包络。转盘转速、猫身起伏、垫子闪光都踩在真实鼓点上，不是随机动画。
- 播放 / 暂停 / 上一首 / 下一首是**双向控制**：点挂件上的按钮，播放器真的会响应。

**English**

- Reads track, artist, playback state and position through Windows **SMTC** — no account, no per-platform SDK.
- Captures system output with **WASAPI loopback** and derives two envelopes: overall loudness and low-band (kick) energy. Platter speed, body bounce and pad flashes are genuinely beat-driven.
- Play / pause / previous / next are **bidirectional**: the buttons on the widget really control your player.

### 2. 三行滚动歌词 / Three-line scrolling lyrics

**中文**

- 上一句 / 当前句 / 下一句三行同屏，当前句高亮，换句时整组连续上滑，不跳变、不只换字。
- 当前句最多三行完整展示；长句自动缩小字号，宽度按窗口真实客户区封顶，右侧不再被裁掉。
- 优先读本地 `.lrc` 与持久索引；汽水音乐优先直接读本地 `LunaCache` 时间轴；没有本地缓存时再用 LRCLIB / 网易云双源补全。
- 歌词时间轴直接使用 LRC 真实时间，汽水 OCR 只在高亮行兜底，偏移夹在 ±0.7 秒内。
- 启动阶段只显示「正在找歌词…」，不会先弹「该歌曲暂无歌词」再突然出词。
- 换歌时旧歌词会被判定为过期，不会把上一首的最后一句套到新歌上。

**English**

- Previous / current / next lines share one viewport. On a line change the whole stack slides upward continuously — no jump cut, no text-only swap.
- The current line can use three full lines; long lines auto-shrink, and the width is capped by the real client area, so nothing is cut on the right.
- Reads local `.lrc` files and a persistent index first; for Soda Music it reads the local `LunaCache` timeline directly; falls back to LRCLIB / NetEase when no local cache exists.
- The timeline uses real LRC timestamps; Soda OCR is only a fallback for the highlighted line, clamped to ±0.7 s.
- During startup it shows “finding lyrics…” only — never “no lyrics for this song” followed by a sudden appearance.
- On track change the old lyrics are marked stale, so the previous song's last line cannot leak into the new one.

### 3. 歌词外观 / Lyric appearance

**中文**

- 四种歌词风格：**发光 / 卡拉 OK 逐字 / 纯黑 / 纯白**。
- 六种强调色：白、粉、蓝、紫、青、绿。
- 逐字高亮独立更新，不触发整块重排；换句动画只改位移、缩放和透明度。
- 0.32 秒三次缓出曲线，接近 QQ 音乐 / 网易云那种「推上去」的手感。

**English**

- Four lyric styles: **Glow / Karaoke per-character / Solid black / Solid white**.
- Six accents: white, pink, blue, purple, cyan, green.
- Per-character highlighting updates independently and never re-lays out the block; the line-change animation only touches offset, scale and opacity.
- A 0.32 s cubic ease-out, close to the “push upward” feel of QQ Music / NetEase Cloud Music.

### 4. 十种语言 / Ten languages

**中文**

- 简体中文、繁體中文、English、日本語、한국어、Русский、Español、Français、Deutsch、Português。
- 挂件、设置窗、帮助、更新日志一起切换，不用重启。

**English**

- Simplified Chinese, Traditional Chinese, English, Japanese, Korean, Russian, Spanish, French, German and Portuguese.
- The widget, settings window, help and changelog switch together; no restart.

### 5. 三种质感、两种主题 / Three finishes, two themes

**中文**

- **深色磨砂**：接近不透明的深紫玻璃，字最清楚。
- **透明玻璃**：半透明，更像贴在壁纸上的贴纸。
- **果冻**：高光更强、边缘更亮，偏可爱风。
- 主题可跟随系统，也可固定深色或白色；白色主题下猫、打碟机、播放器和设置页一起变白，绿色眼睛与彩色垫子保持原样。
- 缩放 0.70×–2.00×，透明度 0.40–1.00，位置、形态、锁定状态都会记住。

**English**

- **Dark frosted** — near-opaque dark-violet glass, most legible.
- **Clear glass** — semi-transparent, like a sticker on your wallpaper.
- **Jelly** — stronger highlights and brighter edges, the cute option.
- Theme can follow the system or be pinned to dark / light. In light theme the cat, deck, player and settings all turn white while the green eyes and coloured pads stay.
- Scale 0.70×–2.00×, opacity 0.40–1.00; position, form and lock state are remembered.

### 6. 黑猫、白猫、黑白花纹 / Three coats

**中文**

- 黑猫：经典剪影、黄绿竖瞳、粉鼻、胡须和尾巴。
- 白猫：白色身体与深色描边，夜里也看得清。
- 黑白花纹：左右拼色，像戴了一只眼罩。
- 毛色与主题、质感互不影响，可以自由组合。

**English**

- Black: the classic silhouette with yellow-green slit pupils, pink nose, whiskers and tail.
- White: white body with a dark outline, still readable at night.
- Mixed: a two-tone face, like a little mask.
- Coat, theme and finish are independent and can be combined freely.

### 7. 独立设置窗口 / Separate settings window

**中文**

- 设置是**完全独立的窗口**，左导航 + 右卡片，不占挂件空间。
- 五个页面：**通用、外观、语言、功能、关于**。
- 支持最小化 / 最大化，最大化会真正铺满整块屏幕。
- 关于页可以检查更新、看完整更新日志、打开官网、打开软件根目录、退出。

**English**

- Settings is a **separate window** with a left nav and right-hand cards; it never takes space from the widget.
- Five pages: **General, Appearance, Language, Features, About**.
- Minimize / maximize supported; maximize truly fills the screen.
- The About page can check for updates, open the full changelog, open the website, open the app's root folder and quit.

### 8. 多屏镜像 / Multi-monitor mirrors

**中文**

- 最多添加 **5 个镜像**，每个镜像可以放到任意一块显示器上。
- 与主挂件完全同步：同一首歌、同一个节拍、同一句歌词、同一个进度。
- 镜像可单独删除，位置单独记忆。

**English**

- Add up to **5 mirrors**, each on any monitor.
- Fully in sync with the main widget: same track, same beat, same lyric line, same position.
- Mirrors can be removed individually and remember their own positions.

### 9. 托盘、自启、单实例、快捷键 / Tray, autostart, single instance, hotkey

**中文**

- 托盘图标可显示 / 隐藏挂件、锁定、开机自启、打开设置、退出。
- 开机自启只写 `HKCU\...\Run`，不需要管理员权限，也不装服务。
- 单实例：重复双击只会把已有挂件叫到前面，不会开出第二只猫。
- 默认 `Alt + Shift + M` 切换置顶，可在设置里自己录一个。

**English**

- The tray icon can show / hide the widget, lock it, toggle autostart, open settings and quit.
- Autostart writes only to `HKCU\...\Run` — no admin rights, no service.
- Single instance: launching again brings the existing cat forward instead of spawning a second one.
- Default `Alt + Shift + M` toggles always-on-top; you can record your own in Settings.

### 10. 播放控制与音量 / Playback and volume

**中文**

- 底部一排控制键：歌词开关、上一首、播放 / 暂停、下一首、菜单、音量。
- 进度条可拖动跳转，右侧显示当前时间。
- 音量条单独弹出，直接调系统音量，不需要切到播放器。

**English**

- Bottom row: lyrics toggle, previous, play / pause, next, menu, volume.
- The progress bar is draggable for seeking, with the current time on the right.
- A separate volume slider adjusts system volume without switching to your player.

### 11. 极速 GitHub / GitHub accelerator

**中文**

- 设置 → 关于旁边的「极速 GitHub」会先把 `github.com` 指到可用线路，再去掉无关跳转，只留下仓库、Release、Issue 这些真正要用的页面。
- 不用登录，不改系统设置，关掉就恢复原样。
- 工具随 Music Cat 一起安装（`Assets\GitHubFast.exe`），不联网也能启动。

**English**

- The “GitHub accelerator” next to About points `github.com` at a reachable route, then strips unrelated redirects and keeps only repositories, Releases and Issues.
- No login, no system changes; closing it restores everything.
- It ships with Music Cat (`Assets\GitHubFast.exe`) and starts even offline.

### 12. 更新与日志 / Updates and changelog

**中文**

- 「检查更新」带进度条，从更新清单读取最新版本号与说明。
- 完整历史日志独立成一个小弹窗，从「检查更新」旁边点开。
- 站点地址不写死在代码里：改 `SiteConfig.cs` 的 `Placeholder`，或在 `%APPDATA%\FrameLab\MusicCat\site.json` 写 `{ "base": "https://你的站点根" }`。

**English**

- “Check for updates” shows a progress bar and reads the latest version and notes from the manifest.
- The full history opens in its own popup next to “Check for updates”.
- The site address is not hard-coded: edit `Placeholder` in `SiteConfig.cs`, or write `{ "base": "https://your-site-root" }` into `%APPDATA%\FrameLab\MusicCat\site.json`.

---

## 技术实现 / How It Works

| 模块 / Part | 做法 / Approach |
|---|---|
| 窗口 / Window | WPF `WindowStyle=None` + `AllowsTransparency=True` 分层窗口，无底板、无边框 |
| 媒体信息 / Media info | `Windows.Media.Control` 的 `GlobalSystemMediaTransportControlsSessionManager` |
| 节拍 / Beat | NAudio WASAPI loopback，分别计算整体 RMS 与低频能量，再做平滑 |
| 动画 / Animation | 40 ms `DispatcherTimer` 驱动 `Advance(dt)`，每帧 `InvalidateVisual()` 重绘，全部矢量 |
| 歌词 / Lyrics | 本地 `.lrc` + 持久索引 + 汽水 `LunaCache`，LRCLIB / 网易云兜底，自写时间轴对齐 |
| 截图 / 托盘 / Tray | 无第三方 UI 框架；`NotifyIcon` 做托盘，其余手写 |

没有 Electron、没有 WebView。程序是单文件 exe，约 26 MB（自包含运行时会更大）。

No Electron, no WebView. The app ships as a single exe of roughly 26 MB (larger if the runtime is bundled).

---

## 系统要求 / Requirements

**中文**

- Windows 10 2004（build 19041）或更高，Windows 11 推荐。
- .NET 8 Desktop Runtime（使用自包含版本则不需要）。
- 播放器需要支持 Windows 媒体会话（主流播放器和浏览器都支持）。

**English**

- Windows 10 2004 (build 19041) or newer; Windows 11 recommended.
- .NET 8 Desktop Runtime (not required for the self-contained build).
- The player must expose a Windows media session (all mainstream players and browsers do).

---

## 下载与安装 / Download & Install

**中文**

- [下载 `MusicCat-Setup-1.14.6.exe`](https://aka.doubaocdn.com/s/qkpXGNnC7Y)，双击安装。
- 或打开[官网](https://4m2x6h2yhmrpr.doubao.link/app/app_17ec9jcbwrg)，在「桌面端」里下载安装包。
- 首次启动会在托盘出现图标，同时在屏幕右下角出现挂件。

**English**

- [Download `MusicCat-Setup-1.14.6.exe`](https://aka.doubaocdn.com/s/qkpXGNnC7Y) and run it.
- Or open the [website](https://4m2x6h2yhmrpr.doubao.link/app/app_17ec9jcbwrg) and download from the desktop section.
- On first launch a tray icon appears and the widget shows up near the bottom-right of the screen.

---

## 使用说明 / Usage

**中文**

- 直接拖猫或打碟机就能移动；拖到哪记到哪。
- 单击播放 / 暂停；双击不切换形态（已移除，避免误触）。
- 右键托盘图标可以开关挂件、锁定、打开设置。
- 想改大小：设置 → 通用 → 缩放。
- 想换猫：设置 → 外观 → 小猫外形。
- 想换语言：设置 → 语言。

**English**

- Drag the cat or the deck to move it; the position is remembered.
- Single click to play / pause. Double-click does nothing by design (form switching was removed to prevent accidental toggles).
- Right-click the tray icon to show / hide, lock, or open settings.
- To resize: Settings → General → Scale.
- To change the cat: Settings → Appearance → Coat.
- To change the language: Settings → Language.

---

## 设置项 / Settings

**中文**

- **通用**：缩放、透明度、锁定、重置位置、开机自启。
- **外观**：主题（跟随系统 / 深色 / 白色）、质感（深色磨砂 / 透明玻璃 / 果冻）、小猫外形（跟随主题 / 黑猫 / 白猫 / 黑白花纹）、滚动歌词、播放进度条。
- **语言**：十种界面语言。
- **功能**：在线歌词、歌词风格与强调色、节拍灵敏度、系统音量、运行模式（性能 / 省电）、置顶快捷键、多屏镜像。
- **关于**：版本号、更新日志、检查更新、打开官网、打开软件根目录、退出。

**English**

- **General**: scale, opacity, lock, reset position, autostart.
- **Appearance**: theme (system / dark / light), finish (dark frosted / clear glass / jelly), coat (follow theme / black / white / mixed), scrolling lyrics, progress bar.
- **Language**: ten UI languages.
- **Features**: online lyrics, lyric style and accent, beat sensitivity, system volume, run mode (performance / power saver), always-on-top hotkey, mirrors.
- **About**: version, changelog, check for updates, website, open app root folder, quit.

---

## 快捷键 / Hotkeys

**中文**

- 默认 **Alt + Shift + M**：挂件置顶 / 取消置顶。
- 可在 设置 → 功能 → 快捷键 里自己录一个。

**English**

- Default **Alt + Shift + M**: toggle always-on-top.
- Record your own in Settings → Features → Hotkey.

---

## 更新日志 / Changelog

### 1.14.6 — 2026-12-20

- 修复歌词右侧被裁掉半句：可用宽度按窗口真实客户区封顶。
- 当前句支持完整三行，字号按真实加粗字重测量并自动缩放，句尾不再省略。
- 槽位高度跟随内容，第三行不再被固定 52 像素切掉。
- 保持三行连续上滑，只有真正换句才重排。

### 1.14.5 — 2026-12-20

- 修复换歌后仍显示上一首歌词：汽水缓存必须用真实唱到的句子做文字校验。
- 修复歌词卡住、原地抽搐：同一句不再每帧重建三行。
- 启动不再被「换歌 5 秒保护」误伤，缓存命中约 1 秒出词。
- 新增汽水普通 LRC 缓存解析；换歌时旧窗口文字判定为过期。

### 1.14.4 — 2026-12-20

- 启动秒进歌词：本地 LRC 持久索引，歌手写法差异也能命中。
- 汽水音乐优先直接读本地 `LunaCache` 时间轴，不再等 OCR。
- 启动前 3 秒只显示「正在找歌词…」，不再先报「暂无歌词」。
- 关于页新增「打开软件根目录」。

### 1.14.3 — 2026-12-20

- 歌词改为三行连续上滑：下一句升入中位，原当前句上移缩小变暗，上一句淡出。
- 修复字号被误缩、只显示半句、上下行错位重复。
- 时间轴直接使用 LRC 真实时间，OCR 偏移夹在 ±0.7 秒内。
- 换句动画只改位移、缩放、透明度；合并十种语言、三种质感、三种毛色、音量条、帮助展开、日志导出等更新。

### 1.9.1 — 2026-12-20

- 设置面板换成 Music Cat 图标，新增「语言」页与「小猫外形」。
- 播放器面板加高，进度条并入同一行；关掉歌词后挂件自动变矮。
- 歌词接入 LRCLIB 与网易云双源；新增「极速 GitHub」入口。

### 1.8.0 — 2026-12-19

- 新增主题：跟随系统 / 深色 / 白色。
- 白色主题覆盖挂件、播放器与设置页。
- 新增中文 / English 界面切换。
- 修复白色主题下淡色文字看不清。

### 1.7.1 — 2026-12-18

- 修复 1.7.0 启动即闪退：节拍亮度属性自我调用导致栈溢出。
- 增加启动日志与崩溃兜底。

完整日志以软件内「关于 → 更新日志」为准。

---

## 关于 AI 使用的声明 / AI Usage Disclosure

**中文（重要，请先读）**

这个项目**部分使用了 AI 辅助**，如实说明如下：

- **使用了 AI 的部分**
  - 界面视觉方向、配色方案、部分文案的起草与打磨；
  - 部分代码的初稿（歌词时间轴对齐、节拍平滑、部分绘制函数的路径计算），由 AI 生成后我逐行阅读、修改并实际调试；
  - 官网页面（HTML/CSS）的结构与样式初稿；
  - 更新清单、README 等文档的措辞整理。
- **由我自己完成的部分**
  - 整体产品设计、功能取舍与交互逻辑；
  - 分层透明窗口、自绘动画层、媒体会话接入、节拍引擎的架构与联调；
  - 所有代码的最终审查、编译、打包、发布与线上问题定位（包括 1.7.0 启动栈溢出、1.14.5 换歌串词、1.14.6 歌词裁切）；
  - 全部实测：不同 DPI、双屏、低配省电模式，以及汽水音乐多曲切换。

> 一句话：**AI 是我的工具，不是作者。** 每一行留下来的代码我都读懂了，出了问题也是我自己修。

**English (important — please read)**

This project is **partly built with AI assistance**, stated honestly:

- **Where AI was used**
  - Visual direction, colour schemes, and drafting / polishing of some copy;
  - First drafts of some code (lyric timeline alignment, beat smoothing, path math in some drawing functions), generated by AI and then read, rewritten and debugged line by line by me;
  - Initial structure and styling of the website (HTML/CSS);
  - Wording cleanup for the update manifest, README and other docs.
- **What I did myself**
  - Overall product design, feature scoping and interaction logic;
  - Architecture and integration of the layered transparent window, the custom-drawn animation layer, the media-session bridge and the beat engine;
  - Final review, compilation, packaging, release and live debugging of all code (including the 1.7.0 stack overflow, the 1.14.5 wrong-song lyrics, and the 1.14.6 lyric clipping);
  - All real-world testing: multiple DPI settings, dual monitors, low-end power saver, and repeated track switching in Soda Music.

> In one line: **AI was my tool, not the author.** I understand every line that stayed in, and I fix the bugs myself.

---

## 开源协议 / License

**中文**

MIT License。你可以自由使用、修改、分发、商用，唯一要求是保留版权声明与许可声明。完整条款见 [LICENSE](LICENSE)。

**English**

MIT License. You may use, modify, distribute and commercialize it freely; the only requirement is to keep the copyright and license notice. See [LICENSE](LICENSE) for the full text.

### 修改与署名（一条请求，不是强制条款）/ Modifying and Crediting (a request, not a term)

**中文**

随便改，改多少都不用问我，也不需要授权——MIT 已经把这些权利给你了。

只有一个**请求**（不是法律要求）：如果你改了还发给别人，希望你在说明里带一句

> 基于 TXJ / 极帧社 FrameLab FY 的 Music Cat 修改

实在忘了、懒得写、或者联系不上我，也完全没关系，拿去用就好。

**English**

Change whatever you like, as much as you like — no need to ask me, no need for permission. MIT already grants you that.

There is exactly one **request** (not a legal requirement): if you modify it and pass it on, I'd love a line like

> based on Music Cat by TXJ / FrameLab FY

If you forget, skip it, or simply can't reach me — that's completely fine, just use it.

---

## 致谢 / Credits

- **NAudio** — 系统音频回环 / system audio loopback
- **Windows App SDK / WinRT** — 媒体会话读取 / media session access
- **LRCLIB / 网易云音乐** — 在线歌词兜底 / online lyric fallback
- **汽水音乐** — 本地歌词缓存 / local lyric cache

<p align="center"><sub>Made by TXJ · 极帧社 FrameLab FY · 2026</sub></p>
