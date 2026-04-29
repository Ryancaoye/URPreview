/*  URPreviewSvn  –  SVN 状态角标（URPreview 子功能）
 *  在 Project 窗口为 UI Prefab 显示 SVN 状态：远端更新 / 本地修改 / 冲突 / 锁定
 *  后台线程每 60 秒轮询 svn status -u --xml，不阻塞主线程。
 */

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Xml;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class URPreviewSvn
{
    const string PREF_KEY          = "URPreview_SvnStatus";
    const string PREF_POLL         = "URPreview_SvnPollSec";
    const double POLL_DEFAULT      = 60.0;
    const int    BADGE_MIN         = 14;
    const int    BADGE_MAX         = 28;

    static readonly string[] WATCH_DIRS = { "Assets/Res/UI/Prefab" };

    [Flags]
    public enum State { None=0, Modified=1, Added=2, Conflicted=4, RemoteUpdate=8, Locked=16 }
    public struct Info { public State state; public string lockOwner; }

    static bool _enabled;
    static double _pollInterval;
    static readonly Dictionary<string, Info> _cache = new Dictionary<string, Info>();
    static double _lastPoll;
    static bool _polling;

    static Texture2D _txMod, _txRemote, _txConflict, _txLock, _txOk;
    static GUIStyle _stTip;
    static bool _firstPollDone;  // 首次轮询是否完成（未完成前不画绿勾）
    static bool _texLoaded;      // 纹理是否已加载（独立标记，域重载后自动 false）

    // 供设置面板读取角标纹理
    public static Texture2D TexOk       { get { EnsureTex(); return _txOk; } }
    public static Texture2D TexRemote   { get { EnsureTex(); return _txRemote; } }
    public static Texture2D TexMod      { get { EnsureTex(); return _txMod; } }
    public static Texture2D TexConflict { get { EnsureTex(); return _txConflict; } }
    public static Texture2D TexLock     { get { EnsureTex(); return _txLock; } }
    /// <summary>确保角标纹理已加载（供外部调用）</summary>
    public static void EnsureBadgeTex() => EnsureTex();

    static URPreviewSvn()
    {
        _enabled = EditorPrefs.GetBool(PREF_KEY, true);
        _pollInterval = EditorPrefs.GetFloat(PREF_POLL, (float)POLL_DEFAULT);
        if (_pollInterval < 10) _pollInterval = 10;
        _texLoaded = false;  // 域重载后强制重新加载图标
        _txMod = null;
        if (_enabled) Hook();
    }

    public static bool IsEnabled
    {
        get => _enabled;
        set
        {
            _enabled = value;
            EditorPrefs.SetBool(PREF_KEY, value);
            if (value) { Hook(); _lastPoll = 0; } else Unhook();
            EditorApplication.RepaintProjectWindow();
        }
    }

    /// <summary>轮询间隔（秒），最小 10，最大 600</summary>
    public static int PollIntervalSec
    {
        get => Mathf.RoundToInt((float)_pollInterval);
        set
        {
            _pollInterval = Mathf.Clamp(value, 10, 600);
            EditorPrefs.SetFloat(PREF_POLL, (float)_pollInterval);
        }
    }

    static void Hook()
    {
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        _lastPoll = 0;
    }

    static void Unhook()
    {
        EditorApplication.update -= Tick;
    }

    public static void RefreshNow()
    {
        _lastPoll = 0;
        _texLoaded = false;  // 强制重新加载图标
        _txMod = _txRemote = _txConflict = _txLock = _txOk = null;
        UnityEngine.Debug.Log("[URPreview] SVN 刷新已触发");
    }

    static void Tick()
    {
        if (!_enabled) return;
        double now = EditorApplication.timeSinceStartup;
        if (now - _lastPoll < _pollInterval || _polling) return;
        _lastPoll = now;
        DoPoll();
    }

    // ───── 供 URPreview.OnProjectItemGUI 调用 ─────
    public static void DrawOverlay(string assetPath, Rect iconArea)
    {
        if (!_enabled) return;

        // 检查是否在监控目录下
        bool inWatch = false;
        foreach (var dir in WATCH_DIRS)
            if (assetPath.StartsWith(dir, StringComparison.OrdinalIgnoreCase)) { inWatch = true; break; }
        if (!inWatch) return;

        EnsureTex();
        float sz = Mathf.Clamp(iconArea.width * 0.22f, BADGE_MIN, BADGE_MAX);
        float m  = Mathf.Max(2f, iconArea.width * 0.04f);

        // 右上角位置
        Rect sr = new Rect(iconArea.xMax - sz - m, iconArea.y + m, sz, sz);

        if (_cache.TryGetValue(assetPath, out var info) && info.state != State.None)
        {
            // 有状态变化 → 画对应颜色
            if      ((info.state & State.Conflicted)   != 0) GUI.DrawTexture(sr, _txConflict, ScaleMode.ScaleToFit);
            else if ((info.state & State.RemoteUpdate) != 0) GUI.DrawTexture(sr, _txRemote,   ScaleMode.ScaleToFit);
            else if ((info.state & (State.Modified | State.Added)) != 0) GUI.DrawTexture(sr, _txMod, ScaleMode.ScaleToFit);

            // 右下角 — 锁定
            if ((info.state & State.Locked) != 0)
            {
                Rect lr = new Rect(iconArea.xMax - sz - m, iconArea.yMax - sz - m, sz, sz);
                GUI.DrawTexture(lr, _txLock, ScaleMode.ScaleToFit);

                if (!string.IsNullOrEmpty(info.lockOwner) && iconArea.Contains(Event.current.mousePosition))
                    DrawLockTip(iconArea, info.lockOwner);
            }
        }
        else if (_firstPollDone)
        {
            // 状态正常 → 绿色小勾
            GUI.DrawTexture(sr, _txOk, ScaleMode.ScaleToFit);
        }
    }

    // ───── Tooltip ─────
    static void DrawLockTip(Rect anchor, string owner)
    {
        if (_stTip == null)
        {
            _stTip = new GUIStyle(EditorStyles.label)
            {
                fontSize = 10, alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(4, 4, 2, 2)
            };
            _stTip.normal.textColor = new Color(1f, 0.85f, 0.4f);
            var bg = new Texture2D(1, 1);
            bg.SetPixel(0, 0, new Color32(0x2A, 0x2A, 0x2A, 0xE8));
            bg.Apply(); bg.hideFlags = HideFlags.HideAndDontSave;
            _stTip.normal.background = bg;
        }

        string name = owner;
        int at = owner.IndexOf('@');
        if (at > 0) name = owner.Substring(0, at);

        string txt = "\U0001F512 " + name;
        Vector2 s = _stTip.CalcSize(new GUIContent(txt));
        s.x = Mathf.Max(s.x + 8f, 60f);
        Rect r = new Rect(
            anchor.x + (anchor.width - s.x) * 0.5f,
            anchor.yMax - s.y - 2f, s.x, s.y
        );
        GUI.Label(r, txt, _stTip);
    }

    // ───── 纹理 ─────
    static void EnsureTex()
    {
        if (_texLoaded && _txMod != null) return;
        _txMod      = LoadBadge("本地已经修改.png") ?? Circle(24, new Color32(0xFF, 0x9F, 0x0A, 0xFF));
        _txRemote   = LoadBadge("远端有更新.png")   ?? Circle(24, new Color32(0x3B, 0x82, 0xF6, 0xFF));
        _txConflict = LoadBadge("冲突.png")         ?? Circle(24, new Color32(0xEF, 0x44, 0x44, 0xFF));
        _txLock     = LoadBadge("被锁定.png")       ?? Circle(24, new Color32(0xFA, 0xCC, 0x15, 0xFF));
        _txOk       = LoadBadge("已是最新.png")     ?? Circle(24, new Color32(0x22, 0xC5, 0x5E, 0xFF));
        _texLoaded = true;
    }

    static Texture2D LoadBadge(string fileName)
    {
        // 优先从外部路径直接加载（中文文件名用 File.ReadAllBytes 最可靠）
        string[] extPaths = {
            @"D:\插件\URPreview\Icons\Menu\" + fileName,
            @"D:\插件\URPreview\Icons\" + fileName,
        };
        foreach (var ext in extPaths)
        {
            if (System.IO.File.Exists(ext))
            {
                try
                {
                    byte[] d = System.IO.File.ReadAllBytes(ext);
                    var t = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                    if (t.LoadImage(d))
                    {
                        t.filterMode = FilterMode.Trilinear;
                        t.hideFlags = HideFlags.HideAndDontSave;
                        return t;
                    }
                    UnityEngine.Object.DestroyImmediate(t);
                }
                catch { }
            }
        }
        // fallback：从 Unity AssetDatabase 加载
        string[] candidates = {
            "Assets/Editor/Icons/URPreview/Menu/" + fileName,
            "Assets/Editor/Icons/URPreview/" + fileName,
        };
        foreach (var p in candidates)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            if (tex != null) return tex;
        }
        return null;
    }

    static Texture2D Circle(int s, Color32 c)
    {
        var t = new Texture2D(s, s, TextureFormat.RGBA32, false);
        t.hideFlags = HideFlags.HideAndDontSave;
        var px = new Color32[s * s];
        var clr = new Color32(0, 0, 0, 0);
        float rad = s * 0.5f;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = x + 0.5f - rad, dy = y + 0.5f - rad;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d <= rad - 1f) px[y * s + x] = c;
                else if (d <= rad) px[y * s + x] = new Color32(c.r, c.g, c.b, (byte)(c.a * (rad - d)));
                else px[y * s + x] = clr;
            }
        t.SetPixels32(px); t.Apply(); return t;
    }

    // ───── 后台轮询 ─────
    static void DoPoll()
    {
        _polling = true;
        string root = Path.GetDirectoryName(Application.dataPath);

        var thr = new System.Threading.Thread(() =>
        {
            try
            {
                var res = new Dictionary<string, Info>();
                foreach (var dir in WATCH_DIRS)
                {
                    string full = Path.Combine(root, dir.Replace('/', Path.DirectorySeparatorChar));
                    if (!Directory.Exists(full)) continue;
                    string xml = Svn($"status -u --xml \"{full}\"", root);
                    if (!string.IsNullOrEmpty(xml)) Parse(xml, root, res);
                }
                EditorApplication.delayCall += () =>
                {
                    _cache.Clear();
                    foreach (var kv in res) _cache[kv.Key] = kv.Value;
                    _polling = false;
                    _firstPollDone = true;
                    UnityEngine.Debug.Log($"[URPreview-SVN] 轮询完成，{_cache.Count} 个文件有状态变化");
                    EditorApplication.RepaintProjectWindow();
                };
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning("[URPreview-SVN] poll: " + e.Message);
                _polling = false;
            }
        });
        thr.IsBackground = true;
        thr.Start();
    }

    static string Svn(string args, string wd)
    {
        try
        {
            var psi = new ProcessStartInfo("svn", args)
            {
                WorkingDirectory = wd,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8,
            };
            using (var p = Process.Start(psi))
            {
                string o = p.StandardOutput.ReadToEnd();
                p.WaitForExit(30000);
                return o;
            }
        }
        catch { return null; }
    }

    static void Parse(string xml, string projRoot, Dictionary<string, Info> result)
    {
        try
        {
            var doc = new XmlDocument();
            doc.LoadXml(xml);
            var entries = doc.SelectNodes("//entry");
            if (entries == null) return;

            foreach (XmlNode e in entries)
            {
                string raw = e.Attributes?["path"]?.Value;
                if (raw == null || !raw.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) continue;
                string ap = ToAsset(raw, projRoot);
                if (ap == null) continue;

                State st = State.None;
                string lo = null;

                var wc = e.SelectSingleNode("wc-status");
                if (wc != null)
                {
                    string it = wc.Attributes?["item"]?.Value ?? "";
                    if (it == "modified" || it == "replaced") st |= State.Modified;
                    else if (it == "added") st |= State.Added;
                    else if (it == "conflicted") st |= State.Conflicted;

                    var lk = wc.SelectSingleNode("lock");
                    if (lk != null) { st |= State.Locked; lo = lk.SelectSingleNode("owner")?.InnerText; }
                }

                var rs = e.SelectSingleNode("repos-status");
                if (rs != null)
                {
                    string ri = rs.Attributes?["item"]?.Value ?? "";
                    if (ri == "modified" || ri == "added" || ri == "replaced") st |= State.RemoteUpdate;

                    var rl = rs.SelectSingleNode("lock");
                    if (rl != null) { st |= State.Locked; lo = rl.SelectSingleNode("owner")?.InnerText; }
                }

                if (st != State.None)
                    result[ap] = new Info { state = st, lockOwner = lo };
            }
        }
        catch (Exception ex) { UnityEngine.Debug.LogWarning("[URPreview-SVN] XML: " + ex.Message); }
    }

    static string ToAsset(string raw, string projRoot)
    {
        string full = Path.IsPathRooted(raw) ? raw : Path.Combine(projRoot, raw);
        full = Path.GetFullPath(full);
        string dp = Path.GetFullPath(Application.dataPath);
        if (full.StartsWith(dp, StringComparison.OrdinalIgnoreCase))
            return ("Assets" + full.Substring(dp.Length)).Replace('\\', '/');
        string n = raw.Replace('\\', '/');
        return n.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) ? n : null;
    }
}
