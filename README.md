# StudioMapThumbnail (KK / KKS)

CharaStudio 地图列表旁显示缩略图网格；支持**自定义截图预览**与**收藏**。

当前版本：**1.5.18**

预编译 DLL 见 [Releases](https://github.com/MiunaKoyomi/StudioMapThumbnail/releases)。

## 功能

1. **缩略图网格**
   - 与左侧地图列表滚动 / 高亮同步
   - 左键选图；右键选图且不关闭面板
   - 若安装了 `starstorm.lightsettings`，提供 Map / Light 页签

2. **收藏**
   - ☆ / ★ 收藏；可一键只显示收藏
   - 收藏按 `mapNo` + 稳定 `fileName` 持久化，换游戏语言后尽量自动重匹配
   - UI 状态写入 `ui-panels.json`

3. **Map 编辑**
   - **截图替代预览图** / **恢复默认**（须先加载目标地图）
   - 用当前主相机截图写入 UserData；已有自定义图时会确认再替换

## 安装

1. 从 [Releases](https://github.com/MiunaKoyomi/StudioMapThumbnail/releases) 下载对应游戏的 DLL  
   - KK → `KK_StudioMapThumbnail.dll`  
   - KKS → `KKS_StudioMapThumbnail.dll`
2. 复制到游戏的 `BepInEx/plugins/`（或其子目录均可）
3. 重启 CharaStudio

依赖：BepInEx 5.x、Harmony（通常随 HF Patch）。

## UserData

```
{GameRoot}/UserData/StudioMapThumbnail/KK/
  custom/{mapNo}.png       # 用户截图预览
  original/{mapNo}.png     # 官方图缓存（不被截图覆盖）
  favorites.json
  ui-panels.json
{GameRoot}/UserData/StudioMapThumbnail/KKS/  # 同上
```

加载优先级：`custom` → 官方 AB / KKS 内嵌 → `original` 缓存 → 灰底 + 标题（仅无图时）。

主键与标题字段说明见 [`docs/keys-and-versions.md`](docs/keys-and-versions.md)。

## 工程结构

```
StudioMapThumbnail/
  StudioMapThumbnail.sln
  StudioMapThumbnail.Shared/      # UI / 存储 / 窗口控制器
  KK_StudioMapThumbnail/          # KK：MapList.Init / MapInfo
  KKS_StudioMapThumbnail/         # KKS：MapList.InitList / 内嵌缩略图
  docs/
```

Shared Project 模式，与常见 KK/KKS 双目标插件相同。

## 自行编译

需要本机已安装对应游戏的 `CharaStudio_Data/Managed` 与 BepInEx。

1. 打开两个 `.csproj`，把 HintPath 改成你的游戏路径；或把所需 DLL 放到各自 `lib/`  
2. 用 Visual Studio / MSBuild 编译 Release：

```bat
msbuild StudioMapThumbnail.sln /p:Configuration=Release
```

产出：

- `KK_StudioMapThumbnail/bin/Release/KK_StudioMapThumbnail.dll`
- `KKS_StudioMapThumbnail/bin/Release/KKS_StudioMapThumbnail.dll`

## 许可 / 来源

基于社区 [StudioMapThumbnail 1.3.1](https://koikatsumodshop.booth.pm/items/5837487) 反编译重构与功能扩展。  
原作者要求「请勿再分发」原版包；本仓库发布的是重构后的源码与自编译二进制，请尊重原作署名。若原作者有异议，请开 Issue 联系处理。
