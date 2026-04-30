/*  URPreview v1.0.0  鈥? UI Prefab Preview & SVN Status for Project Window
 *  Unity 2022.3+  |  Editor-only
 *  Menu: Tools/URVX/URPreview
 *  鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€
 *  鍔熻兘涓€锛氬皢 UI Prefab 钃濊壊鏂瑰潡鏇挎崲涓哄疄闄?UI 娓叉煋缂╃暐鍥? *  鍔熻兘浜岋細SVN 鐘舵€佽鏍囷紙杩滅鏇存柊 / 鏈湴淇敼 / 鍐茬獊 / 閿佸畾锛夆啋 URPreviewSvn.cs
 *  璁剧疆闈㈡澘锛歍ools/URVX/URPreview Settings 鈫?URPreviewSettings.cs
 */

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class URPreview
{
    // 鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€ 甯搁噺 鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€
    const string MENU_PATH      = "Tools/URVX/URPreview";
    const string PREF_KEY       = "URPreview_Enabled";
    const string PREF_THUMB     = "URPreview_Thumb";
    const string CACHE_DIR      = "Library/URPreview";
    const int    THUMB_MAX      = 256;  // 缂╃暐鍥炬渶闀胯竟鍍忕礌涓婇檺
    const int    REF_W          = 1920;
    const int    REF_H          = 1080;
    const int    BATCH_PER_TICK = 1;   // 姣忔 delayCall 娓叉煋鍑犱釜锛堥檷浣庡崟甯у帇鍔涳級
    const float  ICON_MIN_SIZE  = 32f; // Project 绐楀彛鍥炬爣灏忎簬姝ゅ昂瀵告椂涓嶈鐩?
    const double REPAINT_CD     = 0.3; // RepaintProjectWindow 鍐峰嵈绉掓暟锛堥槻杩炵画 repaint 椋庢毚锛
    const double FILE_CHECK_CD  = 5.0; // 鏂囦欢鏃堕棿鎴虫鏌ュ喎鍗寸鏁帮紙鍚屼竴 guid 涓嶅弽澶嶆煡纾佺洏锛?
    // 鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€ 鐘舵€?鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€
    static bool  _enabled;
    static bool  _thumbEnabled;
    static readonly Dictionary<string, Texture2D> _cache = new Dictionary<string, Texture2D>();        // guid 鈫?texture
    static readonly Dictionary<string, long>      _cacheTime = new Dictionary<string, long>();          // guid 鈫?cachedFileTime
    static readonly HashSet<string>               _pendingQueue = new HashSet<string>();                // 寰呮覆鏌?guid
    static readonly HashSet<string>               _rendering = new HashSet<string>();                   // 正在渲染（防重入）    // 姝ｅ湪娓叉煋锛堥槻閲嶅叆锛?
static readonly HashSet<string>               _notUI = new HashSet<string>();                       // 闈?UI Prefab锛岃烦杩
    static readonly Dictionary<string, double>    _lastFileCheck = new Dictionary<string, double>();    // guid 鈫?涓婃妫€鏌ユ枃浠舵椂闂存埑鐨?EditorTime
    static bool _tickScheduled;
    static double _lastRepaintTime;
    static Texture2D _texBg;    // 鐢ㄤ簬鐩栦綇鍘熷鍥炬爣鐨勮儗鏅汗鐞
    static Texture2D _texBadge; // Prefab 瑙掓爣绾圭悊

    // 鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€ 鍒濆鍖?鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€
    static URPreview()
    {
        _enabled = EditorPrefs.GetBool(PREF_KEY, true);
        _thumbEnabled = EditorPrefs.GetBool(PREF_THUMB, true);
        if (_enabled) Hook();
    }

    [MenuItem(MENU_PATH)]
    static void OpenWindow()
    {
        URPreviewSettingsWindow.Open();
    }

    static void Hook()
    {
        EditorApplication.projectWindowItemOnGUI -= OnProjectItemGUI;
        EditorApplication.projectWindowItemOnGUI += OnProjectItemGUI;
    }

    static void Unhook()
    {
        EditorApplication.projectWindowItemOnGUI -= OnProjectItemGUI;
    }

    // 鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€ 娓呴櫎缂撳瓨锛堜緵璁剧疆闈㈡澘璋冪敤锛?鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€
    public static void ClearThumbCache()
    {
        _cache.Clear();
        _cacheTime.Clear();
        _pendingQueue.Clear();
        _notUI.Clear();
        _lastFileCheck.Clear();
        if (Directory.Exists(CACHE_DIR))
        {
            Directory.Delete(CACHE_DIR, true);
        }
        Debug.Log("[URPreview] 缂╃暐鍥剧紦瀛樺凡娓呴櫎");
        EditorApplication.RepaintProjectWindow();
    }

    // 鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€ 寮€鍏虫帶鍒讹紙渚涜缃潰鏉胯皟鐢級 鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€
    public static bool IsEnabled
    {
        get => _enabled;
        set
        {
            _enabled = value;
            EditorPrefs.SetBool(PREF_KEY, value);
            if (value) Hook(); else Unhook();
            EditorApplication.RepaintProjectWindow();
        }
    }

    public static bool ThumbEnabled
    {
        get => _thumbEnabled;
        set
        {
            _thumbEnabled = value;
            EditorPrefs.SetBool(PREF_THUMB, value);
            EditorApplication.RepaintProjectWindow();
        }
    }

    // 鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€ Project 绐楀彛缁樺埗鍥炶皟 鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€
    static void OnProjectItemGUI(string guid, Rect selectionRect)
    {
        if (!_enabled) return;

        // 鍙鐞?icon 瑙嗗浘锛坮ect 瓒冲澶ф椂鎵嶆槸 icon锛
        if (selectionRect.height < ICON_MIN_SIZE) return;

        // 蹇€熸鏌ワ細鏄惁涓?.prefab
        string path = AssetDatabase.GUIDToAssetPath(guid);
        if (string.IsNullOrEmpty(path) || !path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            return;

        Rect iconAreaRect = GetIconAreaRect(selectionRect);

        // 鈹€鈹€鈹€ 鍔熻兘涓€锛氱缉鐣ュ浘棰勮 鈹€鈹€鈹€
        if (_thumbEnabled)
        {
            Texture2D thumb = GetCachedThumb(guid, path);

            if (thumb != null)
            {
                EnsureBgTex();
                GUI.DrawTexture(iconAreaRect, _texBg);
                GUI.DrawTexture(iconAreaRect, thumb, ScaleMode.ScaleToFit);
                DrawBadge(iconAreaRect);
            }
            else if (!_pendingQueue.Contains(guid) && !_rendering.Contains(guid) && !_notUI.Contains(guid))
            {
                if (_pendingQueue.Count < 20)
                {
                    _pendingQueue.Add(guid);
                    ScheduleTick();
                }
            }
        }

        // 鈹€鈹€鈹€ 鍔熻兘浜岋細SVN 鐘舵€佽鏍?鈹€鈹€鈹€
        URPreviewSvn.DrawOverlay(path, iconAreaRect);
    }

    /// <summary>
    /// 纭繚鑳屾櫙閬尅绾圭悊瀛樺湪锛堝尮閰?Project 绐楀彛鑳屾櫙鑹诧級
    /// </summary>
    static void EnsureBgTex()
    {
        if (_texBg != null) return;
        _texBg = new Texture2D(1, 1);
        // Unity 娣辫壊涓婚鐨?Project 绐楀彛鑳屾櫙鑹?鈮?#303030
        _texBg.SetPixel(0, 0, new Color32(0x30, 0x30, 0x30, 0xFF));
        _texBg.Apply();
        _texBg.hideFlags = HideFlags.HideAndDontSave;
    }

    /// <summary>
    /// 鍦ㄥ浘鏍囧尯鍩熷乏涓嬭缁樺埗 Prefab 瑙掓爣
    /// </summary>
    static void DrawBadge(Rect iconAreaRect)
    {
        EnsureBadge();
        if (_texBadge == null) return;

        // 瑙掓爣瀹藉害 = 鍥炬爣鍖哄煙鐨?30%锛岄檺鍒跺湪 20~48px
        float badgeW = Mathf.Clamp(iconAreaRect.width * 0.30f, 20f, 48f);
        // 鎸夊浘鐗囧師濮嬫瘮渚嬭绠楅珮搴
        float aspect = (float)_texBadge.width / _texBadge.height;
        float badgeH = badgeW / aspect;
        float margin = Mathf.Max(2f, iconAreaRect.width * 0.03f);

        Rect badgeRect = new Rect(
            iconAreaRect.x + margin,
            iconAreaRect.yMax - badgeH - margin,
            badgeW,
            badgeH
        );

        // 鐢昏嚜瀹氫箟瑙掓爣鍥炬爣
        GUI.DrawTexture(badgeRect, _texBadge, ScaleMode.ScaleToFit);
    }

    /// <summary>
    /// 纭繚瑙掓爣璧勬簮瀛樺湪锛堜紭鍏堝姞杞借嚜瀹氫箟鍥炬爣锛
    /// </summary>
    static void EnsureBadge()
    {
        if (_texBadge != null) return;

        // 浼樺厛浠?Icons 鏂囦欢澶瑰姞杞借嚜瀹氫箟瑙掓爣
        _texBadge = LoadBadgeIcon("Icon_1.png");

        // fallback: 鐢熸垚榛樿钃濊壊 P 瑙掓爣
        if (_texBadge == null)
        {
            _texBadge = MakeRoundedTex(32, 32, 6, new Color32(0x3B, 0x82, 0xF6, 0xE0));
        }
    }

    /// <summary>
    /// 浠庢彃浠?Icons 鏂囦欢澶规垨 Assets/Editor/Icons 鍔犺浇瑙掓爣鍥剧墖
    /// </summary>
    static Texture2D LoadBadgeIcon(string fileName)
    {
        // 鍊欓€夎矾寰勶細Assets/Editor/Icons/ 鍜屽閮ㄦ彃浠剁洰褰
        string[] candidates = new string[]
        {
            "Assets/Editor/Icons/URPreview/" + fileName,
            "Assets/Editor/Icons/" + fileName,
        };

        foreach (var p in candidates)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            if (tex != null) return tex;
        }

        // 浠庡閮ㄨ矾寰勭洿鎺ュ姞杞斤紙涓嶈蛋 AssetDatabase锛
        string externalPath = @"D:\鎻掍欢\URPreview\Icons\" + fileName;
        if (File.Exists(externalPath))
        {
            try
            {
                byte[] data = File.ReadAllBytes(externalPath);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true); // mipmap=true 缂╁皬鏇存竻鏅
                if (tex.LoadImage(data))
                {
                    tex.filterMode = FilterMode.Trilinear; // 缂╁皬鏃朵笁绾挎€ц繃婊わ紝鏇存竻鏅
                    tex.hideFlags = HideFlags.HideAndDontSave;
                    return tex;
                }
                UnityEngine.Object.DestroyImmediate(tex);
            }
            catch { }
        }

        return null;
    }

    /// <summary>
    /// 鐢熸垚鍦嗚绾圭悊锛堝甫鎶楅敮榻匡級
    /// </summary>
    static Texture2D MakeRoundedTex(int w, int h, int radius, Color32 color)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.hideFlags = HideFlags.HideAndDontSave;
        var pixels = new Color32[w * h];
        Color32 clear = new Color32(0, 0, 0, 0);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dist = CornerDist(x, y, w, h, radius);
                if (dist <= 0)
                    pixels[y * w + x] = color;
                else if (dist < 1f)
                {
                    byte a = (byte)(color.a * (1f - dist));
                    pixels[y * w + x] = new Color32(color.r, color.g, color.b, a);
                }
                else
                    pixels[y * w + x] = clear;
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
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

    /// <summary>
    /// 鑾峰彇鍥炬爣鍖哄煙锛堟鏂瑰舰锛屽幓鎺夊簳閮ㄦ枃浠跺悕锛夌敤浜庤儗鏅伄鎸
    /// </summary>
    static Rect GetIconAreaRect(Rect selectionRect)
    {
        float labelH = 16f;
        float iconSize = Mathf.Min(selectionRect.width, selectionRect.height - labelH);
        if (iconSize < ICON_MIN_SIZE) iconSize = selectionRect.width;
        return new Rect(selectionRect.x, selectionRect.y, selectionRect.width, iconSize);
    }

    // 鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€ 缂撳瓨绠＄悊 鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€
    static Texture2D GetCachedThumb(string guid, string path)
    {
        double now = EditorApplication.timeSinceStartup;

        // 鈹€鈹€ 蹇€熻矾寰勶細鍐呭瓨缂撳瓨鍛戒腑 + 鏂囦欢鏃堕棿鎴虫鏌ュ喎鍗存湡鍐?鈫?鐩存帴杩斿洖 鈹€鈹€
        if (_cache.TryGetValue(guid, out var tex) && tex != null)
        {
            if (_lastFileCheck.TryGetValue(guid, out double lastChk) && (now - lastChk) < FILE_CHECK_CD)
                return tex;

            // 鍐峰嵈鍒版湡锛岄噸鏂版牎楠屾枃浠舵椂闂
            long fileTime = GetFileTime(path);
            _lastFileCheck[guid] = now;
            if (_cacheTime.TryGetValue(guid, out var ct) && ct == fileTime)
                return tex;

            // 鏂囦欢鍙樹簡 鈫?娓呴櫎鍐呭瓨缂撳瓨锛岃蛋閲嶆柊娓叉煋
            _cache.Remove(guid);
            _cacheTime.Remove(guid);
            return null;
        }

        // 鈹€鈹€ 鍐呭瓨鏃犵紦瀛橈細灏濊瘯浠庣鐩樺姞杞?鈹€鈹€
        long ft = GetFileTime(path);
        _lastFileCheck[guid] = now;

        string cachePath = GetCachePath(guid);
        string metaPath = cachePath + ".meta.txt";

        if (File.Exists(cachePath) && File.Exists(metaPath))
        {
            string storedTime = File.ReadAllText(metaPath).Trim();
            if (long.TryParse(storedTime, out long st) && st == ft)
            {
                tex = LoadPNG(cachePath);
                if (tex != null)
                {
                    _cache[guid] = tex;
                    _cacheTime[guid] = ft;
                    return tex;
                }
            }
            TryDelete(cachePath);
            TryDelete(metaPath);
        }

        _cache.Remove(guid);
        _cacheTime.Remove(guid);
        return null;
    }

    static string GetCachePath(string guid) => Path.Combine(CACHE_DIR, guid + ".png");

    static long GetFileTime(string path)
    {
        try { return File.GetLastWriteTimeUtc(path).Ticks; }
        catch { return 0; }
    }

    static Texture2D LoadPNG(string filePath)
    {
        try
        {
            byte[] data = File.ReadAllBytes(filePath);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (tex.LoadImage(data))
            {
                tex.hideFlags = HideFlags.HideAndDontSave;
                return tex;
            }
            UnityEngine.Object.DestroyImmediate(tex);
        }
        catch { }
        return null;
    }

    static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }

    // 鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€ 寮傛娓叉煋闃熷垪 鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€
    static void ScheduleTick()
    {
        if (_tickScheduled) return;
        _tickScheduled = true;
        EditorApplication.delayCall += RenderTick;
    }

    static void RenderTick()
    {
        _tickScheduled = false;
        if (!_enabled || !_thumbEnabled || _pendingQueue.Count == 0) return;

        int count = 0;
        var toProcess = new List<string>(_pendingQueue);

        foreach (string guid in toProcess)
        {
            if (count >= BATCH_PER_TICK) break;

            _pendingQueue.Remove(guid);
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path)) continue;

            // 妫€鏌ユ槸鍚︿负 UI Prefab
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;
            if (!IsUIPrefab(prefab)) { _notUI.Add(guid); continue; }

            _rendering.Add(guid);
            try
            {
                RenderPrefabThumb(guid, path, prefab);
                count++;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[URPreview] 娓叉煋澶辫触: {path}\n{e.Message}");
            }
            finally
            {
                _rendering.Remove(guid);
            }
        }

        // 杩樻湁鍓╀綑 鈫?缁х画鎺
        if (_pendingQueue.Count > 0)
            ScheduleTick();

        // 闄愭祦鍒锋柊锛氬喎鍗存湡鍐呬笉閲嶅 Repaint
        if (count > 0)
        {
            double now = EditorApplication.timeSinceStartup;
            if (now - _lastRepaintTime >= REPAINT_CD)
            {
                _lastRepaintTime = now;
                EditorApplication.RepaintProjectWindow();
            }
            else
            {
                // 鍐峰嵈鏈熷唴锛屽欢杩熶竴娆?Repaint
                EditorApplication.delayCall += () =>
                {
                    double t = EditorApplication.timeSinceStartup;
                    if (t - _lastRepaintTime >= REPAINT_CD)
                    {
                        _lastRepaintTime = t;
                        EditorApplication.RepaintProjectWindow();
                    }
                };
            }
        }
    }

    /// <summary>
    /// 鍒ゆ柇鏄惁涓?UI Prefab锛堟牴鑺傜偣鎴栧瓙鑺傜偣鏈?RectTransform锛
    /// </summary>
    static bool IsUIPrefab(GameObject prefab)
    {
        return prefab.GetComponent<RectTransform>() != null
            || prefab.GetComponentInChildren<RectTransform>(true) != null;
    }

    /// <summary>
    /// 鍒ゆ柇 RectTransform 鏄惁涓哄洓瑙掓媺浼革紙stretch-stretch锛
    /// anchors: min=(0,0) max=(1,1) 璇存槑鏄叏灞忛€傞厤
    /// </summary>
    static bool IsStretchAnchors(RectTransform rt)
    {
        return rt.anchorMin.x < 0.01f && rt.anchorMin.y < 0.01f
            && rt.anchorMax.x > 0.99f && rt.anchorMax.y > 0.99f;
    }

    // 鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€ 绂诲睆娓叉煋 鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€
    static void RenderPrefabThumb(string guid, string assetPath, GameObject prefab)
    {
        var previewScene = EditorSceneManager.NewPreviewScene();

        try
        {
            // 鈹€鈹€鈹€ 1. 璇诲彇鏍硅妭鐐?RectTransform 灏哄 鈹€鈹€鈹€
            var rootRT = prefab.GetComponent<RectTransform>();
            float designW, designH;
            bool isStretch = rootRT != null && IsStretchAnchors(rootRT);
            bool hasSuspiciousDim = false;

            if (rootRT != null && !isStretch)
            {
                designW = Mathf.Abs(rootRT.sizeDelta.x);
                designH = Mathf.Abs(rootRT.sizeDelta.y);
                if ((Mathf.Abs(rootRT.sizeDelta.x) < 1f && Mathf.Abs(rootRT.sizeDelta.y) >= 1f) || (Mathf.Abs(rootRT.sizeDelta.y) < 1f && Mathf.Abs(rootRT.sizeDelta.x) >= 1f))
                    hasSuspiciousDim = true;
                if (designW < 1f) designW = REF_W;
                if (designH < 1f) designH = REF_H;
            }
            else
            {
                designW = REF_W;
                designH = REF_H;
            }

            // 娓叉煋鐢ㄤ腑鍒嗚鲸鐜?RT锛堢缉鐣ュ浘鐢ㄩ€旓紝涓婇檺 1024 瓒冲锛
            int renderW = Mathf.Min(Mathf.RoundToInt(designW), 1024);
            int renderH = Mathf.Min(Mathf.RoundToInt(designH), 1024);
            // 淇濇寔姣斾緥
            if (designW > 1024) { renderW = 1024; renderH = Mathf.Max(2, Mathf.RoundToInt(1024 * designH / designW)); }
            if (renderH > 1024) { renderH = 1024; renderW = Mathf.Max(2, Mathf.RoundToInt(1024 * designW / designH)); }

            // 缂╃暐鍥惧儚绱狅紙鏈€闀胯竟 = THUMB_MAX锛
            int thumbW, thumbH;
            if (designW >= designH)
            {
                thumbW = THUMB_MAX;
                thumbH = Mathf.Max(2, Mathf.RoundToInt(THUMB_MAX * designH / designW));
            }
            else
            {
                thumbH = THUMB_MAX;
                thumbW = Mathf.Max(2, Mathf.RoundToInt(THUMB_MAX * designW / designH));
            }

            // 鈹€鈹€鈹€ 2. 鍒涘缓 Camera锛堝厛鍒涘缓锛孲creenSpaceCamera 闇€瑕侊級 鈹€鈹€鈹€
            var camGO = new GameObject("__URPreview_Camera__");
            SceneManager.MoveGameObjectToScene(camGO, previewScene);

            var cam = camGO.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.15f, 0.15f, 0.15f, 1f);
            cam.orthographic = true;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 1000f;
            cam.scene = previewScene;
            cam.enabled = false;

            // 鍏堢粦瀹?RT锛岃 Canvas 甯冨眬鎸夎繖涓垎杈ㄧ巼绠
            var rt = new RenderTexture(renderW, renderH, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 2;  // 缂╃暐鍥?2x AA 澶熺敤
            rt.Create();
            cam.targetTexture = rt;

            // 鈹€鈹€鈹€ 3. 鍒涘缓 Canvas (ScreenSpaceCamera) 鈹€鈹€鈹€
            var canvasGO = new GameObject("__URPreview_Canvas__");
            SceneManager.MoveGameObjectToScene(canvasGO, previewScene);

            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(designW, designH);
            scaler.matchWidthOrHeight = (designW >= designH) ? 0f : 1f;

            canvasGO.AddComponent<GraphicRaycaster>();

            // 鈹€鈹€鈹€ 4. 瀹炰緥鍖?Prefab 鈹€鈹€鈹€
            var instance = UnityEngine.Object.Instantiate(prefab, canvasGO.transform);
            instance.hideFlags = HideFlags.HideAndDontSave;

            var instanceRT = instance.GetComponent<RectTransform>();
            if (instanceRT != null && isStretch)
            {
                instanceRT.anchorMin = Vector2.zero;
                instanceRT.anchorMax = Vector2.one;
                instanceRT.offsetMin = Vector2.zero;
                instanceRT.offsetMax = Vector2.zero;
            }

            foreach (var ps in instance.GetComponentsInChildren<ParticleSystem>(true))
                ps.gameObject.SetActive(false);

            instance.SetActive(true);
            Canvas.ForceUpdateCanvases();

            // ─── 4.5. 尺寸异常修正：用实际 UI Bounds 反推真实缩略图比例 ───
            if (hasSuspiciousDim && rootRT != null)
            {
                Bounds bounds = CalcUIBounds(instance);
                float boundsW = Mathf.Abs(bounds.size.x);
                float boundsH = Mathf.Abs(bounds.size.y);
                if (boundsW > 1f && boundsH > 1f)
                {
                    float aspect = boundsW / Mathf.Max(boundsH, 0.01f);
                    if (aspect >= 1f)
                    {
                        thumbW = THUMB_MAX;
                        thumbH = Mathf.Max(8, Mathf.RoundToInt(THUMB_MAX / aspect));
                    }
                    else
                    {
                        thumbH = THUMB_MAX;
                        thumbW = Mathf.Max(8, Mathf.RoundToInt(THUMB_MAX * aspect));
                    }
                }
            }

            // 鈹€鈹€鈹€ 5. 娓叉煋鍒伴珮鍒嗚鲸鐜?RT 鈹€鈹€鈹€
            cam.Render();

            // 鈹€鈹€鈹€ 6. 璇诲彇鍍忕礌骞剁缉灏忓埌缂╃暐鍥惧昂瀵?鈹€鈹€鈹€
            var prevActive = RenderTexture.active;
            RenderTexture.active = rt;

            // 鍏堣鍏ㄥ垎杈ㄧ巼
            var fullTex = new Texture2D(renderW, renderH, TextureFormat.RGBA32, false);
            fullTex.ReadPixels(new Rect(0, 0, renderW, renderH), 0, 0);
            fullTex.Apply();

            RenderTexture.active = prevActive;

            // 缂╁皬鍒扮缉鐣ュ浘灏哄锛堢敤 RenderTexture blit 缂╂斁锛屼繚璇佽川閲忥級
            var thumbRT = new RenderTexture(thumbW, thumbH, 0, RenderTextureFormat.ARGB32);
            thumbRT.Create();
            Graphics.Blit(fullTex, thumbRT);

            RenderTexture.active = thumbRT;
            var tex = new Texture2D(thumbW, thumbH, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, thumbW, thumbH), 0, 0);
            tex.Apply();
            tex.hideFlags = HideFlags.HideAndDontSave;
            RenderTexture.active = prevActive;

            // 娓呯悊涓棿璧勬簮
            UnityEngine.Object.DestroyImmediate(fullTex);
            thumbRT.Release();
            UnityEngine.Object.DestroyImmediate(thumbRT);

            // 淇濆瓨鍒扮鐩
            SaveThumbToDisk(guid, assetPath, tex);

            // 鏇存柊鍐呭瓨缂撳瓨
            if (_cache.ContainsKey(guid) && _cache[guid] != null)
                UnityEngine.Object.DestroyImmediate(_cache[guid]);
            _cache[guid] = tex;
            _cacheTime[guid] = GetFileTime(assetPath);

            // 娓呯悊
            cam.targetTexture = null;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(previewScene);
        }
    }

    /// <summary>
    /// 璁＄畻 UI 瀹炰緥鐨勪笘鐣岀┖闂村寘鍥寸洅锛堟墍鏈夋椿璺冪殑 RectTransform 鍥涜鍚堝苟锛
    /// </summary>
    static Bounds CalcUIBounds(GameObject root)
    {
        var rects = root.GetComponentsInChildren<RectTransform>(false); // 鍙畻娲昏穬鐨
        if (rects.Length == 0)
            return new Bounds(root.transform.position, Vector3.one * 100f);

        Vector3[] corners = new Vector3[4];
        bool first = true;
        Bounds bounds = default;

        foreach (var rt in rects)
        {
            // 璺宠繃灏哄涓?0 鐨勶紙鍗犱綅鑺傜偣锛
            if (rt.rect.width < 1f && rt.rect.height < 1f) continue;

            rt.GetWorldCorners(corners);
            foreach (var c in corners)
            {
                if (first)
                {
                    bounds = new Bounds(c, Vector3.zero);
                    first = false;
                }
                else
                {
                    bounds.Encapsulate(c);
                }
            }
        }

        if (first) // 鍏ㄩ儴璺宠繃浜
            return new Bounds(root.transform.position, Vector3.one * 100f);

        return bounds;
    }

    static void SaveThumbToDisk(string guid, string assetPath, Texture2D tex)
    {
        if (!Directory.Exists(CACHE_DIR))
            Directory.CreateDirectory(CACHE_DIR);

        string cachePath = GetCachePath(guid);
        string metaPath = cachePath + ".meta.txt";

        // 鍒犻櫎鏃ф枃浠
        TryDelete(cachePath);
        TryDelete(metaPath);

        // 鍐欏叆鏂版枃浠
        byte[] pngData = tex.EncodeToPNG();
        File.WriteAllBytes(cachePath, pngData);
        File.WriteAllText(metaPath, GetFileTime(assetPath).ToString());
    }

    // 鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€ 鍏紑娓叉煋鏂规硶渚?Inspector 棰勮浣跨敤 鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€
    /// <summary>
    /// 娓叉煋鎸囧畾 Prefab 鐨勯珮娓呴瑙堝浘锛堜笉璧扮紦瀛橈紝瀹炴椂鐢熸垚锛
    /// </summary>
    public static Texture2D RenderHDPreview(GameObject prefab, int maxSize = 1024)
    {
        var previewScene = EditorSceneManager.NewPreviewScene();
        try
        {
            var rootRT = prefab.GetComponent<RectTransform>();
            float designW, designH;
            bool isStretch = rootRT != null && IsStretchAnchors(rootRT);
            bool hasSuspiciousDim = false;

            if (rootRT != null && !isStretch)
            {
                designW = Mathf.Abs(rootRT.sizeDelta.x);
                designH = Mathf.Abs(rootRT.sizeDelta.y);
                if ((Mathf.Abs(rootRT.sizeDelta.x) < 1f && Mathf.Abs(rootRT.sizeDelta.y) >= 1f) || (Mathf.Abs(rootRT.sizeDelta.y) < 1f && Mathf.Abs(rootRT.sizeDelta.x) >= 1f))
                    hasSuspiciousDim = true;
                if (designW < 1f) designW = REF_W;
                if (designH < 1f) designH = REF_H;
            }
            else
            {
                designW = REF_W;
                designH = REF_H;
            }

            // 娓叉煋 RT = 璁捐灏哄锛堜笂闄?2048锛
            int renderW = Mathf.Min(Mathf.RoundToInt(designW), 2048);
            int renderH = Mathf.Min(Mathf.RoundToInt(designH), 2048);
            if (designW > 2048) { renderW = 2048; renderH = Mathf.Max(2, Mathf.RoundToInt(2048 * designH / designW)); }
            if (renderH > 2048) { renderH = 2048; renderW = Mathf.Max(2, Mathf.RoundToInt(2048 * designW / designH)); }

            // 杈撳嚭灏哄锛堟渶闀胯竟 = maxSize锛
            int outW, outH;
            if (designW >= designH)
            {
                outW = maxSize;
                outH = Mathf.Max(2, Mathf.RoundToInt(maxSize * designH / designW));
            }
            else
            {
                outH = maxSize;
                outW = Mathf.Max(2, Mathf.RoundToInt(maxSize * designW / designH));
            }

            // Camera
            var camGO = new GameObject("__URPreview_HD_Cam__");
            SceneManager.MoveGameObjectToScene(camGO, previewScene);
            var cam = camGO.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.15f, 0.15f, 0.15f, 1f);
            cam.orthographic = true;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 1000f;
            cam.scene = previewScene;
            cam.enabled = false;

            var rt = new RenderTexture(renderW, renderH, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            rt.Create();
            cam.targetTexture = rt;

            // Canvas
            var canvasGO = new GameObject("__URPreview_HD_Canvas__");
            SceneManager.MoveGameObjectToScene(canvasGO, previewScene);
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(designW, designH);
            scaler.matchWidthOrHeight = (designW >= designH) ? 0f : 1f;
            canvasGO.AddComponent<GraphicRaycaster>();

            // Instantiate
            var instance = UnityEngine.Object.Instantiate(prefab, canvasGO.transform);
            instance.hideFlags = HideFlags.HideAndDontSave;
            var instanceRT = instance.GetComponent<RectTransform>();
            if (instanceRT != null && isStretch)
            {
                instanceRT.anchorMin = Vector2.zero;
                instanceRT.anchorMax = Vector2.one;
                instanceRT.offsetMin = Vector2.zero;
                instanceRT.offsetMax = Vector2.zero;
            }
            foreach (var ps in instance.GetComponentsInChildren<ParticleSystem>(true))
                ps.gameObject.SetActive(false);
            instance.SetActive(true);
            Canvas.ForceUpdateCanvases();

            // ─── 4.5. 尺寸异常修正：用实际 UI Bounds 反推真实输出比例 ───
            if (hasSuspiciousDim && rootRT != null)
            {
                Bounds bounds = CalcUIBounds(instance);
                float boundsW = Mathf.Abs(bounds.size.x);
                float boundsH = Mathf.Abs(bounds.size.y);
                if (boundsW > 1f && boundsH > 1f)
                {
                    float aspect = boundsW / Mathf.Max(boundsH, 0.01f);
                    if (aspect >= 1f)
                    {
                        outW = maxSize;
                        outH = Mathf.Max(8, Mathf.RoundToInt(maxSize / aspect));
                    }
                    else
                    {
                        outH = maxSize;
                        outW = Mathf.Max(8, Mathf.RoundToInt(maxSize * aspect));
                    }
                }
            }

            // Render
            cam.Render();

            var prevActive = RenderTexture.active;
            RenderTexture.active = rt;
            var fullTex = new Texture2D(renderW, renderH, TextureFormat.RGBA32, false);
            fullTex.ReadPixels(new Rect(0, 0, renderW, renderH), 0, 0);
            fullTex.Apply();
            RenderTexture.active = prevActive;

            // Blit to output size
            var outRT = new RenderTexture(outW, outH, 0, RenderTextureFormat.ARGB32);
            outRT.Create();
            Graphics.Blit(fullTex, outRT);
            RenderTexture.active = outRT;
            var outTex = new Texture2D(outW, outH, TextureFormat.RGBA32, false);
            outTex.ReadPixels(new Rect(0, 0, outW, outH), 0, 0);
            outTex.Apply();
            outTex.hideFlags = HideFlags.HideAndDontSave;
            RenderTexture.active = prevActive;

            // Cleanup
            UnityEngine.Object.DestroyImmediate(fullTex);
            outRT.Release();
            UnityEngine.Object.DestroyImmediate(outRT);
            cam.targetTexture = null;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);

            return outTex;
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(previewScene);
        }
    }
}

