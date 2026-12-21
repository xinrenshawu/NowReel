# NowReel · 正在热映

一个在 Windows 本地运行的豆瓣热映电影浏览器。打开后默认显示北京的在映影片，点击左上角城市名可按中文或拼音切换城市。

## 直接运行

在 [Releases](https://github.com/xinrenshawu/NowReel/releases/latest) 下载 `NowReel.exe`，双击启动。目标环境为 Windows 10/11 x64、.NET Framework 4.8 和 [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)。首次加载需要联网，不需要安装 Node.js、Python 或本地服务。

- 用搜索框或 `Ctrl + F` 按片名、导演、演员筛选当前城市的热映影片。
- 选择「评分优先」对结果降序排列。尚未评分的影片保留在列表末尾。
- 点击海报查看剧情、评分、评价人数、导演、主演、类型和上映日。按 `Esc` 返回。
- 点击右上角刷新按钮重新获取当前城市数据。

![热映列表](docs/list.png)

<details>
<summary>查看影片详情界面</summary>

![影片详情](docs/detail.png)

</details>

## 技术与数据

C# WinForms 承载 WebView2。一个视图运行内嵌的 HTML、CSS 和原生 JavaScript 界面，另一个视图正常加载[豆瓣电影热映页](https://movie.douban.com/cinema/nowplaying/beijing/)及用户选中的影片详情。界面通过受限消息与 C# 通信。仅解析热映区，过滤即将上映的条目，按影片 ID 去重。详情按需读取，海报复用原页面的图片响应。

列表按城市缓存 10 分钟，详情按影片缓存 24 小时。网络异常时可使用 7 天内的列表和 30 天内的详情并显示提示。数据、图片、WebView2 用户目录及随程序分发的 SDK 文件和许可说明位于 `%LOCALAPPDATA%\NowReel`。退出程序后可删除该目录重置缓存。

本项目与豆瓣无隶属关系。影片信息和海报来自豆瓣电影及相关权利人。数据随城市、时间及页面可用性变化。页面加载缓慢或要求验证时，可点击「查看原页」自行处理，或稍后重试。程序不会自动解答验证码。若网页结构调整，请检查 `src/extract.js`。

## 从源码构建

在 Windows x64 项目根目录打开 PowerShell。构建使用系统 .NET Framework 自带的 C# 编译器，第一次运行会从 NuGet 下载固定版本的 WebView2 SDK 并校验 SHA-256。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
.\dist\NowReel.exe
```

`build.ps1` 将代码、界面、WebView2 托管程序集和 x64 加载器嵌入单个 `dist\NowReel.exe`。分发时只需该文件，运行机器仍需 WebView2 Runtime。

## 测试

离线解析用例需要 Node.js 18 或更高版本。联机测试运行已编译程序，读取北京列表，测试搜索与排序，打开首部影片详情，再切换上海。日志与截图保存在 `dist`，成功时日志末尾为 `PASS`。联机测试依赖豆瓣页面可用且首部影片有简介。

```powershell
node --test tests/extract.test.js
Start-Process .\dist\NowReel.exe -ArgumentList '--smoke' -Wait
Get-Content .\dist\smoke.log -Tail 8
```

| 路径 | 内容 |
| --- | --- |
| `src/Program.cs`、`src/app.manifest` | 入口、依赖释放与 DPI 配置 |
| `src/MovieWindow.cs`、`src/Posters.cs` | 页面加载、缓存、超时处理与图片复用 |
| `src/index.html`、`src/app.js` | 界面与交互 |
| `src/extract.js` | 城市、热映影片和剧情解析 |
| `src/Smoke.cs`、`tests/` | 联机与离线测试 |
