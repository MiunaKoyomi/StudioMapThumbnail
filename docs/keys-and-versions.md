# StudioMapThumbnail — 键约定与扩展设计

> 本文写在插件工程内（`KK-Plugins/StudioMapThumbnail/docs`），不写入 MindControl 工作区。  
> 版本锚点：插件 **1.4.7** 行为；下文「自定义 Map 版本栏」为**待实现**方案。

---

## 1. Map key 与预览图 key：用哪一个？

### 结论（当前实现）

**统一主键 = Studio 的地图编号 `mapNo`（`int`）**，即：

| 来源 | 字段 / API | 是否同一套数字 |
|------|------------|----------------|
| 左侧地图列表节点 | `MapList.AddNode(int _key, string _name)` 的 `_key` | ✅ |
| 预览格子 `ThumbnailItem.key` | `RegisterNode` 写入的 `_key` | ✅ |
| 当前已加载地图 | `Studio.sceneInfo.map` | ✅（截图/恢复默认时校验） |
| 自定义预览文件名 | `UserData/.../custom/{mapNo}.png` | ✅ |
| 官方原图缓存 | `UserData/.../original/{mapNo}.png` | ✅ |
| 收藏列表 | `favorites.json` 里的整数数组 | ✅ |

也就是说：**列表项、预览格、磁盘文件、收藏、当前场景地图，全部用同一套 `mapNo`。**

`key == -1` 表示列表里的「No / 无地图」占位，不参与截图、收藏、标题。

### 不要和「缩略图资源索引」搞混

加载**官方**缩略图贴图时，**不能**用 `mapNo` 去查 `MapInfo.Param.No`（1.4.5 已踩过坑：会串图）。

正确链路：

```
mapNo
  → Info.dicMapLoadInfo[mapNo].bundlePath
  → 规范化路径（去 _studio / studio/map → map/scene/）
  → MapInfo.Param.AssetBundleName 字典
  → Param.ThumbnailBundle + ThumbnailAsset
  → Utils.Bundle.LoadSprite(...)
```

| 用途 | 用什么当 key |
|------|----------------|
| 业务关联（文件、收藏、格子配对） | **`mapNo`（AddNode / sceneInfo.map）** |
| 官方 AB 缩略图资源 | **`bundlePath` → `AssetBundleName`**（由 `mapNo` 间接得到） |

两者一一对应关系是：

```
每个 mapNo  ⟺  至多一条 MapLoadInfo（含 bundlePath / 显示名）
每个可显示的官方预览  ⟺  一条 MapInfo.Param（按 AssetBundleName 索引）
```

没有 `MapInfo.Param` 的地图（大量 Mod）→ 无官方图 → 灰底 + 艺术字标题，仍可用同一 `mapNo` 截图保存。

### 磁盘布局（与 key 相关）

```
UserData/StudioMapThumbnail/{KK|KKS}/
  custom/{mapNo}.png      ← 用户截图（可「恢复默认」删除）
  original/{mapNo}.png    ← 首次成功加载官方图后的缓存（永不被截图覆盖）
  favorites.json          ← [mapNo, ...]
  .cachever / original/.cachever
```

---

## 2. 预览图上的标题文字：用的什么信息？

### 显示名 `displayName` 的取值顺序（KK）

**跨语言稳定**：优先 **`MapLoadInfo.fileName`**（如 `Pool` / `Gymnasium` / `PDHM023`），不跟游戏语言 / AutoTranslator 走。

不要用 `ListNode.text`（翻译器会改）。也不再优先用会本地化的 `MapName` / `name`（换语言后标题会变，收藏看起来像两套）。

| 字段 | 值 | 是否稳定 |
|------|-----|----------|
| `ListNode.text` | 会被翻译 | ❌ |
| `MapLoadInfo.name` | `プール` / `Pool` 随语言 | ❌ |
| **`MapLoadInfo.fileName`** | **`Pool`** | ✅ |
| `MapInfo.Param.MapName` | 常与官方烤字一致，但也可能随语言 AB | ⚠️ |

插件取值顺序：

1. **`MapLoadInfo.fileName`**
2. `MapLoadInfo.name` 去掉 `[Pack]` 前缀
3. 最后才是 `ListNode.text`（去前缀）

### 收藏跨语言

- 磁盘：`favorites.json` 仍只有一份（`UserData/StudioMapThumbnail/KK/`），**不按语言分文件**。
- 格式：`[{"n":23,"f":"Pool"},…]`（兼容旧 `[23,…]`）。
- 每次打开地图列表时，用 `f`（fileName）把失效的 `n` 重匹配到当前 `mapNo`。

### 官方预览烤字

官方缩略图 PNG 本身可能带日文/英文烤字（AB / 贴图翻译），那是资源内容，插件无法改成同一套字；灰底标题与收藏身份已改为跟 `fileName`。

### 截图与标题

- **有预览图**（官方 / custom / original）：**不叠** UI 标题。
- **灰底无图**：叠 `fileName` 标题。
- **截图替代预览图**：相机画面 + 标题烧进 PNG。

### 字体

优先 `YouYuan` / `Lolita` / `SourceHanSans*` 等 CJK，回落雅黑/Yu Gothic。不要用 Impact。

---

## 3. 待做：默认 Map 的「自定义版本」栏（类 git 分支）

### 需求理解

