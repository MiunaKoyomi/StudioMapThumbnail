# StudioMapThumbnail (KK / KKS)

CharaStudio 地图列表旁显示缩略图网格；支持**自定义截图预览**与**收藏栏**。

版本：**1.5.18**  
结构：`StudioMapThumbnail.Shared`（共享）+ `KK_StudioMapThumbnail` / `KKS_StudioMapThumbnail`（游戏壳），对齐 KKUnityExporter 的 Shared Project 模式。

源码目录：`K:\KoikatsuProject\MiunaPlugin\StudioMapThumbnail`  
远程：https://github.com/MiunaKoyomi/StudioMapThumbnail


## 设计文档（本仓库）

- [`docs/keys-and-versions.md`](docs/keys-and-versions.md) — **Map key / 预览 key 约定**、标题用什么字段、以及「自定义 Map 版本栏 + 侧向折叠」待做方案。

## 功能
1. **缩略图网格**（原插件）  
   - 与左侧地图列表滚动/高亮同步  
   - 左键选图；右键选图且不关闭面板  
   - 若安装了 `starstorm.lightsettings`，提供 Map / Light 页签

2. **Favorites 栏**（可侧向折叠：顶栏 `Favorites ◀` / `★`）  
   - ☆ / ★ 收藏；点击项选图；状态写入 `ui-panels.json`

3. **Map编辑 栏**（可侧向折叠：顶栏 `Map编辑 ◀` / `✎`）  
   - **截图替代预览图** / **恢复默认**（须先加载目标地图）
   - 用当前主相机截图写入 UserData；已有自定义图时弹确认再替换

## UserData 路径

```
{GameRoot}/UserData/StudioMapThumbnail/KK/
  custom/{mapNo}.png       # 用户截图预览（主键 = Studio mapNo）
  original/{mapNo}.png     # 官方图缓存（不被截图覆盖）
  favorites.json
{GameRoot}/UserData/StudioMapThumbnail/KKS/  # 同上
```

加载优先级：`custom` → 官方 AB / KKS 内嵌 → `original` 缓存 → 灰底 + 蓝字白边标题（仅无图时）。

主键与标题字段说明见 [`docs/keys-and-versions.md`](docs/keys-and-versions.md)。
## 构建

本机需已安装对应游戏的 `CharaStudio_Data\Managed` 与 BepInEx。`.csproj` 内 HintPath 指向：

- KK：`K:\KK\kk\Koikatu\...`
- KKS：`K:\KK\kk\Sunshine\Koikatsu Sunshine EX BetterRepack R12\...`

如路径不同，改两个 csproj 中的 HintPath，或拷贝 API DLL 到各自 `lib\`。

```bat
msbuild StudioMapThumbnail.sln /p:Configuration=Release
```

产出：

- `KK_StudioMapThumbnail\bin\Release\KK_StudioMapThumbnail.dll`
- `KKS_StudioMapThumbnail\bin\Release\KKS_StudioMapThumbnail.dll`

拷到对应游戏的插件目录（覆盖旧版同名 DLL）。本机 KK 实际路径为：

`K:\KK\kk\Koikatu\BepInEx\plugins\MiunaPlugin\KK_StudioMapThumbnail.dll`

（不要只拷到 `plugins\` 根目录——Studio 加载的是 `MiunaPlugin` 子目录里那份。）

## 工程布局

```
StudioMapThumbnail/
  StudioMapThumbnail.sln
  StudioMapThumbnail.Shared/     # UI / 存储 / 窗口控制器
  KK_StudioMapThumbnail/         # Harmony: MapList.Init, MapInfo
  KKS_StudioMapThumbnail/         # Harmony: MapList.InitList, MapThumbnailInfo + 内嵌 PNG
```

## 手测清单

- [ ] 打开地图页，有官方图的格子正常  
- [ ] 灰格点「截图」：未加载目标图时有提示；加载后截图成功并刷新  
- [ ] 再点「替换」出现确认框  
- [ ] ★ 收藏出现在侧栏；重启 Studio 仍在  
- [ ] 右键选图不关面板  

## 许可 / 来源

基于社区 `StudioMapThumbnail` 1.3.1 反编译重构与功能扩展；提交 GitHub 前请自行确认原作者许可与署名要求。
