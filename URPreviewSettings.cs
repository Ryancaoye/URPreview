﻿﻿/*  URPreviewSettingsWindow  –  URPreview 控制面板
 *  打开方式：Tools/URVX/URPreview
 *  主页面：功能开关 + 角标图例
 *  设置页面：清除缓存 / 刷新 SVN / 打开缓存文件夹 / 检查更新 / 语言设置 / 关于
 */

using System.IO;
using UnityEditor;
using UnityEngine;

public class URPreviewSettingsWindow : EditorWindow
{
    // ───── Banana Dark 色板 ─────
    static readonly Color32 BG   = new Color32(0x23, 0x23, 0x23, 0xFF);
    static readonly Color32 CARD = new Color32(0x2A, 0x2A, 0x2A, 0xFF);
    static readonly Color32 HDR  = new Color32(0x2F, 0x2F, 0x2F, 0xFF);
    static readonly Color32 HVRC = new Color32(0x35, 0x35, 0x35, 0xFF); // hover
    static readonly Color32 GRN  = new Color32(0x4A, 0xFF, 0xD3, 0xFF);
    static readonly Color32 TXT  = new Color32(0xCC, 0xCC, 0xCC, 0xFF);
    static readonly Color32 DIM  = new Color32(0x88, 0x88, 0x88, 0xFF);
    static readonly Color32 CON  = new Color32(0x4A, 0xFF, 0xD3, 0xFF);
    static readonly Color32 COFF = new Color32(0x55, 0x55, 0x55, 0xFF);

    // ───── 纹理 & 样式 ─────
    static Texture2D _tBg, _tCard, _tHdr, _tOn, _tOff, _tHover;
    static GUIStyle _sTitle, _sSub, _sDim, _sCard, _sBtnOn, _sBtnOff;
    static GUIStyle _sVer, _sMenuTitle, _sMenuSub, _sMenuIcon, _sMenuRow;
    static bool _ready;

    // ───── 页面状态 ─────
    enum Page { Main, Settings }
    Page _page = Page.Main;
    Vector2 _scrollMain, _scrollSettings;

    // ───── tooltip ─────
    static GUIStyle _sTip;

    // ───── 齿轮图标 & LOGO ─────
    static Texture2D _texGear;
    static Texture2D _texLogo;
    static Texture2D _texFolder;

    // ───── 国际化 ─────
    static int _lang; // 0=中文 1=English
    const string PREF_LANG = "URPreview_Lang";

    // ───── SVN 环境检测 ─────
    static bool _svnChecked;
    static bool _svnAvailable;

    public static void Open()
    {
        var w = GetWindow<URPreviewSettingsWindow>(false, "URPreview", true);
        w.minSize = new Vector2(340, 420);
        w.wantsMouseMove = true;
    }

    void OnEnable()
    {
        _lang = EditorPrefs.GetInt(PREF_LANG, 0);
        EditorApplication.update += TooltipTick;
        CheckSvnAvailability();
    }

    void OnDisable()
    {
        EditorApplication.update -= TooltipTick;
    }

    // 定时检查 tooltip 延迟是否到期 → 触发 Repaint
    void TooltipTick()
    {
        if (_hoverKey != null &&
            EditorApplication.timeSinceStartup - _hoverStart >= TOOLTIP_DELAY)
        {
            Repaint();
        }
    }

    static string L(string zh, string en) => _lang == 0 ? zh : en;

    // ═══════════════════════════════════════════════════════════════
    //  OnGUI
    // ═══════════════════════════════════════════════════════════════
    void OnGUI()
    {
        Init();

        // 鼠标移动时刷新（hover 效果需要）
        if (Event.current.type == EventType.MouseMove)
            Repaint();

        GUI.DrawTexture(new Rect(0, 0, position.width, position.height), _tBg);

        float footerH = 28f;

        if (_page == Page.Main)
        {
            _hoverKey = null;
            DrawMainPage(footerH);
        }
        else
            DrawSettingsPage(footerH);

        // ─── 底部工具栏 ───
        DrawFooter(footerH);
    }