- 对**某一张默认地图**（某个 `mapNo`）做场景向修改后，另存为自定义版本：`v2`、`v3`…（类似分支，不是改官方 AB）
- UI：在 **Favorites 旁再开一栏**列出这些版本
- **可侧向折叠**：收起只留一条窄边/箭头；点击再向侧面展开

> 范围说明：当前插件只管理**预览图与收藏**，并不持久化 Studio 场景物体差异。  
> 「Map 自定义版本」若要做到真正可用，需要约定**场景数据怎么存、怎么加载**（见下）。预览栏可以先做，场景存读可第二阶段。

### 建议数据模型

主键仍用 **`mapNo`（基图）**，版本用字符串 id：

```
UserData/StudioMapThumbnail/{KK|KKS}/
  versions/
    {mapNo}/
      index.json          ← 版本清单
      v2/
        meta.json         ← 显示名、创建时间、备注、基于哪一版
        preview.png       ← 该版本预览（可截图）
        scene.png         ← 可选：同 preview
        scene.xml|dat     ← 可选第二阶段：Studio 场景片段 / 差分
      v3/
        ...
```

`index.json` 示例：

```json
{
  "baseMapNo": 100050419,
  "active": "v2",
  "items": [
    { "id": "v2", "title": "夜景向", "created": "2026-08-10T16:00:00" },
    { "id": "v3", "title": "清空道具", "created": "2026-08-11T12:00:00" }
  ]
}
```

语义：

- **base / default**：游戏原版该 `mapNo`（恢复默认预览仍走现有 `original` + 官方图）
- **vN**：用户在该基图上的分支；列表展示 `title`，磁盘键为 `id`
- **active**：当前选中要用的版本（加载场景时读这个）

### UI 布局（Favorites 旁 + 侧向折叠）

```
[ Map 列表 ][ 缩略图网格 ][ Favorites | Versions ]← 两栏可分别折叠
                                      ▐ 收起时只留竖条「★」「⎇」
```

行为草案：

| 交互 | 行为 |
|------|------|
| Versions 栏标题旁 `◀`/`▶` | 侧向折叠 / 展开（改 `RectTransform` 宽度 + 内容显隐） |
| Favorites 同样可折叠 | 与 Versions 独立状态，写入 `ui.json` |
| 版本行点击 | 选中该版本为 active；若已实现场景存读则加载该版本场景 |
| 「存为新版本」 | 基于当前场景 + 当前 `sceneInfo.map` 生成下一 `v{n}`，并截一张 preview |
| 「覆盖当前版本」 | 写回 active 的 preview / scene |
| 与 Favorites 关系 | 收藏仍按 **base `mapNo`**；版本栏按 base 过滤显示「当前图的分支」或「全局所有分支」二选一（建议：**当前已加载 mapNo 的版本** + 可选「全部」） |

折叠实现要点（Unity UI）：

- 外层 `RectTransform` 锚定在缩略图窗右侧
- 展开宽约 `200px`，折叠宽约 `22px`（只显示竖排图标按钮）
- 动画可用 `Mathf.Lerp` 宽度，或瞬时切换
- 状态：`UserData/.../ui-panels.json` → `{ "favoritesExpanded": true, "versionsExpanded": false }`

### 实现分期

| 阶段 | 交付 | 依赖 |
|------|------|------|
| **A. UI 壳** | Favorites 旁 Versions 栏 + 两侧向折叠 | 仅 UI |
| **B. 版本元数据 + 预览** | `versions/{mapNo}/…`、列表、存预览、切 active 预览 | 现有截图管线 |
| **C. 场景存读** | 保存/加载该版本的 Studio 场景差分或整图 | 需定存储格式（工作室 自带 scene、或自研差分）；工作量大 |

阶段 C 未完成前，Versions 栏只能当「该 map 的多套预览/备注分支」，**不能**真正还原场景改动——文档与 UI 上需标明。

### 与现有「自定义预览」的关系

| 概念 | 路径 | 含义 |
|------|------|------|
| 自定义预览（已有） | `custom/{mapNo}.png` | 该 map **默认槽**的一张替换预览 |
| 恢复默认（已有） | 删 custom，回 official/original | |
| 版本预览（拟） | `versions/{mapNo}/{id}/preview.png` | 某一分支的预览；可与 custom 独立 |

建议：**custom** 继续表示「主列表上看到的替换图」；**versions** 是分支仓库。从某版本「应用到主预览」时可复制 `preview.png` → `custom/{mapNo}.png`。

---

## 4. 相关代码索引

| 主题 | 位置 |
|------|------|
| AddNode → key | `KK_StudioMapThumbnail/Plugin.cs`（`MapList.AddNode`） |
| 格子 key / 显示名 | `ThumbnailWindowController.RebuildGrid` |
| 官方图按 path 查 | `KKMapThumbnailGame.TryApplyOfficialThumbnail` |
| 截图 / 恢复默认 | Map编辑栏 `OnMapEditCaptureClicked` / `OnMapEditResetClicked` |
| 标题叠加 | `ThumbnailTitleStyle` + `ThumbnailItem.showTitleOverlay` |
| 路径 | `PluginPaths` |

---

## 5. 变更记录（文档）

| 日期 | 说明 |
|------|------|
| 2026-08-10 | 初版：确认 mapNo 主键、标题来源；草案 Versions 侧栏 + 侧向折叠 |
| 2026-08-11 | 1.5.13 曾落地 Map编辑分支（tip+preview）；**1.5.16 已砍掉**，仅保留截图/恢复 |
