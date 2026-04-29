# URPreview

Unity Editor 工具 —— **UI Prefab 缩略图预览 & SVN 状态角标**

将 Project 窗口中 UI Prefab 的蓝色方块替换为实际渲染的缩略图，同时实时显示 SVN 状态角标，让你一眼看出哪些文件有变动。

![URPreview](Icons/LOGO_VD-7_wordmark_white.png)

---

## ✨ 功能一览

### 📷 缩略图预览
- Project 窗口中 UI Prefab 自动显示渲染缩略图，告别蓝色方块
- 按需生成：只渲染当前可见的 Prefab，不一次性生成全部
- 磁盘缓存：缩略图缓存到 `Library/URPreview/`，下次打开直接读取
- 变更检测：Prefab 修改后自动重新生成缩略图
- Inspector 高清预览：选中 UI Prefab 时底部显示 1024px 高清渲染图

### 🔖 SVN 状态角标
- 实时显示 UI Prefab 的 SVN 状态：
  - 🟢 已是最新
  - 🔵 远端有更新
  - 🟠 本地已修改
  - 🔴 冲突
  - 🟡 被锁定（hover 显示锁定者）
- 后台线程轮询 `svn status -u --xml`，不阻塞主线程
- 刷新间隔可自定义（10~600 秒）

### ⚙️ 设置面板
- 菜单：`Tools/URVX/URPreview` 打开
- 缩略图预览 / SVN 状态角标独立 ON/OFF 开关
- 清除缩略图缓存 / 刷新 SVN 状态 / 打开缓存文件夹
- 刷新间隔滑条
- 中文 / English 界面切换

---

## 📦 安装

### 方法一：直接复制（推荐）

1. 将以下文件复制到 Unity 项目的 `Assets/Editor/` 目录：
   - `URPreview.cs`
   - `URPreviewSettings.cs`
   - `URPreviewSvn.cs`

2. 将 `Icons/` 文件夹复制到 `Assets/Editor/Icons/URPreview/`：
   ```
   Assets/Editor/Icons/URPreview/
   ├── Icon_1.png          # Prefab 角标
   ├── Setting.png         # 齿轮图标
   ├── LOGO.png            # 设置面板 LOGO
   └── Menu/               # SVN 状态角标图标
       ├── 已是最新.png
       ├── 远端有更新.png
       ├── 本地已经修改.png
       ├── 冲突.png
       ├── 被锁定.png
       └── 文件夹_o.png
   ```

3. 将 `LOGO.png` 复制到 `Assets/Editor/Icons/URPreview/LOGO.png`

4. Unity 自动编译后即可使用

### 方法二：Git Clone

```bash
git clone https://github.com/Ryancaoye/URPreview.git
```

然后按方法一复制文件到 Unity 项目。

---

## 🚀 使用方法

### 基本使用

安装完成后 URPreview 自动启用，无需额外操作：

1. 打开 Project 窗口，切换到**大图标视图**（图标尺寸 ≥ 32px）
2. 浏览包含 UI Prefab 的文件夹，缩略图会自动生成
3. SVN 状态角标在首次轮询完成后自动显示

### 设置面板

菜单 → `Tools/URVX/URPreview` 打开设置面板：

- **缩略图预览 ON/OFF**：开启或关闭缩略图替换功能
- **SVN 状态角标 ON/OFF**：开启或关闭 SVN 状态显示
- 点击底部 ⚙️ 齿轮进入设置页面

### 设置页面功能

| 功能 | 说明 |
|------|------|
| 清除缩略图缓存 | 删除 `Library/URPreview/` 下所有缓存，下次浏览时重新生成 |
| 刷新 SVN 状态 | 立即后台执行 `svn status -u` 查询，不用等轮询周期 |
| 刷新间隔 | 拖动滑条调整 SVN 后台轮询间隔（10~600 秒） |
| 打开缓存文件夹 | 在资源管理器中打开 `Library/URPreview/` 目录 |
| 语言设置 | 切换中文 / English 界面 |

### Inspector 预览

在 Project 窗口选中任意 UI Prefab，Inspector 底部会自动显示 **1024px 高清渲染预览图**，支持：
- 实时渲染，不走缓存
- 显示设计尺寸信息（如 `1920 × 1080`）

---

## 📋 系统要求

- **Unity**：2022.3+（推荐 2022.3.20f1）
- **SVN**：需安装 SVN 命令行工具（角标功能依赖 `svn` 命令）
- **操作系统**：Windows

---

## 📁 文件结构

```
URPreview/
├── URPreview.cs            # 主逻辑：缩略图渲染 + 缓存 + Inspector 预览
├── URPreviewSvn.cs         # SVN 状态角标：后台轮询 + 角标绘制
├── URPreviewSettings.cs    # 设置面板窗口
├── LOGO.png                # 设置面板 LOGO
├── LOGO.psd                # LOGO 源文件
├── CHANGELOG.md            # 更新日志
├── README.md               # 本文件
└── Icons/
    ├── Icon_1.png           # Prefab 角标
    ├── Setting.png          # 齿轮图标
    └── Menu/
        ├── 已是最新.png      # SVN 状态：绿色
        ├── 远端有更新.png    # SVN 状态：蓝色
        ├── 本地已经修改.png  # SVN 状态：橙色
        ├── 冲突.png          # SVN 状态：红色
        ├── 被锁定.png        # SVN 状态：黄色
        ├── 文件夹_o.png      # 文件夹图标
        └── icons.psd         # 图标源文件
```

---

## ⚠️ 已知问题

- 部分 Prefab 缩略图为灰色（Sprite/SpriteAtlas 在 PreviewScene 中未加载）
- 暂不支持粒子特效、Spine 动画的预览
- 图标尺寸小于 32px 时（列表视图）不显示缩略图和角标

---

## 🔧 配置说明

URPreview 使用 `EditorPrefs` 持久化设置，key 列表：

| Key | 类型 | 默认值 | 说明 |
|-----|------|--------|------|
| `URPreview_Enabled` | bool | true | 总开关 |
| `URPreview_Thumb` | bool | true | 缩略图预览开关 |
| `URPreview_SvnStatus` | bool | true | SVN 状态角标开关 |
| `URPreview_SvnPollSec` | float | 60 | SVN 刷新间隔（秒） |
| `URPreview_Lang` | int | 0 | 语言（0=中文, 1=English） |

---

## 📝 更新日志

详见 [CHANGELOG.md](CHANGELOG.md)

---

## 📧 联系

Bug & 新功能请联系 **liuyiran02@corp.netease.com**
