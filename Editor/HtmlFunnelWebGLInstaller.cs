using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Copies funnel.js into the project's WebGL template after the package is added.
/// </summary>
public static class HtmlFunnelWebGLInstaller
{
    public const string MenuRoot = "BetterAnalytics/";

    public static string FunnelJsPath
    {
        get
        {
            string dir = ResolveTemplateDir();
            return string.IsNullOrEmpty(dir) ? "" : Path.Combine(dir, "funnel.js");
        }
    }

    [MenuItem(MenuRoot + "Add Analytics object to scene", false, 20)]
    public static void AddAnalyticsToScene()
    {
        var go = new GameObject("Analytics");
        go.AddComponent<AnalyticsManager>();
        go.AddComponent<AnalyticsFunnel>();
        PeepsAnalyticsSync.ApplyToGameObject(go);
        Undo.RegisterCreatedObjectUndo(go, "Add Analytics");
        Selection.activeGameObject = go;
    }

    [MenuItem(MenuRoot + "Add Remote Config object to scene", false, 21)]
    public static void AddRemoteConfigToScene()
    {
        PeepsRemoteConfigMenu.AddToScene();
    }

    [MenuItem(MenuRoot + "Install funnel.js into WebGL template", false, 22)]
    public static void InstallFromMenu()
    {
        Install(overwrite: false, logAlways: true);
    }

    [MenuItem(MenuRoot + "Reinstall funnel.js (overwrite)", false, 23)]
    public static void ReinstallFromMenu()
    {
        Install(overwrite: true, logAlways: true);
    }

    [MenuItem(MenuRoot + "Connect funnel.js in HTML", false, 24)]
    public static void ConnectHtmlFromMenu()
    {
        string result = ConnectFunnelToHtml(installJsIfMissing: true);
        Debug.Log("[BetterAnalytics]\n" + result);
        EditorUtility.DisplayDialog("BetterAnalytics", result, "OK");
    }

    [InitializeOnLoadMethod]
    static void AutoInstallOnce()
    {
        // every script reload (a package update is one): bring an older funnel.js in the template up to date
        EditorApplication.delayCall += UpgradeTemplateIfOutdated;

        if (SessionState.GetBool("BetterAnalytics.FunnelInstallChecked", false) ||
            SessionState.GetBool("PeepsAnalytics.FunnelInstallChecked", false))
            return;
        SessionState.SetBool("BetterAnalytics.FunnelInstallChecked", true);
        EditorApplication.delayCall += () => Install(overwrite: false, logAlways: false);
    }

    public static void Install(bool overwrite, bool logAlways)
    {
        string src = Path.Combine(PackageRoot(), "Editor", "FunnelTemplate", "funnel.js.txt");
        if (!File.Exists(src))
        {
            if (logAlways)
                Debug.LogWarning("[BetterAnalytics] funnel.js template is missing in the package.");
            return;
        }

        string templateDir = ResolveTemplateDir();
        Directory.CreateDirectory(templateDir);
        string dst = Path.Combine(templateDir, "funnel.js");

        if (File.Exists(dst) && !overwrite)
        {
            UpgradeTemplateIfOutdated();
            ConnectFunnelToHtml(installJsIfMissing: false);
            ApplySavedFolderToFunnelJs();
            if (logAlways)
                Debug.Log("[BetterAnalytics] funnel.js already exists. Use Reinstall to overwrite.\n" + dst);
            return;
        }

        File.Copy(src, dst, overwrite: true);
        ConnectFunnelToHtml(installJsIfMissing: false);
        ApplySavedFolderToFunnelJs();
        Debug.Log("[BetterAnalytics] Installed funnel.js. Set Host and Game Folder via BetterAnalytics → Game Folder.\n" + dst);
    }

    /// <summary>
    /// Replaces every untouched funnel.js in Assets/WebGLTemplates/* (and the active template) that is older than the
    /// package's, each keeping its own SERVER_HOST / GAME_FOLDER (a Poki template with an empty host stays empty).
    /// </summary>
    public static void UpgradeTemplateIfOutdated()
    {
        string src = Path.Combine(PackageRoot(), "Editor", "FunnelTemplate", "funnel.js.txt");
        if (!File.Exists(src))
            return;
        var files = new System.Collections.Generic.List<string>();
        var seen = new System.Collections.Generic.HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
        void Add(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return;
            if (seen.Add(Path.GetFullPath(path)))
                files.Add(path);
        }
        Add(FunnelJsPath);
        string root = Path.Combine(Application.dataPath, "WebGLTemplates");
        if (Directory.Exists(root))
            foreach (string dir in Directory.GetDirectories(root))
                Add(Path.Combine(dir, "funnel.js"));

        bool changed = false;
        foreach (string path in files)
            changed |= UpgradeIfOutdated(src, path);
        if (changed && !BuildPipeline.isBuildingPlayer)
            AssetDatabase.Refresh();
    }