// 鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺?//  URPreviewInspector 鈥?Inspector 棰勮闈㈡澘锛堥€変腑 Prefab 鏃跺湪搴曢儴鏄剧ず楂樻竻棰勮锛?// 鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺愨晲鈺?
[CustomEditor(typeof(GameObject))]
[CanEditMultipleObjects]
public class URPreviewInspector : Editor
{
    static readonly Type _defaultEditorType;
    Editor _defaultEditor;
    Texture2D _previewTex;
    string _previewGuid;
    bool _isUIPrefab;
    bool _checked;

    static URPreviewInspector()
    {
        // 鑾峰彇 Unity 榛樿鐨?GameObject Inspector Editor 绫诲瀷
        var asm = typeof(Editor).Assembly;
        _defaultEditorType = asm.GetType("UnityEditor.GameObjectInspector");
    }

    void EnsureDefaultEditor()
    {
        if (_defaultEditor == null && _defaultEditorType != null)
        {
            _defaultEditor = CreateEditor(targets, _defaultEditorType);
        }
    }

    void OnDisable()
    {
        if (_defaultEditor != null)
        {
            DestroyImmediate(_defaultEditor);
            _defaultEditor = null;
        }
        if (_previewTex != null)
        {
            DestroyImmediate(_previewTex);
            _previewTex = null;
        }
    }


