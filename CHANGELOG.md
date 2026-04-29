# URPreview 更新日志

## v1.0.0 (2026-04-29)

### 新功能
- **SVN 状态角标**：Project 窗口 UI Prefab 实时显示 SVN 状态
  - 远端有更新（蓝）/ 本地已修改（橙）/ 冲突（红）/ 已是最新（绿）/ 被锁定（黄）
  - 后台线程轮询 `svn status -u --xml`，不阻塞主线程
  - 刷新间隔可自定义（10~600 秒）
  - 锁定文件 hover 显示锁定者
- **设置面板**：`Tools/URVX/URPreview` 打开
  - 主页面：缩略图预览 / SVN 状态角标 ON/OFF 开关 + 角标图例
  - 设置页面：清除缓存 / 刷新 SVN / 刷新间隔滑条 / 打开缓存文件夹
  - 检查更新 / 语言设置（中英切换）/ 关于
  - Banana Dark 主题，菜单项 hover 变色 + tooltip
- **自定义角标图标**：5 个 SVN 状态 png 图标，替代代码生成的圆点
- **自定义 LOGO**：设置面板顶部显示 URPreview LOGO
- **国际化**：中文 / English 界面切换

### 性能优化
- 文件时间戳检查冷却 5 秒（同一 guid 不反复查磁盘）
- RepaintProjectWindow 限流 0.3 秒
- 每次 delayCall 渲染 1 个（降低单帧压力）
- 渲染队列上限 20，渲染 RT 上限 1024，AA 2x

### 技术细节
- `URPreview.cs`：缩略图渲染 + 缓存 + Inspector 高清预览
- `URPreviewSvn.cs`：SVN 后台轮询 + 角标绘制
- `URPreviewSettings.cs`：设置面板窗口
- 角标图标优先从外部路径 `File.ReadAllBytes` 加载（中文文件名兼容）

## v0.1.0 (2026-04-28)

### 新功能
- **Project 窗口缩略图替换**：UI Prefab 蓝色方块替换为实际 UI 渲染截图
- **按需生成**：只渲染当前可见的 Prefab
- **异步队列**：每次 delayCall 渲染，不卡主线程
- **磁盘缓存**：缩略图缓存到 `Library/URPreview/`
- **变更检测**：基于文件 lastWriteTime，Prefab 修改后自动重新生成
- **自适应比例渲染**：根据根节点 RectTransform sizeDelta 决定缩略图比例
- **高分辨率渲染管线**：ScreenSpaceCamera + 设计尺寸 RT + Blit 缩放
- **自定义 Prefab 角标**：左下角显示自定义图标
- **Inspector 高清预览**：选中 UI Prefab 时底部显示 1024px 高清渲染图

### 已知问题
- 部分 Prefab 缩略图为灰色（Sprite/SpriteAtlas 在 PreviewScene 中未加载）