    static readonly Regex FunnelJsVersionRe =new Regex(@"var\s+FUNNEL_JS_VERSION\s*=\s*(\d+)", RegexOptions.CultureInvariant);
    static readonly Regex FunnelJsHostRe = new Regex(@"var\s+SERVER_HOST\s*=\s*['""]([^'""]*)['""]", RegexOptions.CultureInvariant);
    static readonly Regex FunnelJsFolderRe = new Regex(@"var\s+GAME_FOLDER\s*=\s*['""]([^'""]*)['""]", RegexOptions.CultureInvariant);

    // SHA-1 of every funnel.js template the package shipped before the current one, normalized by NormalizeFunnelJs
    // (3a86725, 7f76b18, 74ef918, 72f632e, 1252dad, v1.9.0, v1.9.1 = v1.9.2, v1.10.0, v1.10.1, v1.11.0). Only such untouched copies
    // are replaced automatically.
    static readonly string[] StockFunnelJsSha1 =
    {
        "a0a6b6d69895a51a126ca153d28e2cceaa4244e8",
        "39518b96e14f74d76d240c827c95b6a4bd386910",
        "3e55ee673545a80d438f73e0dc844f6228fd9c7b",
        "14fab0f6b096f3d6a8a96bf6792b24b3b78a4fea",
        "28a88ee0d458b5df1acaf9da5c4e1af0a29eb958",
        "0bf723abfabddf19dad96817e116cc3f8b173747",
        "a66e2856bdae70418157d8dd0bcec1de9cb6c323",
        "7fa9b99e27137e84e89cb5b707bfc5fab2908e7b",
        "c67349d680dee20feb3cfdcfefeb83d7b351b4a7",
        "d9f5b63cdf5f02086eb0bb617d2f130f15880b35",
    };
    static readonly Regex FunnelJsVersionValueRe = new Regex(@"var\s+GAME_VERSION\s*=\s*['""][^'""]*['""]", RegexOptions.CultureInvariant);
    static readonly Regex FunnelJsHostValueRe = new Regex(@"var\s+SERVER_HOST\s*=\s*['""][^'""]*['""]", RegexOptions.CultureInvariant);
    static readonly Regex FunnelJsFolderValueRe = new Regex(@"var\s+GAME_FOLDER\s*=\s*['""][^'""]*['""]", RegexOptions.CultureInvariant);

    // line endings, host, folder and baked version do not count as changes
    static string NormalizeFunnelJs(string text)
    {
        string s = (text ?? "").Replace("\r\n", "\n");
        s = FunnelJsHostValueRe.Replace(s, "var SERVER_HOST = ''", 1);
        s = FunnelJsFolderValueRe.Replace(s, "var GAME_FOLDER = ''", 1);
        s = FunnelJsVersionValueRe.Replace(s, "var GAME_VERSION = '__BAKED_GAME_VERSION__'", 1);
        return s;
    }