    protected override void OnHeaderGUI()
    {
        EnsureDefaultEditor();
        if (_defaultEditor != null)
            _defaultEditor.DrawHeader();
        else
            base.OnHeaderGUI();
    }

    public override void OnInspectorGUI()
    {
        EnsureDefaultEditor();
        if (_defaultEditor != null)
            _defaultEditor.OnInspectorGUI();
        else
            DrawDefaultInspector();
    }

    public override bool HasPreviewGUI()
    {
        if (!_checked)
        {
            _checked = true;
            _isUIPrefab = false;

            var go = target as GameObject;
            if (go != null)
            {
                string path = AssetDatabase.GetAssetPath(go);
                if (!string.IsNullOrEmpty(path) && path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                {
                    if (go.GetComponent<RectTransform>() != null || go.GetComponentInChildren<RectTransform>(true) != null)
                    {
                        _isUIPrefab = true;
                        _previewGuid = AssetDatabase.AssetPathToGUID(path);
                    }
                }
            }
        }

        // 濡傛灉榛樿 editor 涔熸湁棰勮锛屼繚鐣
        EnsureDefaultEditor();
        bool defaultHas = _defaultEditor != null && _defaultEditor.HasPreviewGUI();
        return _isUIPrefab || defaultHas;
    }

    public override void OnPreviewGUI(Rect r, GUIStyle background)
    {
        if (_isUIPrefab)
        {
            // 鎳掑姞杞介珮娓呴瑙堝浘
            if (_previewTex == null)
            {
                var go = target as GameObject;
                if (go != null)
                {
                    _previewTex = URPreview.RenderHDPreview(go, 1024);
                }
            }

            if (_previewTex != null)
            {
                // 娣辩伆鑳屾櫙
                EditorGUI.DrawRect(r, new Color(0.15f, 0.15f, 0.15f, 1f));
                GUI.DrawTexture(r, _previewTex, ScaleMode.ScaleToFit);
            }
        }
        else
        {
            EnsureDefaultEditor();
            if (_defaultEditor != null)
                _defaultEditor.OnPreviewGUI(r, background);
        }
    }

    public override string GetInfoString()
    {
        if (_isUIPrefab && _previewTex != null)
        {
            var go = target as GameObject;
            var rt = go?.GetComponent<RectTransform>();
            if (rt != null)
                return $"{rt.sizeDelta.x} 脳 {rt.sizeDelta.y}";
        }
        EnsureDefaultEditor();
        if (_defaultEditor != null)
            return _defaultEditor.GetInfoString();
        return "";
    }

    public override GUIContent GetPreviewTitle()
    {
        return new GUIContent("UI Preview");
    }
}