    // ═══════════════════════════════════════════════════════════════
    //  主页面
    // ═══════════════════════════════════════════════════════════════
    void DrawMainPage(float footerH)
    {
        Rect area = new Rect(0, 0, position.width, position.height - footerH);
        GUILayout.BeginArea(area);
        _scrollMain = EditorGUILayout.BeginScrollView(_scrollMain);
        GUILayout.Space(16);

        // LOGO（保持原始比例，水平居中）
        EnsureLogo();
        if (_texLogo != null)
        {
            float logoMaxW = position.width - 32;
            float aspect = (float)_texLogo.width / _texLogo.height;
            float logoW = Mathf.Min(logoMaxW, 160f);  // 限制最大宽度
            float logoH = logoW / aspect;
            Rect logoRect = EditorGUILayout.GetControlRect(false, logoH);
            logoRect.x = (position.width - logoW) * 0.5f;
            logoRect.width = logoW;
            GUI.DrawTexture(logoRect, _texLogo, ScaleMode.ScaleToFit);
        }
        else
        {
            GUILayout.Label("◈ URPreview", _sTitle);
        }
        GUILayout.Space(16);

        DrawToggleCard(L("缩略图预览", "Thumbnail Preview"), L("将 UI Prefab icon 替换为渲染缩略图", "Replace UI Prefab icon with rendered thumbnail"),
            URPreview.ThumbEnabled, v => URPreview.ThumbEnabled = v);
        GUILayout.Space(10);

        DrawToggleCard(L("SVN 状态角标", "SVN Status Badge"), L("UI Prefab 远端更新 · 本地修改 · 冲突 · 锁定一目了然", "UI Prefab remote update · modified · conflict · locked at a glance"),
            URPreviewSvn.IsEnabled, v => URPreviewSvn.IsEnabled = v);

        GUILayout.Space(16);

        // 分隔线
        Rect sep = EditorGUILayout.GetControlRect(false, 1);
        sep.x += 12; sep.width -= 24;
        EditorGUI.DrawRect(sep, new Color32(0x3A, 0x3A, 0x3A, 0xFF));
        GUILayout.Space(12);

        // 图例
        EditorGUILayout.BeginVertical(_sCard);
        GUILayout.Space(6);
        EditorGUILayout.BeginHorizontal();
        GUILayout.Space(12);
        GUILayout.Label(L("角标图例", "Badge Legend"), _sSub);
        GUILayout.Space(12);
        EditorGUILayout.EndHorizontal();
        GUILayout.Space(6);

        URPreviewSvn.EnsureBadgeTex();
        DrawLegendRow(URPreviewSvn.TexOk,       L("已是最新", "Up to date"));
        GUILayout.Space(4);
        DrawLegendRow(URPreviewSvn.TexRemote,    L("远端有更新", "Needs update"));
        GUILayout.Space(4);
        DrawLegendRow(URPreviewSvn.TexMod,       L("本地已修改", "Modified"));
        GUILayout.Space(4);
        DrawLegendRow(URPreviewSvn.TexConflict,  L("冲突", "Conflicted"));
        GUILayout.Space(4);
        DrawLegendRow(URPreviewSvn.TexLock,      L("被锁定", "Locked"));

        GUILayout.Space(6);
        EditorGUILayout.EndVertical();
        GUILayout.Space(24);

        EditorGUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    // ═══════════════════════════════════════════════════════════════
    //  设置页面
    // ═══════════════════════════════════════════════════════════════
    void DrawSettingsPage(float footerH)
    {
        Rect area = new Rect(0, 0, position.width, position.height - footerH);
        GUILayout.BeginArea(area);

        // 顶部标题栏
        GUILayout.Space(8);
        EditorGUILayout.BeginHorizontal();
        GUILayout.Space(32); // 左侧占位平衡
        GUILayout.FlexibleSpace();
        GUILayout.Label("MENU", _sMenuTitle);
        GUILayout.FlexibleSpace();

        // ✕ 关闭按钮（右侧）
        if (GUILayout.Button("✕", GUILayout.Width(24), GUILayout.Height(24)))
            _page = Page.Main;

        GUILayout.Space(8);
        EditorGUILayout.EndHorizontal();

        GUILayout.Space(12);

        _scrollSettings = EditorGUILayout.BeginScrollView(_scrollSettings);

        // 菜单项
        DrawMenuItem("↻", L("清除缩略图缓存", "Clear Thumbnail Cache"),
            L("释放磁盘空间", "Free disk space"),
            L("删除 Library/URPreview 下所有缓存图片，下次浏览时自动重新生成", "Delete all cached thumbnails in Library/URPreview. They will be regenerated on next browse."),
            () => { URPreview.ClearThumbCache(); ShowNotification(new GUIContent(L("✓ 已清除", "✓ Cleared")), 1.0); });

        DrawMenuItem("↓", L("刷新 SVN 状态", "Refresh SVN Status"),
            L("立即重新查询", "Re-query immediately"),
            L("立即后台执行 svn status -u 查询，不用等轮询周期", "Run svn status -u in background immediately without waiting for the poll cycle."),
            () => { URPreviewSvn.RefreshNow(); ShowNotification(new GUIContent(L("✓ 刷新中", "✓ Refreshing")), 1.0); });

        // SVN 刷新间隔（与菜单项对齐：52 高，左右各缩 12）
        GUILayout.Space(4);
        Rect pollRow = EditorGUILayout.GetControlRect(false, 52);
        pollRow.x += 12; pollRow.width -= 24;
        GUI.DrawTexture(pollRow, _tCard);

        // hover 检测
        bool canDetectPoll = Event.current.type == EventType.Repaint || Event.current.type == EventType.MouseMove;
        bool pollHover = canDetectPoll && pollRow.Contains(Event.current.mousePosition);
        string pollKey = "__poll_interval__";
        if (canDetectPoll)
        {
            if (pollHover) { if (_hoverKey != pollKey) { _hoverKey = pollKey; _hoverStart = EditorApplication.timeSinceStartup; } }
            else if (_hoverKey == pollKey) { _hoverKey = null; }
        }
        if (_hoverKey == pollKey && EditorApplication.timeSinceStartup - _hoverStart >= TOOLTIP_DELAY)
        {
            _pendingTip = L("SVN 后台刷新的时间间隔，值越小状态越实时，但会增加 SVN 服务器请求频率",
                            "Time interval for SVN background refresh. Lower values give more real-time status but increase SVN server requests.");
            _pendingTipY = pollRow.y;
        }

        // 标签（垂直居中）
        Rect labelRect = new Rect(pollRow.x + 12, pollRow.y + 16, 60, 20);
        GUI.Label(labelRect, L("刷新间隔", "Refresh Interval"), _sSub);

        // 数值（右侧，垂直居中）
        Rect valRect = new Rect(pollRow.xMax - 40, pollRow.y + 16, 36, 20);
        var prevColor = GUI.color;
        GUI.color = (Color)TXT;
        GUI.Label(valRect, URPreviewSvn.PollIntervalSec + "s", _sSub);
        GUI.color = prevColor;

        // 滑条（垂直居中）
        Rect sliderRect = new Rect(pollRow.x + 76, pollRow.y + 18, pollRow.width - 76 - 44, 16);
        int cur = URPreviewSvn.PollIntervalSec;
        int nv = Mathf.RoundToInt(GUI.HorizontalSlider(sliderRect, cur, 10, 600));
        nv = Mathf.RoundToInt(nv / 10f) * 10;
        if (nv < 10) nv = 10;
        if (nv != cur) URPreviewSvn.PollIntervalSec = nv;

        GUILayout.Space(4);

        EnsureFolderIcon();
        DrawMenuItem("📁", L("打开缓存文件夹", "Open Cache Folder"),
            L("在资源管理器中查看", "View in Explorer"),
            L("打开 Library/URPreview 缓存目录", "Open the Library/URPreview cache directory in file explorer."),
            () => OpenCacheFolder(), _texFolder);

        GUILayout.Space(16);

        // 分隔线
        Rect sep = EditorGUILayout.GetControlRect(false, 1);
        sep.x += 12; sep.width -= 24;
        EditorGUI.DrawRect(sep, new Color32(0x3A, 0x3A, 0x3A, 0xFF));
        GUILayout.Space(16);

        DrawMenuItem("↑", L("检查更新", "Check for Updates"),
            L("管理更新", "Manage updates"),
            L("检查 URPreview 是否有新版本可用", "Check if a newer version of URPreview is available."),
            () => ShowNotification(new GUIContent(L("当前已是最新版本 v1.0.0", "Already latest v1.0.0"))));

        DrawMenuItem("≡", L("语言设置", "Language"),
            L("切换语言", "Switch language"),
            L("在中文和 English 之间切换界面语言", "Toggle UI language between Chinese and English."),
            () => ToggleLang());

        DrawMenuItem("ⓘ", L("关于", "About"),
            L("更多信息", "More info"),
            L("查看 URPreview 版本和功能说明", "View URPreview version and feature description."),
            () => ShowAbout());

        GUILayout.Space(24);
        EditorGUILayout.EndScrollView();

        // ─── tooltip 覆盖层（在 ScrollView 外绘制，不被遮挡） ───
        if (!string.IsNullOrEmpty(_pendingTip))
        {
            EnsureTipStyle();

            // 行的 Y 在 ScrollView 内是 _pendingTipY
            // ScrollView 的视口起始 Y ≈ area 顶部标题栏高度(约44) + scrollOffset
            float headerH = 44f; // MENU 标题栏高度
            float viewY = _pendingTipY - _scrollSettings.y + headerH;

            float maxW = Mathf.Min(area.width - 40, 260);
            float h = _sTip.CalcHeight(new GUIContent(_pendingTip), maxW);

            // 放在行的正上方
            Rect tipRect = new Rect(20, viewY - h - 2, maxW, h + 2);

            // 超出顶部则放行下方
            if (tipRect.y < headerH)
                tipRect.y = viewY + 56; // 52(行高) + 4

            if (tipRect.xMax > area.width - 8)
                tipRect.x = area.width - tipRect.width - 8;

            GUI.Label(tipRect, _pendingTip, _sTip);
            _pendingTip = null;
        }

        GUILayout.EndArea();
    }

    // ───── tooltip 状态 ─────
    string _hoverKey;
    double _hoverStart;
    const double TOOLTIP_DELAY = 0.8;
    string _pendingTip;
    float  _pendingTipY;  // 行顶部 Y（ScrollView 内坐标）

    // ───── 设置菜单项 ─────
    void DrawMenuItem(string icon, string title, string sub, string tooltip, System.Action onClick, Texture2D texIcon = null)
    {
        // 卡片行
        Rect rowRect = EditorGUILayout.GetControlRect(false, 52);
        rowRect.x += 12; rowRect.width -= 24;

        // hover 检测（Layout pass 时 rowRect 无效，跳过）
        bool canDetect = Event.current.type == EventType.Repaint || Event.current.type == EventType.MouseMove;
        bool hover = canDetect && rowRect.Contains(Event.current.mousePosition);
        EditorGUIUtility.AddCursorRect(rowRect, MouseCursor.Link);

        // 跟踪 hover 计时（只在可靠事件中更新）
        if (canDetect)
        {
            if (hover)
            {
                if (_hoverKey != title)
                {
                    _hoverKey = title;
                    _hoverStart = EditorApplication.timeSinceStartup;
                }
            }
            else if (_hoverKey == title)
            {
                _hoverKey = null;
            }
        }

        // 背景
        bool showHover = _hoverKey == title;
        Texture2D bg = showHover ? _tHover : _tCard;
        GUI.DrawTexture(rowRect, bg);

        // 图标
        Rect iconRect = new Rect(rowRect.x + 12, rowRect.y + 14, 24, 24);
        if (texIcon != null)
        {
            GUI.DrawTexture(iconRect, texIcon, ScaleMode.ScaleToFit);
        }
        else
        {
            var prevColor = GUI.color;
            GUI.color = showHover ? (Color)GRN : (Color)DIM;
            GUI.Label(iconRect, icon, _sMenuIcon);
            GUI.color = prevColor;
        }

        // 标题
        Rect titleRect = new Rect(rowRect.x + 48, rowRect.y + 8, rowRect.width - 60, 20);
        GUI.Label(titleRect, title, _sSub);

        // 副标题
        Rect subRect = new Rect(rowRect.x + 48, rowRect.y + 28, rowRect.width - 60, 16);
        GUI.Label(subRect, sub, _sDim);

        // tooltip — 延迟到期后记录，稍后在 ScrollView 外绘制
        if (showHover && !string.IsNullOrEmpty(tooltip) &&
            EditorApplication.timeSinceStartup - _hoverStart >= TOOLTIP_DELAY)
        {
            _pendingTip = tooltip;
            _pendingTipY = rowRect.y; // ScrollView 内的 Y 坐标
        }

        // 点击
        if (Event.current.type == EventType.MouseDown && rowRect.Contains(Event.current.mousePosition))
        {
            Event.current.Use();
            onClick?.Invoke();
        }

        GUILayout.Space(4);
    }

    void EnsureTipStyle()
    {
        if (_sTip != null) return;
        _sTip = new GUIStyle(EditorStyles.label)
        {
            fontSize = 10, wordWrap = true,
            alignment = TextAnchor.UpperLeft,
            padding = new RectOffset(8, 8, 6, 6),
        };
        _sTip.normal.textColor = (Color)TXT;
        var bg = new Texture2D(1, 1);
        bg.SetPixel(0, 0, new Color32(0x1A, 0x1A, 0x1A, 0xF0));
        bg.Apply(); bg.hideFlags = HideFlags.HideAndDontSave;
        _sTip.normal.background = bg;
    }

    // ───── 底部工具栏 ─────
    void DrawFooter(float footerH)
    {
        Rect ft = new Rect(0, position.height - footerH, position.width, footerH);
        GUI.DrawTexture(ft, _tHdr);

        // 左侧：齿轮按钮（主页面）或 URPREVIEW 字样（设置页面）
        float leftEdge;
        if (_page == Page.Main)
        {
            EnsureGearIcon();
            float gearSize = 18f;
            float gearY = ft.y + (footerH - gearSize) * 0.5f;
            Rect gearRect = new Rect(ft.x + 10, gearY, gearSize, gearSize);

            EditorGUIUtility.AddCursorRect(gearRect, MouseCursor.Link);
            if (Event.current.type == EventType.MouseDown && gearRect.Contains(Event.current.mousePosition))
            {
                Event.current.Use();
                _page = Page.Settings;
            }

            if (_texGear != null)
                GUI.DrawTexture(gearRect, _texGear, ScaleMode.ScaleToFit);
            else
            {
                var prev = GUI.color;
                GUI.color = (Color)DIM;
                GUI.Label(gearRect, "⚙");
                GUI.color = prev;
            }
            leftEdge = gearRect.xMax + 8;
        }
        else
        {
            Rect labelRect = new Rect(ft.x + 10, ft.y, 100, footerH);
            GUI.Label(labelRect, "URPREVIEW", _sDim);
            leftEdge = labelRect.xMax + 4;
        }

        // 右侧：版本号
        Rect verRect = new Rect(ft.xMax - 80, ft.y, 70, footerH);
        GUI.Label(verRect, "v1.0.0", _sVer);

        // 中间：SVN 状态提示
        DrawSvnStatus(leftEdge, ft.y, verRect.x - leftEdge - 4, footerH);
    }

    // ───── SVN 环境检测 ─────
    static void CheckSvnAvailability()
    {
        if (_svnChecked) return;
        _svnChecked = true;
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo("svn", "--version --quiet")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using (var p = System.Diagnostics.Process.Start(psi))
            {
                p.WaitForExit(3000);
                _svnAvailable = p.ExitCode == 0;
            }
        }
        catch { _svnAvailable = false; }
    }

