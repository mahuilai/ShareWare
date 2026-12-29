# ShareWare · 雨夜刀战

为《生死狙击 1》本地离线训练制作的 Unity 模组。按 **F12** 打开菜单，练习连跳、测试幻锋拔刀时机，或让粉色法阵和雨夜甲板一起亮起来。

![双塔惊魂实机，甲板上的集装箱倒影、粉色光效与歌词岛](docs/RainLive2.png)

## 3.0 新功能

### 幻锋 · 从入鞘到下一次拔刀

**Lite** 保留手动朝向，只在正前方 90° 范围内选择目标。**暴力拔刀** 会转向圈内最近的敌人。法阵半径取菜单距离和幻锋当前刀距中较小的值，实际命中由离线服务端判定。

开启「自动收刀」后，模组通过原版 E 动作入鞘，使用左键拔刀。装备支持快速收刀的握把充能器时，会读取连拔窗口。实机曾在 219.2 个游戏单位处触发拔刀，依次进入拔刀、快速收刀和入鞘待机三个动画状态。这个距离是一次测试读数。

![幻锋入鞘与脚下的粉色法阵](docs/Blade3.png)

### 快捷背包 · 一键切换 1–5 号位

在 **F12 → 快捷背包** 开启后，按数字键直接提交原版换包请求，省去先打开 B 菜单的步骤。每个背包都能单独改键。点按键名，再按新键，退格清除，Esc 取消。开启后数字键优先换包，仍受房间的换包条件限制。

### 雨夜水反与霓虹光效

- 粉色法阵跟随玩家移动。拔刀时光环扩散，星芒和边缘光一起增强。在「音乐与光效」里把强度从 0 调到 100。
- 湿地 Shader 用平面反射呈现场景，用解析光线求交计算发光环和光球的局部倒影，并给周围湿润材质补光。没有全场景 DXR 光追。
- 本机集成版把反射纹理宽度从 640 提到 960 像素。这个参数由独立的 BattleRemaster 控制。

### 音乐、身法和实时仪表

导入本地音乐后，灵动岛会显示封面、曲名、播放进度、当前歌词和下一句。训练仪表支持高速彩虹渐变、速度曲线、单跳增速、腾空时间、按键回显和最佳连跳记录。

![身法页，八向空中加速、按住或点按激活、速度反馈](docs/ShareWare2-Movement.png)

三张图均来自本机离线集成版。身法页截图来自 2.x 扩展版。截图中的地图、武器、封面、歌词、特效贴图和其他插件界面由各自的资源提供。

## 构建核心版

适用于 Windows、Unity 2019.4 Mono、BepInEx 5、HarmonyX 和 .NET Framework 4.8。需要能编译 net48 的 .NET SDK 和开发包。仅限自行拥有或获授权的本地离线环境。

1. 将自己的编译引用放入下表目录。仓库不分发游戏程序集和第三方二进制。
2. 在仓库根目录运行 `dotnet build ShareWare.csproj -c Release`。
3. 将 `bin/Release/net48/ShareWare.dll` 放入离线客户端的 `BepInEx/plugins/ShareWare/`。先备份已有版本。

| 目录 | 所需内容 |
| --- | --- |
| `refs/Core/` | BepInEx.dll、0Harmony.dll |
| `refs/Managed/` | 与离线客户端匹配的 UnityEngine*.dll |
| `refs/Game/` | 可编译引用的 Assembly-CSharp.dll、Entitas.dll、SSJJEntitas_Library.dll、SSJJUserCmd_Library.dll、SSJJMath_Library.dll 及对应版本的传递依赖 |

公开版要求显式指定两个路径。在启动离线客户端的同一个 PowerShell 会话设置以下变量，再从该会话启动自己的离线启动脚本。将示例路径换成实际绝对路径。

```powershell
$env:SHAREWARE_OFFLINE_DATA = 'D:\Offline\SSJJ_BattleClient_Unity_Data'
$env:SHAREWARE_OFFLINE_SERVER = 'D:\Offline\SSJJ-Server\SSJJ-Server.exe'
```

第一个变量指向 Unity 的 Data 目录，第二个指向本地服务端程序。路径缺失或客户端目录不匹配时插件会停用。服务端进程匹配后才会启用训练逻辑。进程检查不能验证网络的实际目的地，请勿将模组装入官方客户端或连接公共服务器。

**核心版** 包含身法、幻锋、背包、仪表、音乐和光效。默认编译无需 VapeV4。**扩展版** 的适配代码位于 `src/Optional/`，需要自行取得有权使用的兼容 VapeV4 源码。用 `dotnet build -c Release -p:V="D:\LocalSources\VapeV4"` 引用源码根目录。扩展依赖的目录和文件清单见项目文件。

## 本地音乐与视觉资源

安装 Python 3、FFmpeg 和 ffprobe，确保命令在 PATH 中。准备带内嵌封面的 MP3 或 FLAC，配合内嵌时间轴歌词或同名 LRC 文件。用自己的音乐执行以下命令，输出目录须为空。

```powershell
py -3 tools/library.py "D:\Music\song" ".\Media" --lyrics "D:\Music\歌词"
```

将生成的 Media 文件夹放到 ShareWare.dll 旁边，在 **F12 → 音乐与光效** 开启歌词灵动岛。转换工具只读本地文件，不联网下载歌曲。缺少封面或时间轴的曲目会跳过。

- 可选的 `Media/ring.png` 用于自定义法阵。缺少贴图时公开版使用程序生成的光环。
- 实时毛玻璃依赖 BattleRemaster 的 `UI/SsjjBattleFrostedGlass`、`_BattleHudBlurTex` 和 `_BattleHudBlurReady`。缺少这些接口时使用深色背景。
- `shaders/SsjjWetFloor.shader` 供已有 BattleRemaster Unity 工程替换同名文件并重新构建 AssetBundle。单独安装插件不会替换地图材质。发光体参数由 `src/RainLight.cs` 传给 Shader。

## 验证与许可

公开版的核心、扩展两种配置均使用本地引用编译验证。实机截图和动画记录来自拆分前的离线集成版。不同客户端版本的组件、动作编号和渲染资源可能不同。

原创代码按 [MIT License](LICENSE) 发布。游戏、第三方源码、音乐、封面、歌词、贴图和截图中的第三方内容归各自权利人所有，不包含在代码许可内。本项目与游戏官方无隶属关系。