    static bool IsStockFunnelJs(string text)
    {
        using (var sha = System.Security.Cryptography.SHA1.Create())
        {
            byte[] hash = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(NormalizeFunnelJs(text)));
            var hex = new System.Text.StringBuilder(hash.Length * 2);
            foreach (byte b in hash)
                hex.Append(b.ToString("x2"));
            return System.Array.IndexOf(StockFunnelJsSha1, hex.ToString()) >= 0;
        }
    }

    static int FunnelJsVersion(string text)
    {
        Match m = FunnelJsVersionRe.Match(text ?? "");
        return m.Success && int.TryParse(m.Groups[1].Value, out int v) ? v : 1;
    }

    static string FunnelJsValue(Regex re, string text)
    {
        Match m = re.Match(text ?? "");
        return m.Success && m.Groups[1].Value.Length > 0 ? m.Groups[1].Value : null;
    }

    /// <summary>
    /// The template's funnel.js is copied once, so a package update would not reach it. If the project's copy is
    /// older than the package template, replace it and put its SERVER_HOST / GAME_FOLDER back. The old file is kept
    /// in Library/BetterAnalytics (not in the template folder: that one is copied into every build).
    /// </summary>
    static bool UpgradeIfOutdated(string src, string dst)
    {
        try
        {
            string current = File.ReadAllText(dst);
            string template = File.ReadAllText(src);
            int have = FunnelJsVersion(current);
            int want = FunnelJsVersion(template);
            if (have >= want)
                return false;
            if (!IsStockFunnelJs(current))
            {
                if (!SessionState.GetBool("BetterAnalytics.CustomFunnelWarned:" + dst, false))
                {
                    SessionState.SetBool("BetterAnalytics.CustomFunnelWarned:" + dst, true);
                    Debug.LogWarning("[BetterAnalytics] funnel.js in the WebGL template was changed by hand, so it is not " +
                                     $"replaced automatically (template {have}, package {want}). " +
                                     (have < 2 ? "It does not send gameplay start (C2P): call AnalyticsFunnel.Instance.GameplayStart() " +
                                                 "at the first gameplay start. " : "") +
                                     (have < 4 ? "It does not send ad events (the admin's «Реклама» cards). " : "") +
                                     (have < 5 ? "Its Game Loading time may include the wait for start_loading (up to 3 s, " +
                                                 "more in a background tab): send loaded with the time taken when Unity loaded. " : "") +
                                     (have < 7 ? "It does not read the server's session answer before Unity starts (the game " +
                                                 "still does once Unity gets it). " : "") +
                                     "Merge the new template (Reinstall funnel.js) and re-apply your changes.\n" + dst);
                }
                return false;
            }

            string host = FunnelJsValue(FunnelJsHostRe, current);
            string folder = FunnelJsValue(FunnelJsFolderRe, current);
            string templateName = Path.GetFileName(Path.GetDirectoryName(Path.GetFullPath(dst)));
            string backupDir = Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "Library", "BetterAnalytics");
            Directory.CreateDirectory(backupDir);
            File.WriteAllText(Path.Combine(backupDir, $"funnel.js.{templateName}.v{have}.bak"), current);

            string next = template;
            if (host != null)
                next = FunnelJsHostValueRe.Replace(next, "var SERVER_HOST = '" + host.Replace("'", "") + "'", 1);
            if (folder != null)
                next = FunnelJsFolderValueRe.Replace(next, "var GAME_FOLDER = '" + folder.Replace("'", "") + "'", 1);
            File.WriteAllText(dst, next);
            Debug.Log($"[BetterAnalytics] funnel.js updated v{have} → v{want}. " +
                      $"SERVER_HOST = {host ?? "(empty)"}, GAME_FOLDER = {folder ?? "(empty)"}.\n{dst}");
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[BetterAnalytics] funnel.js update skipped: " + e.Message);
            return false;
        }
    }

    public static string IndexHtmlPath
    {
        get
        {
            string dir = ResolveTemplateDir();
            return string.IsNullOrEmpty(dir) ? "" : Path.Combine(dir, "index.html");
        }
    }

    /// <summary>
    /// Inserts &lt;script src="./funnel.js"&gt; into the WebGL template HTML, as the first tag in &lt;head&gt;.
    /// </summary>
    public static string ConnectFunnelToHtml(bool installJsIfMissing)
    {
        if (installJsIfMissing)
        {
            string js = FunnelJsPath;
            if (string.IsNullOrEmpty(js) || !File.Exists(js))
                Install(overwrite: false, logAlways: false);
        }

        var patched = new System.Collections.Generic.List<string>();
        var already = new System.Collections.Generic.List<string>();
        var failed = new System.Collections.Generic.List<string>();
        var seen = new System.Collections.Generic.HashSet<string>(System.StringComparer.OrdinalIgnoreCase);

        foreach (string htmlPath in CandidateHtmlFiles())
        {
            if (!seen.Add(htmlPath))
                continue;
            switch (PatchIndexHtmlFile(htmlPath))
            {
                case HtmlPatchResult.Patched:
                    patched.Add(htmlPath);
                    break;
                case HtmlPatchResult.AlreadyConnected:
                    already.Add(htmlPath);
                    break;
                default:
                    failed.Add(htmlPath);
                    break;
            }
        }

        if (patched.Count == 0 && already.Count == 0 && failed.Count == 0)
        {
            return "Не найден index.html WebGL-шаблона.\n" +
                   "Player Settings → Resolution and Presentation → WebGL Template — выбери шаблон проекта\n" +
                   "(папка Assets/WebGLTemplates/...). Потом нажми кнопку ещё раз.";
        }

        var lines = new System.Text.StringBuilder();
        if (patched.Count > 0)
        {
            lines.AppendLine("В HTML добавлен тег воронки (первым в <head>):");
            foreach (string path in patched)
                lines.AppendLine(path);
            lines.AppendLine();
            lines.AppendLine("<script src=\"./funnel.js\"></script>");
        }
        if (already.Count > 0)
        {
            if (lines.Length > 0) lines.AppendLine();
            lines.AppendLine("Уже подключено:");
            foreach (string path in already)
                lines.AppendLine(path);
        }
        if (failed.Count > 0)
        {
            if (lines.Length > 0) lines.AppendLine();
            lines.AppendLine("Не удалось вписать <head> в:");
            foreach (string path in failed)
                lines.AppendLine(path);
        }

        AssetDatabase.Refresh();
        return lines.ToString().Trim();
    }

    enum HtmlPatchResult
    {
        Patched,
        AlreadyConnected,
        Failed
    }

    static System.Collections.Generic.IEnumerable<string> CandidateHtmlFiles()
    {
        string dir = ResolveTemplateDir();
        if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
        {
            string index = Path.Combine(dir, "index.html");
            if (File.Exists(index))
                yield return index;
            foreach (string file in Directory.GetFiles(dir, "*.html"))
                yield return file;
        }

        string templatesRoot = Path.Combine(Application.dataPath, "WebGLTemplates");
        if (!Directory.Exists(templatesRoot))
            yield break;
        foreach (string index in Directory.GetFiles(templatesRoot, "index.html", SearchOption.AllDirectories))
            yield return index;
    }

    static void ApplySavedFolderToFunnelJs()
    {
        string host = PeepsAnalyticsSettings.IsValidHost(PeepsAnalyticsSettings.ServerHost)
            ? PeepsAnalyticsSettings.ServerHost
            : null;
        string folder = PeepsAnalyticsSettings.IsValidFolder(PeepsAnalyticsSettings.GameFolder)
            ? PeepsAnalyticsSettings.GameFolder
            : null;
        if (host != null || folder != null)
            PeepsAnalyticsSync.ApplyToFunnelJs(host, folder);
    }

    public static string ResolveTemplateDir()
    {
        string template = PlayerSettings.WebGL.template ?? "";
        if (template.StartsWith("PROJECT:"))
        {
            string name = template.Substring("PROJECT:".Length);
            if (!string.IsNullOrEmpty(name))
                return Path.Combine(Application.dataPath, "WebGLTemplates", name);
        }

        string bridge = Path.Combine(Application.dataPath, "WebGLTemplates", "Bridge");
        if (Directory.Exists(bridge))
            return bridge;

        return Path.Combine(Application.dataPath, "WebGLTemplates", "Bridge");
    }

    static HtmlPatchResult PatchIndexHtmlFile(string indexPath)
    {
        if (string.IsNullOrEmpty(indexPath) || !File.Exists(indexPath))
            return HtmlPatchResult.Failed;

        string html = File.ReadAllText(indexPath);
        if (Regex.IsMatch(html, @"<script[^>]+src\s*=\s*['""][^'""]*funnel\.js['""]", RegexOptions.IgnoreCase))
            return HtmlPatchResult.AlreadyConnected;

        const string tag = "        <script src=\"./funnel.js\"></script>";
        var head = new Regex("<head[^>]*>", RegexOptions.IgnoreCase);
        if (!head.IsMatch(html))
            return HtmlPatchResult.Failed;

        html = head.Replace(html, m => m.Value + "\n" + tag, 1);
        File.WriteAllText(indexPath, html);
        Debug.Log("[BetterAnalytics] Added funnel.js script tag to " + indexPath);
        return HtmlPatchResult.Patched;
    }

    static string PackageRoot()
    {
        var info = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(HtmlFunnelWebGLInstaller).Assembly);
        if (info != null && !string.IsNullOrEmpty(info.resolvedPath))
            return info.resolvedPath;
        return Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
    }
}

/// <summary>A WebGL build always ships the package's current funnel.js (keeps SERVER_HOST / GAME_FOLDER).</summary>
class HtmlFunnelBuildCheck : UnityEditor.Build.IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report)
    {
        if (report.summary.platform == BuildTarget.WebGL)
            HtmlFunnelWebGLInstaller.UpgradeTemplateIfOutdated();
    }
}