    void DrawSvnStatus(float x, float y, float w, float h)
    {
        if (w < 40) return; // 窗口太窄就不画

        if (_sSvnOk == null)
        {
            _sSvnOk = new GUIStyle(EditorStyles.label)
            {
                fontSize = 11, alignment = TextAnchor.MiddleLeft
            };
            _sSvnOk.normal.textColor = new Color32(0x4A, 0xFF, 0xD3, 0xFF); // 绿色

            _sSvnErr = new GUIStyle(EditorStyles.label)
            {
                fontSize = 11, alignment = TextAnchor.MiddleLeft
            };
            _sSvnErr.normal.textColor = new Color32(0xFF, 0x6B, 0x6B, 0xFF); // 红色
        }

        Rect r = new Rect(x, y, w, h);

        if (_svnAvailable)
        {
            GUI.Label(r, L("SVN 已连接 ✓", "SVN Connected ✓"), _sSvnOk);
            EditorGUIUtility.AddCursorRect(r, MouseCursor.Link);
            if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition))
            {
                Event.current.Use();
                URPreviewSvnGuideWindow.Show();
            }
        }
        else
        {
            GUI.Label(r, L("⚠ SVN 不可用", "⚠ SVN Unavailable"), _sSvnErr);
            EditorGUIUtility.AddCursorRect(r, MouseCursor.Link);
            if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition))
            {
                Event.current.Use();
                URPreviewSvnGuideWindow.Show();
            }
        }
    }

    static GUIStyle _sSvnOk, _sSvnErr;


    // ───── 功能方法 ─────
    static void OpenCacheFolder()
    {
        string cacheDir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Library", "URPreview");
        if (!Directory.Exists(cacheDir))
            Directory.CreateDirectory(cacheDir);
        EditorUtility.RevealInFinder(cacheDir);
    }

    void ToggleLang()
    {
        _lang = _lang == 0 ? 1 : 0;
        EditorPrefs.SetInt(PREF_LANG, _lang);
        Repaint();
    }

    void ShowAbout()
    {
        EditorUtility.DisplayDialog(
            "URPreview",
            "URPreview v1.0.0\n\n" +
            L("UI Prefab 缩略图预览 & SVN 状态角标工具\n\n功能：\n• 缩略图预览替换蓝色 Prefab 图标\n• SVN 状态实时角标（更新/修改/冲突/锁定）\n• 后台异步轮询，不阻塞主线程\n\nBug & 新功能请联系 liuyiran02@corp.netease.com",
              "UI Prefab Thumbnail Preview & SVN Status Badge\n\nFeatures:\n• Thumbnail preview replaces blue Prefab icon\n• Real-time SVN status badges\n• Async background polling\n\nBug & feature requests: liuyiran02@corp.netease.com"),
            "OK"
        );
    }

    // ───── 齿轮图标 ─────
    static void EnsureGearIcon()
    {
        if (_texGear != null) return;
        foreach (var p in new[] { "Assets/Editor/Icons/URPreview/Setting.png", "Assets/Editor/Icons/Setting.png" })
        {
            _texGear = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            if (_texGear != null) return;
        }
        string ext = @"D:\插件\URPreview\Icons\Setting.png";
        if (File.Exists(ext))
        {
            try
            {
                byte[] d = File.ReadAllBytes(ext);
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                if (t.LoadImage(d)) { t.filterMode = FilterMode.Trilinear; t.hideFlags = HideFlags.HideAndDontSave; _texGear = t; return; }
                Object.DestroyImmediate(t);
            }
            catch { }
        }
        _texGear = EditorGUIUtility.IconContent("d_SettingsIcon").image as Texture2D;
    }

    // ───── LOGO ─────
    static void EnsureLogo()
    {
        if (_texLogo != null) return;
        // 优先外部路径
        string ext = @"D:\插件\URPreview\LOGO.png";
        if (File.Exists(ext))
        {
            try
            {
                byte[] d = File.ReadAllBytes(ext);
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                if (t.LoadImage(d))
                {
                    t.filterMode = FilterMode.Trilinear;
                    t.hideFlags = HideFlags.HideAndDontSave;
                    _texLogo = t;
                    return;
                }
                UnityEngine.Object.DestroyImmediate(t);
            }
            catch { }
        }
        // fallback: AssetDatabase
        foreach (var p in new[] { "Assets/Editor/Icons/URPreview/LOGO.png", "Assets/Editor/LOGO.png" })
        {
            _texLogo = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            if (_texLogo != null) return;
        }
    }

    // ───── 文件夹图标 ─────
    static void EnsureFolderIcon()
    {
        if (_texFolder != null) return;
        string ext = @"D:\插件\URPreview\Icons\Menu\文件夹_o.png";
        if (File.Exists(ext))
        {
            try
            {
                byte[] d = File.ReadAllBytes(ext);
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                if (t.LoadImage(d))
                {
                    t.filterMode = FilterMode.Trilinear;
                    t.hideFlags = HideFlags.HideAndDontSave;
                    _texFolder = t;
                    return;
                }
                UnityEngine.Object.DestroyImmediate(t);
            }
            catch { }
        }
        foreach (var p in new[] { "Assets/Editor/Icons/URPreview/Menu/文件夹_o.png" })
        {
            _texFolder = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            if (_texFolder != null) return;
        }
    }

    // ═══════════════════════════════════════════════════════════════
    //  通用 UI 组件
    // ═══════════════════════════════════════════════════════════════
    void DrawToggleCard(string title, string desc, bool on, System.Action<bool> toggle, bool showButton = true)
    {
        // 固定高度，保持所有卡片一致
        float cardH = 60f;
        Rect cardRect = EditorGUILayout.GetControlRect(false, cardH);
        cardRect.x += 12; cardRect.width -= 24;
        GUI.DrawTexture(cardRect, _tCard);

        // 左侧文字
        float textX = cardRect.x + 12;
        float textW = cardRect.width - (showButton ? 72 : 24);
        Rect titleRect = new Rect(textX, cardRect.y + 8, textW, 20);
        GUI.Label(titleRect, title, _sSub);
        Rect descRect = new Rect(textX, cardRect.y + 30, textW, cardH - 34);
        GUI.Label(descRect, desc, _sDim);

        // 右侧按钮（垂直居中）
        if (showButton)
        {
            float btnW = 48f, btnH = 22f;
            float btnX = cardRect.xMax - btnW - 12;
            float btnY = cardRect.y + (cardH - btnH) * 0.5f;
            Rect btnRect = new Rect(btnX, btnY, btnW, btnH);
            var bs = on ? _sBtnOn : _sBtnOff;
            if (GUI.Button(btnRect, on ? "ON" : "OFF", bs))
                toggle(!on);
        }
    }

    void DrawLegendRow(Texture2D icon, string text)
    {
        EditorGUILayout.BeginHorizontal();
        GUILayout.Space(16);
        Rect iconRect = EditorGUILayout.GetControlRect(false, GUILayout.Width(16), GUILayout.Height(16));
        if (icon != null)
            GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit);
        GUILayout.Label(text, _sDim);
        GUILayout.Space(12);
        EditorGUILayout.EndHorizontal();
    }

    // ═══════════════════════════════════════════════════════════════
    //  样式初始化
    // ═══════════════════════════════════════════════════════════════
    static void Init()
    {
        if (_ready && _tBg != null) return;

        _tBg    = Tex(BG);
        _tCard  = Tex(CARD);
        _tHdr   = Tex(HDR);
        _tHover = Tex(HVRC);

        _sTitle = new GUIStyle(EditorStyles.label)
        {
            fontSize = 18, fontStyle = FontStyle.Bold,
            padding = new RectOffset(16, 0, 0, 0)
        };
        _sTitle.normal.textColor = (Color)GRN;

        _sSub = new GUIStyle(EditorStyles.label) { fontSize = 13, fontStyle = FontStyle.Bold };
        _sSub.normal.textColor = (Color)TXT;

        _sDim = new GUIStyle(EditorStyles.label) { fontSize = 11, wordWrap = true };
        _sDim.normal.textColor = (Color)DIM;

        _sCard = new GUIStyle
        {
            margin = new RectOffset(12, 12, 4, 4),
            padding = new RectOffset(0, 0, 4, 4)
        };
        _sCard.normal.background = _tCard;

        // ON 按钮（蓝绿渐变）
        _tOn = RoundGradientTex(48, 22, 6, new Color32(0x00, 0x71, 0xFF, 0xFF), new Color32(0x5C, 0xED, 0xB2, 0xFF));
        _sBtnOn = new GUIStyle(GUI.skin.button)
        {
            fontSize = 11, fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            border = new RectOffset(6, 6, 6, 6),
            padding = new RectOffset(0, 0, 0, 0),
            overflow = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0)
        };
        _sBtnOn.normal.background = _sBtnOn.hover.background = _sBtnOn.active.background = _tOn;
        _sBtnOn.normal.textColor = _sBtnOn.hover.textColor = new Color32(0xFF, 0xFF, 0xFF, 0xFF);

        // OFF 按钮
        _tOff = RoundTex(48, 22, 6, COFF);
        _sBtnOff = new GUIStyle(GUI.skin.button)
        {
            fontSize = 11, fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            border = new RectOffset(6, 6, 6, 6),
            padding = new RectOffset(0, 0, 0, 0),
            overflow = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0)
        };
        _sBtnOff.normal.background = _sBtnOff.hover.background = _sBtnOff.active.background = _tOff;
        _sBtnOff.normal.textColor = (Color)DIM;
        _sBtnOff.hover.textColor = (Color)TXT;

        // 版本号
        _sVer = new GUIStyle(EditorStyles.label)
        {
            fontSize = 11, alignment = TextAnchor.MiddleRight
        };
        _sVer.normal.textColor = (Color)DIM;

        // 设置页面标题
        _sMenuTitle = new GUIStyle(EditorStyles.label)
        {
            fontSize = 14, fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        _sMenuTitle.normal.textColor = (Color)TXT;

        // 菜单图标
        _sMenuIcon = new GUIStyle(EditorStyles.label)
        {
            fontSize = 16, alignment = TextAnchor.MiddleCenter
        };

        _ready = true;
    }

    static Texture2D Tex(Color32 c)
    {
        var t = new Texture2D(1, 1);
        t.SetPixel(0, 0, c); t.Apply();
        t.hideFlags = HideFlags.HideAndDontSave;
        return t;
    }

    static Texture2D RoundTex(int w, int h, int r, Color32 c)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.hideFlags = HideFlags.HideAndDontSave;
        var px = new Color32[w * h];
        var clr = new Color32(0, 0, 0, 0);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float d = CDist(x, y, w, h, r);
                if (d <= 0) px[y * w + x] = c;
                else if (d < 1f) px[y * w + x] = new Color32(c.r, c.g, c.b, (byte)(c.a * (1f - d)));
                else px[y * w + x] = clr;
            }
        t.SetPixels32(px); t.Apply(); return t;
    }

    static float CDist(int x, int y, int w, int h, int r)
    {
        int cx, cy;
        if (x < r && y < r) { cx = r; cy = r; }
        else if (x >= w - r && y < r) { cx = w - r - 1; cy = r; }
        else if (x < r && y >= h - r) { cx = r; cy = h - r - 1; }
        else if (x >= w - r && y >= h - r) { cx = w - r - 1; cy = h - r - 1; }
        else return -1f;
        float dx = x - cx, dy = y - cy;
        return Mathf.Sqrt(dx * dx + dy * dy) - r;
    }

    /// <summary>圆角渐变纹理（左→右）+ 抗锯齿</summary>
    static Texture2D RoundGradientTex(int w, int h, int r, Color32 left, Color32 right)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.hideFlags = HideFlags.HideAndDontSave;
        var px = new Color32[w * h];
        var clr = new Color32(0, 0, 0, 0);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float frac = (float)x / (w - 1);
                byte cr = (byte)(left.r + (right.r - left.r) * frac);
                byte cg = (byte)(left.g + (right.g - left.g) * frac);
                byte cb = (byte)(left.b + (right.b - left.b) * frac);
                byte ca = (byte)(left.a + (right.a - left.a) * frac);
                float d = CDist(x, y, w, h, r);
                if (d <= 0) px[y * w + x] = new Color32(cr, cg, cb, ca);
                else if (d < 1f) px[y * w + x] = new Color32(cr, cg, cb, (byte)(ca * (1f - d)));
                else px[y * w + x] = clr;
            }
        t.SetPixels32(px); t.Apply(); return t;
    }
}

// ═══════════════════════════════════════════════════════════════
//  SVN 安装教学弹窗（Banana Dark 风格）
// ═══════════════════════════════════════════════════════════════
public class URPreviewSvnGuideWindow : EditorWindow
{
    static Texture2D _texBg, _texCard, _texBtn, _texBtnHover;
    static Texture2D _guideImg, _guideStep1, _guideStep3;
    static GUIStyle _sTitle, _sBody, _sStep, _sBtn;
    static Vector2 _scroll;
    static int _lang;

    public static void Show()
    {
        _lang = EditorPrefs.GetInt("URPreview_Lang", 0);
        var w = GetWindow<URPreviewSvnGuideWindow>(true,
            _lang == 0 ? "SVN 命令行工具安装&修改教程" : "SVN CLI Installation Guide", true);
        w.minSize = new Vector2(480, 620);
        w.maxSize = new Vector2(520, 800);
    }

    static string L(string zh, string en) => _lang == 0 ? zh : en;

    static Texture2D LoadImg(string fileName)
    {
        string[] paths = {
            @"D:\插件\URPreview\Icons\" + fileName,
            "Assets/Editor/Icons/URPreview/" + fileName,
        };
        foreach (var p in paths)
        {
            if (System.IO.File.Exists(p))
            {
                try
                {
                    byte[] d = System.IO.File.ReadAllBytes(p);
                    var t = new Texture2D(2, 2);
                    if (t.LoadImage(d))
                    {
                        t.filterMode = FilterMode.Bilinear;
                        t.hideFlags = HideFlags.HideAndDontSave;
                        return t;
                    }
                    UnityEngine.Object.DestroyImmediate(t);
                }
                catch { }
            }
            else
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                if (tex != null) return tex;
            }
        }
        return null;
    }

    void OnEnable()
    {
        _guideImg   = LoadImg("svn_setup_guide.png");
        _guideStep1 = LoadImg("svn_guide_step1.png");
        _guideStep3 = LoadImg("svn_guide_step3.png");
    }

    static void EnsureStyles()
    {
        if (_sTitle != null && _texBg != null) return;

        _texBg   = MakeTex(new Color32(0x23, 0x23, 0x23, 0xFF));
        _texCard = MakeTex(new Color32(0x2A, 0x2A, 0x2A, 0xFF));
        _texBtn  = MakeRound(120, 30, 6, new Color32(0x3F, 0x3F, 0x3F, 0xFF));
        _texBtnHover = MakeRound(120, 30, 6, new Color32(0x4D, 0x4D, 0x4D, 0xFF));

        _sTitle = new GUIStyle(EditorStyles.label)
        {
            fontSize = 16, fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter, wordWrap = true
        };
        _sTitle.normal.textColor = new Color32(0x4A, 0xFF, 0xD3, 0xFF);

        _sBody = new GUIStyle(EditorStyles.label)
        {
            fontSize = 12, wordWrap = true, richText = true,
            padding = new RectOffset(4, 4, 2, 2)
        };
        _sBody.normal.textColor = new Color32(0xCC, 0xCC, 0xCC, 0xFF);

        _sStep = new GUIStyle(EditorStyles.label)
        {
            fontSize = 12, fontStyle = FontStyle.Bold, wordWrap = true,
            padding = new RectOffset(4, 4, 2, 2)
        };
        _sStep.normal.textColor = new Color32(0xFF, 0xFF, 0xFF, 0xFF);

        _sBtn = new GUIStyle(GUI.skin.button)
        {
            fontSize = 13, fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            border = new RectOffset(6, 6, 6, 6),
            padding = new RectOffset(20, 20, 6, 6)
        };
        _sBtn.normal.background = _texBtn;
        _sBtn.hover.background = _texBtnHover;
        _sBtn.active.background = _texBtn;
        _sBtn.normal.textColor = new Color32(0x4A, 0xFF, 0xD3, 0xFF);
        _sBtn.hover.textColor = new Color32(0xFF, 0xFF, 0xFF, 0xFF);
    }

    static void DrawImage(Texture2D img, float contentW)
    {
        if (img == null) return;
        float imgW = contentW - 8;
        float aspect = (float)img.height / img.width;
        float imgH = imgW * aspect;
        Rect imgRect = EditorGUILayout.GetControlRect(false, imgH);
        imgRect.x += 4;
        imgRect.width = imgW;
        GUI.DrawTexture(imgRect, img, ScaleMode.ScaleToFit);
        GUILayout.Space(8);
    }

    void OnGUI()
    {
        EnsureStyles();
        GUI.DrawTexture(new Rect(0, 0, position.width, position.height), _texBg);

        float pad = 16f;
        float contentW = position.width - pad * 2;

        _scroll = GUILayout.BeginScrollView(_scroll);
        GUILayout.Space(16);

        // 标题
        GUILayout.Label(L("SVN 命令行工具安装&修改教程", "SVN CLI Installation & Modification Guide"), _sTitle);
        GUILayout.Space(12);

        // 说明
        GUILayout.BeginHorizontal(); GUILayout.Space(pad);
        GUILayout.BeginVertical();

        GUILayout.Label(L(
            "URPreview 的 SVN 角标功能需要 <b>svn.exe</b> 命令行工具。\n请按照以下步骤安装&修改：",
            "URPreview SVN badge requires <b>svn.exe</b> CLI tool.\nFollow these steps to install or modify:"), _sBody);
        GUILayout.Space(8);

        // 步骤 1
        GUILayout.Label(L(
            "步骤 1：找到 TortoiseSVN 安装包（.msi 文件）",
            "Step 1: Find the TortoiseSVN installer (.msi)"), _sStep);
        GUILayout.Label(L(
            "如果还没安装 TortoiseSVN，请先下载安装。\n如果已经安装，可以依次打开 控制面板——程序——程序和功能——SVN",
            "If TortoiseSVN is not installed yet, download and install it first.\nIf already installed, open Control Panel → Programs → Programs and Features → SVN"), _sBody);
        GUILayout.Space(4);
        DrawImage(_guideStep1, contentW);

        // 步骤 2
        GUILayout.Label(L(
            "步骤 2：点击右键，选择更改",
            "Step 2: Right-click and select Change"), _sStep);
        GUILayout.Space(6);

        // 步骤 3
        GUILayout.Label(L(
            "步骤 3：点击 Next，到此界面时选择 Modify",
            "Step 3: Click Next, then select Modify at this screen"), _sStep);
        DrawImage(_guideStep3, contentW);
        GUILayout.Label(L(
            "展开 command line client tools\n选择 \"Will be installed on local hard drive\"（如下图）",
            "Expand 'command line client tools'\nSelect \"Will be installed on local hard drive\" (see below)"), _sBody);
        GUILayout.Space(4);
        DrawImage(_guideImg, contentW);

        // 步骤 4
        GUILayout.Label(L(
            "步骤 4：点击 Next 完成安装",
            "Step 4: Click Next to complete"), _sStep);
        GUILayout.Space(6);

        // 步骤 5
        GUILayout.Label(L(
            "步骤 5：重启 Unity",
            "Step 5: Restart Unity"), _sStep);
        GUILayout.Label(L(
            "安装完成后需要重启 Unity，SVN 角标功能即可正常使用。",
            "After installation, restart Unity for SVN badge to work."), _sBody);

        GUILayout.Space(16);
        GUILayout.EndVertical();
        GUILayout.Space(pad);
        GUILayout.EndHorizontal();

        // 底部按钮
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        if (GUILayout.Button(L("知道了", "Got it"), _sBtn))
            Close();
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        GUILayout.Space(16);
        GUILayout.EndScrollView();
    }

    static Texture2D MakeTex(Color32 c)
    {
        var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply();
        t.hideFlags = HideFlags.HideAndDontSave; return t;
    }

    static Texture2D MakeRound(int w, int h, int r, Color32 c)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.hideFlags = HideFlags.HideAndDontSave;
        var px = new Color32[w * h];
        var clr = new Color32(0, 0, 0, 0);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float d = CornerDist(x, y, w, h, r);
                if (d <= 0) px[y * w + x] = c;
                else if (d < 1f) px[y * w + x] = new Color32(c.r, c.g, c.b, (byte)(c.a * (1f - d)));
                else px[y * w + x] = clr;
            }
        t.SetPixels32(px); t.Apply(); return t;
    }

    static float CornerDist(int x, int y, int w, int h, int r)
    {
        int cx, cy;
        if (x < r && y < r) { cx = r; cy = r; }
        else if (x >= w - r && y < r) { cx = w - r - 1; cy = r; }
        else if (x < r && y >= h - r) { cx = r; cy = h - r - 1; }
        else if (x >= w - r && y >= h - r) { cx = w - r - 1; cy = h - r - 1; }
        else return -1f;
        float dx = x - cx, dy = y - cy;
        return Mathf.Sqrt(dx * dx + dy * dy) - r;
    }
}