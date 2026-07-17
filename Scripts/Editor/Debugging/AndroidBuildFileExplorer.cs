// File: Assets/Editor/AndroidBuildFileExplorer.cs
// Place this file in an Editor folder (e.g. Assets/Editor/)
// Provides an EditorWindow that analyzes which files are likely to be included in an Android build
// and displays them in a sortable/filterable table. Optionally can run an actual Android build to
// produce a BuildReport for the exact file list.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public class AndroidBuildFileExplorer : EditorWindow
{
    // Data model for each file shown in table
    private class FileEntry
    {
        public string displayName;     // filename
        public string assetPath;       // Unity project path (e.g., Assets/Textures/foo.png)
        public string typeName;        // Unity type (Texture2D, AudioClip, etc.) or file extension
        public long sizeInBytes;       // size from disk (best-effort)
        public string includedBy;      // optional, who referenced it (e.g., SceneName, Resources, StreamingAssets)
    }

    // UI / state
    private Vector2 scroll;
    private List<FileEntry> results = new List<FileEntry>();
    private string filterText = "";
    private bool showOnlyScenes = false;
    private bool includeResources = true;
    private bool includeStreamingAssets = true;
    private bool includePluginsAndroid = true;
    private bool includeScripts = false; // raw .cs files (not packaged, compiled into assemblies)
    private long totalBytes = 0;
    private enum SortColumn { Name, Type, Size, Path }
    private SortColumn sortColumn = SortColumn.Name;
    private bool sortAsc = true;
    private bool sortAscending = true;

    // Performance / pagination & caching
    private bool usePagination = true;
    private int[] pageSizeOptions = new[] { 50, 100, 200, 500, 1000 };
    private int pageSizeIndex = 2; // default -> 200 (index in pageSizeOptions)
    private int currentPage = 0;
    private Vector2 resultsScroll = Vector2.zero;

    // Cache formatted lines so we don't re-create strings each OnGUI
    private List<string> resultCache = new List<string>();
    private int resultCacheVersion = -1; // incremented when 'results' change
    private string lastFilterText = null; // used to detect filter changes

    private List<int> resultCacheIndices = new List<int>(); // maps cache index -> original results index

    // Per-row selection (independent from FileEntry internals)
    private HashSet<string> selectedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    private GUIStyle _monoStyle;

    // For performance: cached dependency calls
    private Dictionary<string, string[]> dependencyCache = new Dictionary<string, string[]>();

    [MenuItem("Window/Android Build File Explorer")]
    public static void OpenWindow()
    {
        var w = GetWindow<AndroidBuildFileExplorer>("Android Build Files");
        w.minSize = new Vector2(700, 300);
    }

    private void OnEnable()
    {
        results.Clear();
        dependencyCache.Clear();
    }

    private void OnGUI()
    {
        DrawToolbar();
        DrawFilters();

        GUILayout.Space(6);
        DrawTableHeader();
        //DrawTableRows();
        DrawResultsArea();

        GUILayout.Space(6);
        DrawFooter();
    }

    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        if (GUILayout.Button("Analyze", EditorStyles.toolbarButton))
        {
            AnalyzeProject();
        }

        if (GUILayout.Button("Create Build Report (real)", EditorStyles.toolbarButton))
        {
            CreateBuildReportReal();
        }

        // New button: load last build report by parsing Editor.log
        if (GUILayout.Button("Load Last BuildReport (Editor.log)", EditorStyles.toolbarButton))
        {
            LoadLastBuildReportFromEditorLog();
        }

        if (GUILayout.Button("Export CSV", EditorStyles.toolbarButton))
        {
            ExportCsv();
        }

        // New: Optimize Textures button (right next to Export CSV)
        if (GUILayout.Button("Optimize Textures", EditorStyles.toolbarButton))
        {
            var texturePaths = results
                .Where(r =>
                {
                    var t = (r.typeName ?? "");
                    var ext = Path.GetExtension(r.assetPath ?? "").ToLowerInvariant();
                    if (!string.IsNullOrEmpty(t) && t.IndexOf("Texture", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                    if (new[] { ".png", ".jpg", ".jpeg", ".tga", ".psd", ".bmp", ".tif", ".tiff" }.Contains(ext)) return true;
                    return false;
                })
                .Select(r => r.assetPath)
                .Where(p => !string.IsNullOrEmpty(p))
                .Distinct()
                .ToArray();

            if (texturePaths.Length == 0)
            {
                EditorUtility.DisplayDialog("No textures", "No textures found in the current build list to optimize.", "OK");
            }
            else
            {
                TextureOptimizerWindow.OpenWithAssets(texturePaths);
            }
        }

        GUILayout.FlexibleSpace();

        if (GUILayout.Button("Refresh", EditorStyles.toolbarButton))
        {
            Repaint();
        }

        EditorGUILayout.EndHorizontal();
    }

    private void DrawFilters()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
        filterText = EditorGUILayout.TextField("Filter (name/path):", filterText);

        includeResources = EditorGUILayout.ToggleLeft("Include Resources", includeResources, GUILayout.Width(140));
        includeStreamingAssets = EditorGUILayout.ToggleLeft("Include StreamingAssets", includeStreamingAssets, GUILayout.Width(170));
        includePluginsAndroid = EditorGUILayout.ToggleLeft("Include Plugins/Android", includePluginsAndroid, GUILayout.Width(180));
        includeScripts = EditorGUILayout.ToggleLeft("Include .cs files", includeScripts, GUILayout.Width(130));
        showOnlyScenes = EditorGUILayout.ToggleLeft("Only Scenes & Dependencies", showOnlyScenes, GUILayout.Width(190));

        EditorGUILayout.EndHorizontal();
    }

    private void DrawTableHeader()
    {
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Name", EditorStyles.boldLabel, GUILayout.Width(250)))
        {
            SortBy(SortColumn.Name);
        }
        if (GUILayout.Button("Type", EditorStyles.boldLabel, GUILayout.Width(130)))
        {
            SortBy(SortColumn.Type);
        }
        if (GUILayout.Button("Size", EditorStyles.boldLabel, GUILayout.Width(100)))
        {
            SortBy(SortColumn.Size);
        }
        if (GUILayout.Button("Path", EditorStyles.boldLabel))
        {
            SortBy(SortColumn.Path);
        }
        EditorGUILayout.EndHorizontal();

        // Separator
        GUILayout.Box(GUIContent.none, GUILayout.Height(1), GUILayout.ExpandWidth(true));
    }

    private void DrawTableRows()
    {
        scroll = EditorGUILayout.BeginScrollView(scroll);

        var visible = results.Where(e =>
            (string.IsNullOrEmpty(filterText) ||
             e.displayName.IndexOf(filterText, System.StringComparison.OrdinalIgnoreCase) >= 0 ||
             e.assetPath.IndexOf(filterText, System.StringComparison.OrdinalIgnoreCase) >= 0)
        );

        foreach (var e in visible)
        {
            EditorGUILayout.BeginHorizontal();

            // Name column
            if (GUILayout.Button(e.displayName, GUILayout.Width(250)))
            {
                // ping asset in Project window (if it exists)
                var obj = AssetDatabase.LoadMainAssetAtPath(e.assetPath);
                if (obj != null)
                    EditorGUIUtility.PingObject(obj);
                else if (!string.IsNullOrEmpty(e.assetPath) && File.Exists(GetAbsolutePath(e.assetPath)))
                {
                    // not an asset? still try to open folder
                    EditorUtility.RevealInFinder(GetAbsolutePath(e.assetPath));
                }
            }

            GUILayout.Label(e.typeName, GUILayout.Width(130));
            GUILayout.Label(FormatBytes(e.sizeInBytes), GUILayout.Width(100));
            EditorGUILayout.SelectableLabel(e.assetPath, GUILayout.Height(EditorGUIUtility.singleLineHeight));

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.EndScrollView();
    }

    private void DrawFooter()
    {
        GUILayout.BeginHorizontal(EditorStyles.helpBox);
        GUILayout.Label($"Items: {results.Count}", GUILayout.Width(120));
        GUILayout.Label($"Total size: {FormatBytes(totalBytes)}", GUILayout.Width(220));
        GUILayout.FlexibleSpace();
        GUILayout.Label("Analysis: best-effort. Use Create Build Report for exact packaging results.", EditorStyles.miniLabel);
        GUILayout.EndHorizontal();
    }

    private void SortBy(SortColumn col)
    {
        if (sortColumn == col)
        {
            sortAsc = !sortAsc;
        }
        else
        {
            sortAsc = true;
            sortColumn = col;
        }

        System.Comparison<FileEntry> comp = null;
        switch (sortColumn)
        {
            case SortColumn.Name:
                comp = (a, b) => string.Compare(a.displayName, b.displayName);
                break;
            case SortColumn.Type:
                comp = (a, b) => string.Compare(a.typeName, b.typeName);
                break;
            case SortColumn.Size:
                comp = (a, b) => a.sizeInBytes.CompareTo(b.sizeInBytes);
                break;
            case SortColumn.Path:
                comp = (a, b) => string.Compare(a.assetPath, b.assetPath);
                break;
        }

        if (comp != null)
        {
            results.Sort(comp);
            if (!sortAsc)
                results.Reverse();
        }
    }

    private void AnalyzeProject()
    {
        results.Clear();
        dependencyCache.Clear();
        totalBytes = 0;

        // 1) Scenes from Build Settings
        var scenePaths = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        HashSet<string> includedPaths = new HashSet<string>();

        if (scenePaths.Length == 0)
        {
            if (!showOnlyScenes)
            {
                // still proceed to include resources etc.
            }
            else
            {
                EditorUtility.DisplayDialog("No Scenes", "No enabled scenes found in Build Settings. Nothing to analyze in 'Only Scenes & Dependencies' mode.", "OK");
                return;
            }
        }

        foreach (var scenePath in scenePaths)
        {
            if (string.IsNullOrEmpty(scenePath))
                continue;

            AddDependenciesForPath(scenePath, includedPaths, $"Scene: {Path.GetFileName(scenePath)}");
        }

        // 2) Resources folders
        if (!showOnlyScenes && includeResources)
        {
            // Find all assets under Assets/**/Resources/
            var allGUIDs = AssetDatabase.FindAssets("", new[] { "Assets" });
            foreach (var guid in allGUIDs)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (path != null && path.Contains("/Resources/"))
                {
                    AddPath(path, includedPaths, "Resources");
                }
            }
        }

        // 3) StreamingAssets
        if (!showOnlyScenes && includeStreamingAssets)
        {
            string streamingRoot = "Assets/StreamingAssets";
            if (Directory.Exists(streamingRoot))
            {
                foreach (var file in Directory.GetFiles(streamingRoot, "*", SearchOption.AllDirectories))
                {
                    if (file.EndsWith(".meta")) continue;
                    string assetPath = GetUnityPathFromAbsolute(file);
                    AddPath(assetPath, includedPaths, "StreamingAssets");
                }
            }
        }

        // 4) Plugins/Android
        if (!showOnlyScenes && includePluginsAndroid)
        {
            string pluginsRoot = "Assets/Plugins/Android";
            if (Directory.Exists(pluginsRoot))
            {
                foreach (var file in Directory.GetFiles(pluginsRoot, "*", SearchOption.AllDirectories))
                {
                    if (file.EndsWith(".meta")) continue;
                    string assetPath = GetUnityPathFromAbsolute(file);
                    AddPath(assetPath, includedPaths, "Plugins/Android");
                }
            }
            // Also include Assets/Plugins/*.jar/.aar for general plugins
            string pluginRoot2 = "Assets/Plugins";
            if (Directory.Exists(pluginRoot2))
            {
                foreach (var file in Directory.GetFiles(pluginRoot2, "*", SearchOption.AllDirectories))
                {
                    if (file.EndsWith(".meta")) continue;
                    if (file.Contains("Plugins/Android")) continue; // already included
                    var ext = Path.GetExtension(file).ToLowerInvariant();
                    if (ext == ".jar" || ext == ".aar" || ext == ".so")
                    {
                        string assetPath = GetUnityPathFromAbsolute(file);
                        AddPath(assetPath, includedPaths, "Plugins");
                    }
                }
            }
        }

        // 5) Optionally include scripts (rarely required for packaging)
        if (!showOnlyScenes && includeScripts)
        {
            var scriptGUIDs = AssetDatabase.FindAssets("t:Script", new[] { "Assets" });
            foreach (var guid in scriptGUIDs)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                AddPath(path, includedPaths, "Scripts");
            }
        }

        // Build FileEntry list from includedPaths
        results = includedPaths.Select(p => CreateEntryForPath(p, includedPaths)).Where(e => e != null).ToList();

        // Compute total
        totalBytes = results.Sum(r => r.sizeInBytes);

        // Default sort
        SortBy(sortColumn);
    }

    private void AddDependenciesForPath(string assetPath, HashSet<string> includedPaths, string includedBy)
    {
        if (string.IsNullOrEmpty(assetPath))
            return;

        // Get dependencies recursively via AssetDatabase.GetDependencies
        string[] deps = GetDependenciesCached(assetPath);
        foreach (var dep in deps)
        {
            // Exclude meta files
            if (dep.EndsWith(".meta")) continue;

            // Exclude editor-only assemblies and editor assets
            if (IsEditorOnly(dep)) continue;

            // Optionally exclude raw .cs files (they are compiled)
            if (!includeScripts && dep.EndsWith(".cs")) continue;

            AddPath(dep, includedPaths, includedBy);
        }

        // Also include the scene file itself
        AddPath(assetPath, includedPaths, includedBy);
    }

    private string[] GetDependenciesCached(string assetPath)
    {
        if (dependencyCache.TryGetValue(assetPath, out var arr))
            return arr;

        var deps = AssetDatabase.GetDependencies(assetPath, true);
        dependencyCache[assetPath] = deps;
        return deps;
    }

    private void AddPath(string path, HashSet<string> includedPaths, string includedBy)
    {
        if (string.IsNullOrEmpty(path)) return;
        if (path.EndsWith(".meta")) return;

        includedPaths.Add(path);
        // We do not store includedBy on the set; it will be added in CreateEntryForPath (first encountered info)
        // This keeps includedPaths deduplicated.
    }

    private FileEntry CreateEntryForPath(string assetPath, HashSet<string> includedPaths)
    {
        if (string.IsNullOrEmpty(assetPath)) return null;

        var fileName = Path.GetFileName(assetPath);
        var type = AssetDatabase.GetMainAssetTypeAtPath(assetPath);
        string typeName = type != null ? type.Name : Path.GetExtension(assetPath);

        long size = 0;
        string absolute = GetAbsolutePath(assetPath);
        if (File.Exists(absolute))
        {
            try
            {
                var fi = new FileInfo(absolute);
                size = fi.Length;
            }
            catch { size = 0; }
        }
        else
        {
            // asset might be in a package or internal; try to get approximate size via AssetDatabase
            size = 0;
        }

        // For includedBy we try to detect semantic reasons:
        string includedBy = "";
        if (assetPath.Contains("/Resources/"))
            includedBy = "Resources";
        else if (assetPath.StartsWith("Assets/StreamingAssets"))
            includedBy = "StreamingAssets";
        else if (assetPath.StartsWith("Assets/Plugins"))
            includedBy = "Plugins";
        else
            includedBy = "Referenced";

        // Exclude .cs files by default from packaging list (they are compiled)
        if (!includeScripts && assetPath.EndsWith(".cs"))
            return null;

        return new FileEntry
        {
            displayName = fileName,
            assetPath = assetPath,
            typeName = typeName,
            sizeInBytes = size,
            includedBy = includedBy
        };
    }

    private string GetAbsolutePath(string unityPath)
    {
        if (string.IsNullOrEmpty(unityPath)) return unityPath;
        if (unityPath.StartsWith("Assets"))
        {
            return Path.Combine(Application.dataPath.Substring(0, Application.dataPath.Length - "Assets".Length), unityPath).Replace('\\', '/');
        }
        else if (unityPath.StartsWith("Packages"))
        {
            // Try to resolve via package cache or project packages folder
            // We attempt a naive resolution via Application.dataPath/../Packages
            var projectRoot = Application.dataPath.Substring(0, Application.dataPath.Length - "Assets".Length);
            var candidate = Path.Combine(projectRoot, unityPath).Replace('\\', '/');
            return candidate;
        }
        else
        {
            // Absolute or unsupported path; fallback
            return unityPath;
        }
    }

    private string GetUnityPathFromAbsolute(string absolutePath)
    {
        var projectRoot = Application.dataPath.Substring(0, Application.dataPath.Length - "Assets".Length).Replace('\\', '/');
        absolutePath = absolutePath.Replace('\\', '/');
        if (absolutePath.StartsWith(projectRoot))
        {
            var rel = absolutePath.Substring(projectRoot.Length);
            if (rel.StartsWith("/")) rel = rel.Substring(1);
            return rel;
        }
        // fallback
        return absolutePath;
    }

    private bool IsEditorOnly(string assetPath)
    {
        // Editor folder rule: any asset under a folder named "Editor" is editor-only
        var parts = assetPath.Split('/');
        return parts.Any(p => string.Equals(p, "Editor", System.StringComparison.OrdinalIgnoreCase) ||
                              string.Equals(p, "Editor Default Resources", System.StringComparison.OrdinalIgnoreCase));
    }

    private void ExportCsv()
    {
        if (results == null || results.Count == 0)
        {
            EditorUtility.DisplayDialog("No Data", "No results to export. Run Analyze first.", "OK");
            return;
        }

        string path = EditorUtility.SaveFilePanel("Export CSV", Application.dataPath, "android_build_files.csv", "csv");
        if (string.IsNullOrEmpty(path)) return;

        var sb = new StringBuilder();
        sb.AppendLine("Name,Type,SizeBytes,SizeFormatted,Path,IncludedBy");
        foreach (var e in results)
        {
            sb.Append('"'); sb.Append(e.displayName.Replace("\"", "\"\"")); sb.Append("\",");
            sb.Append('"'); sb.Append(e.typeName.Replace("\"", "\"\"")); sb.Append("\",");
            sb.Append(e.sizeInBytes); sb.Append(",");
            sb.Append('"'); sb.Append(FormatBytes(e.sizeInBytes)); sb.Append("\",");
            sb.Append('"'); sb.Append(e.assetPath.Replace("\"", "\"\"")); sb.Append("\",");
            sb.Append('"'); sb.Append(e.includedBy.Replace("\"", "\"\"")); sb.Append("\"\n");
        }

        try
        {
            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
            EditorUtility.RevealInFinder(path);
            EditorUtility.DisplayDialog("Export Complete", $"Exported {results.Count} rows to:\n{path}", "OK");
        }
        catch (System.Exception ex)
        {
            EditorUtility.DisplayDialog("Export Failed", ex.Message, "OK");
        }
    }

    // Fix for CS0426: The type name 'BuildPlayerOptions' does not exist in the type 'BuildPipeline'

    // The error occurs because `BuildPlayerOptions` is not a member of `BuildPipeline`. It is a standalone class in the `UnityEditor` namespace.
    // Update the code to use the correct type declaration.

    private void CreateBuildReportReal()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            if (!EditorUtility.DisplayDialog("Build Target",
                    "Active Build Target is not Android. Switch platform to Android before building?\n(You will be asked to switch platform.)",
                    "Switch and Continue", "Cancel"))
                return;

            // switch to Android  
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        }

        var outputPath = EditorUtility.SaveFilePanel("Build temporary APK/AAB to get BuildReport", Application.dataPath, "TempBuild.apk", "apk");
        if (string.IsNullOrEmpty(outputPath)) return;

        if (!EditorUtility.DisplayDialog("Confirm build", $"This will perform a player build to:\n{outputPath}\nIt can take time. Continue?", "Build", "Cancel"))
            return;

        // Gather scenes  
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0)
        {
            EditorUtility.DisplayDialog("No Scenes", "No enabled scenes in Build Settings. Cannot build.", "OK");
            return;
        }

        // Correct usage of BuildPlayerOptions  
        var bpo = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        // Execute build and capture report  
        var result = BuildPipeline.BuildPlayer(bpo);
        var report = result.summary;

        // Fix for CS0019: Operator '==' cannot be applied to operands of type 'BuildSummary' and '<null>'  
        if (report.result == BuildResult.Failed)
        {
            EditorUtility.DisplayDialog("Build failed", "Build failed and no report available.", "OK");
            return;
        }

        // Parse packed assets and files from report (depending on Unity version, BuildReport provides different fields)  
        results.Clear();
        totalBytes = 0;

        bool filled = TryFillFromBuildReport(result);

        if (!filled)
        {
            EditorUtility.DisplayDialog("Build Report", "Build completed but could not parse BuildReport entries for your Unity version. See console for report summary.", "OK");
            Debug.Log($"Build summary: {report.result} | {report.totalSize} bytes | {report.outputPath}");
        }
        else
        {
            EditorUtility.DisplayDialog("Build Report Ready", $"Build completed and parsed {results.Count} entries. Total size: {FormatBytes(totalBytes)}", "OK");
            Repaint();
        }
    }

    private void LoadLastBuildReportFromEditorLog()
    {
        string logPath = FindEditorLogPath();
        if (string.IsNullOrEmpty(logPath) || !File.Exists(logPath))
        {
            logPath = EditorUtility.OpenFilePanel("Select Editor.log to parse", !string.IsNullOrEmpty(logPath) ? Path.GetDirectoryName(logPath) : Application.dataPath, "log");
            if (string.IsNullOrEmpty(logPath))
                return;
        }

        string logText = "";
        try
        {
            logText = File.ReadAllText(logPath);
        }
        catch (System.Exception ex)
        {
            EditorUtility.DisplayDialog("Read Error", $"Could not read log file:\n{ex.Message}", "OK");

            logPath = EditorUtility.OpenFilePanel("Select Editor.log to parse", !string.IsNullOrEmpty(logPath) ? Path.GetDirectoryName(logPath) : Application.dataPath, "log");
            if (string.IsNullOrEmpty(logPath))
                return;
        }

        try
        {
            logText = File.ReadAllText(logPath);
        }
        catch (System.Exception ex)
        {
            EditorUtility.DisplayDialog("Read Error", $"Could not read log file:\n{ex.Message}", "OK");
            return;
        }

        if (TryParseEditorLogBuildSection(logText, out var entries, out var total))
        {
            results = entries;
            totalBytes = total;
            SortBy(sortColumn);
            Repaint();
            EditorUtility.DisplayDialog("Loaded BuildReport", $"Loaded {results.Count} entries from Editor.log\nTotal: {FormatBytes(totalBytes)}", "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("Parse Failed", "Could not find a usable build section in the Editor.log. Try selecting the log manually or create a new build.", "OK");
        }
    }

    private string FindEditorLogPath()
    {
        // Try common locations for Editor.log on different OSes
        try
        {
            // Windows: %LOCALAPPDATA%\Unity\Editor\Editor.log
            var localAppData = System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData);
            var winPath = Path.Combine(localAppData, "Unity", "Editor", "Editor.log");
            if (File.Exists(winPath)) return winPath;

            // macOS: ~/Library/Logs/Unity/Editor.log
            var home = System.Environment.GetFolderPath(System.Environment.SpecialFolder.Personal);
            var macPath = Path.Combine(home, "Library", "Logs", "Unity", "Editor.log");
            if (File.Exists(macPath)) return macPath;

            // Linux common: ~/.config/unity3d/Editor.log or ~/.config/unity3d/<editor>/Editor.log
            var linuxPath1 = Path.Combine(home, ".config", "unity3d", "Editor.log");
            if (File.Exists(linuxPath1)) return linuxPath1;
            var linuxPath2 = Path.Combine(home, ".config", "unity3d", "Editor", "Editor.log");
            if (File.Exists(linuxPath2)) return linuxPath2;

            // Unity Hub or package variations: try to locate any Editor.log under LocalAppData/Unity or Logs
            var possible = new[]
            {
            Path.Combine(localAppData, "Unity", "Editor", "Editor.log"),
            Path.Combine(home, "Library", "Logs", "Unity", "Editor.log"),
            Path.Combine(home, ".config", "unity3d", "Editor.log")
        };
            foreach (var p in possible)
                if (!string.IsNullOrEmpty(p) && File.Exists(p)) return p;
        }
        catch { /* ignore exceptions while probing */ }

        return null;
    }

    private bool TryParseEditorLogBuildSection(string logText, out List<FileEntry> outEntries, out long outTotal)
    {
        outEntries = new List<FileEntry>();
        outTotal = 0;

        if (string.IsNullOrEmpty(logText))
            return false;

        // Find last occurrence of "Used Assets and files" (handle slight variants)
        int idx = logText.LastIndexOf("Used Assets and files from the Resources folder", System.StringComparison.OrdinalIgnoreCase);
        if (idx < 0)
            idx = logText.LastIndexOf("Used Assets and files:", System.StringComparison.OrdinalIgnoreCase);
        if (idx < 0)
            idx = logText.LastIndexOf("Used Assets and files", System.StringComparison.OrdinalIgnoreCase);
        if (idx < 0)
            return false; // can't find section

        // Extract block starting at index and collect sane number of lines
        var substring = logText.Substring(idx);
        var lines = substring.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);

        // Gather the block lines until we hit a terminator (separator, "Unloading", "Build Finished", etc.)
        var blockLines = new List<string>();
        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i].TrimEnd();
            // stop on separators or common log markers
            if (line.StartsWith("---") || line.StartsWith("Unloading ", System.StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("Build Finished", System.StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("DisplayProgressNotification", System.StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("Total:", System.StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            // skip header line that repeats the heading text
            if (i == 0 && line.IndexOf("Used Assets and files", System.StringComparison.OrdinalIgnoreCase) >= 0)
                continue;

            // add non-empty
            if (!string.IsNullOrWhiteSpace(line))
                blockLines.Add(line);
        }

        if (blockLines.Count == 0)
            return false;

        // Regex to parse lines like:
        // " 5.9 mb\t 0.4% Assets/Shift ... Background Basic.png"
        var fileLineRegex = new Regex(@"^\s*([\d\.,]+)\s*(B|KB|MB|GB|b|kb|mb|gb)\s*(?:\t|\s+)\s*([\d\.,]+)\s*%\s+(.+)$", RegexOptions.IgnoreCase);
        long parsedTotal = 0;

        foreach (var raw in blockLines)
        {
            var m = fileLineRegex.Match(raw);
            if (!m.Success) continue;

            var numberStr = m.Groups[1].Value.Trim();
            var unitStr = m.Groups[2].Value.Trim().ToUpperInvariant();
            var percentStr = m.Groups[3].Value.Trim(); // not currently used, but could be stored
            var pathStr = m.Groups[4].Value.Trim();

            // Keep only the path portion (some lines may have trailing annotations; keep full captured group)
            // Accept only entries that look like asset paths or package/library entries
            if (!(pathStr.StartsWith("Assets/") || pathStr.StartsWith("Packages/") || pathStr.StartsWith("Library/") || pathStr.IndexOf("Resources", StringComparison.OrdinalIgnoreCase) >= 0))
                continue;

            // Normalize decimal separator to invariant
            numberStr = numberStr.Replace(",", ".");
            if (!double.TryParse(numberStr, NumberStyles.Float, CultureInfo.InvariantCulture, out double numberVal))
                continue;

            long bytes = 0;
            switch (unitStr)
            {
                case "B": bytes = (long)numberVal; break;
                case "KB": bytes = (long)(numberVal * 1024.0); break;
                case "MB": bytes = (long)(numberVal * 1024.0 * 1024.0); break;
                case "GB": bytes = (long)(numberVal * 1024.0 * 1024.0 * 1024.0); break;
                default: bytes = (long)numberVal; break;
            }

            var entry = new FileEntry
            {
                displayName = Path.GetFileName(pathStr),
                assetPath = pathStr,
                typeName = Path.GetExtension(pathStr),
                sizeInBytes = bytes,
                includedBy = "Editor.log"
            };

            outEntries.Add(entry);
            parsedTotal += bytes;
        }

        // If we found per-file entries, return them
        if (outEntries.Count > 0)
        {
            outTotal = parsedTotal;
            return true;
        }

        // Otherwise attempt to parse summary numbers (Total User Assets and Complete build size)
        long totalUserAssetsBytes = 0;
        long completeBuildBytes = 0;

        // Patterns like: "Total User Assets      388.2 mb   100.0%"
        var totalUserRegex = new Regex(@"^\s*Total User Assets\s+([\d\.,]+)\s*(B|KB|MB|GB)\b", RegexOptions.IgnoreCase | RegexOptions.Multiline);
        var completeBuildRegex = new Regex(@"^\s*Complete build size\s+([\d\.,]+)\s*(B|KB|MB|GB)\b", RegexOptions.IgnoreCase | RegexOptions.Multiline);

        var mTotalUser = totalUserRegex.Match(substring);
        if (mTotalUser.Success)
        {
            var n = mTotalUser.Groups[1].Value.Replace(",", "."); double.TryParse(n, NumberStyles.Float, CultureInfo.InvariantCulture, out double val);
            var unit = mTotalUser.Groups[2].Value.ToUpperInvariant();
            switch (unit)
            {
                case "B": totalUserAssetsBytes = (long)val; break;
                case "KB": totalUserAssetsBytes = (long)(val * 1024.0); break;
                case "MB": totalUserAssetsBytes = (long)(val * 1024.0 * 1024.0); break;
                case "GB": totalUserAssetsBytes = (long)(val * 1024.0 * 1024.0 * 1024.0); break;
            }
        }

        var mComplete = completeBuildRegex.Match(substring);
        if (mComplete.Success)
        {
            var n = mComplete.Groups[1].Value.Replace(",", "."); double.TryParse(n, NumberStyles.Float, CultureInfo.InvariantCulture, out double val);
            var unit = mComplete.Groups[2].Value.ToUpperInvariant();
            switch (unit)
            {
                case "B": completeBuildBytes = (long)val; break;
                case "KB": completeBuildBytes = (long)(val * 1024.0); break;
                case "MB": completeBuildBytes = (long)(val * 1024.0 * 1024.0); break;
                case "GB": completeBuildBytes = (long)(val * 1024.0 * 1024.0 * 1024.0); break;
            }
        }

        // If we were able to parse at least one of the summary values, create aggregate entries
        if (totalUserAssetsBytes > 0 || completeBuildBytes > 0)
        {
            if (totalUserAssetsBytes > 0)
            {
                outEntries.Add(new FileEntry
                {
                    displayName = "Total User Assets",
                    assetPath = "BuildSummary:TotalUserAssets",
                    typeName = "Summary",
                    sizeInBytes = totalUserAssetsBytes,
                    includedBy = "Editor.log.summary"
                });
                outTotal += totalUserAssetsBytes;
            }

            if (completeBuildBytes > 0)
            {
                outEntries.Add(new FileEntry
                {
                    displayName = "Complete build size",
                    assetPath = "BuildSummary:CompleteBuild",
                    typeName = "Summary",
                    sizeInBytes = completeBuildBytes,
                    includedBy = "Editor.log.summary"
                });
                // Optionally include completeBuildBytes in total; here we set total to totalUserAssets if available, else completeBuild
                if (outTotal == 0) outTotal = completeBuildBytes;
            }

            return outEntries.Count > 0;
        }

        return false;
    }

    // Helper: safe reflection getter that won't throw into the caller
    private object SafeGetPropertyValue(object obj, System.Type type, string propName)
    {
        try
        {
            if (obj == null || type == null) return null;
            var prop = type.GetProperty(propName);
            if (prop == null) return null;
            return prop.GetValue(obj, null);
        }
        catch (System.Reflection.TargetInvocationException tie)
        {
            Debug.LogWarning($"BuildReport property '{propName}' getter threw: {tie.InnerException?.Message ?? tie.Message}");
            return null;
        }
        catch (System.NotSupportedException nse)
        {
            Debug.LogWarning($"BuildReport property '{propName}' getter NotSupportedException: {nse.Message}");
            return null;
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"Failed to read BuildReport property '{propName}': {ex.Message}");
            return null;
        }
    }

    private bool TryFillFromBuildReport(UnityEditor.Build.Reporting.BuildReport report)
    {
        results.Clear();
        totalBytes = 0;

        if (report == null)
        {
            Debug.LogWarning("BuildReport is null.");
            return false;
        }

        var reportType = typeof(UnityEditor.Build.Reporting.BuildReport);

        // 1) Try "files" property
        var filesProp = reportType.GetProperty("files");
        if (filesProp != null)
        {
            object filesObj = null;
            try
            {
                filesObj = filesProp.GetValue(report, null);
            }
            catch (System.Reflection.TargetInvocationException tie)
            {
                Debug.LogWarning($"BuildReport.files getter threw: {tie.InnerException?.Message ?? tie.Message}. Falling back to other properties.");
                filesObj = null;
            }
            catch (System.NotSupportedException nse)
            {
                Debug.LogWarning($"BuildReport.files getter NotSupportedException: {nse.Message}. Falling back.");
                filesObj = null;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"Unexpected exception reading BuildReport.files: {ex.Message}");
                filesObj = null;
            }

            if (filesObj is System.Collections.IEnumerable filesEnumerable)
            {
                foreach (var f in filesEnumerable)
                {
                    if (f == null) continue;
                    var fType = f.GetType();

                    string filename = null;
                    long size = 0;

                    var tryName = SafeGetPropertyValue(f, fType, "filename") ??
                                  SafeGetPropertyValue(f, fType, "fileName") ??
                                  SafeGetPropertyValue(f, fType, "name") ??
                                  SafeGetPropertyValue(f, fType, "path");

                    if (tryName != null) filename = tryName.ToString();

                    var trySize = SafeGetPropertyValue(f, fType, "size") ??
                                  SafeGetPropertyValue(f, fType, "fileSize") ??
                                  SafeGetPropertyValue(f, fType, "uncompressedSize");

                    if (trySize is long) size = (long)trySize;
                    else if (trySize is int) size = (int)trySize;
                    else if (trySize is uint) size = (uint)trySize;
                    else if (trySize != null) long.TryParse(trySize.ToString(), out size);

                    if (string.IsNullOrEmpty(filename))
                        filename = "<unknown>";

                    var entry = new FileEntry
                    {
                        displayName = Path.GetFileName(filename),
                        assetPath = filename,
                        typeName = Path.GetExtension(filename),
                        sizeInBytes = size,
                        includedBy = "BuildReport.files"
                    };
                    results.Add(entry);
                    totalBytes += size;
                }

                if (results.Count > 0)
                {
                    SortBy(sortColumn);
                    return true;
                }
            }
        }

        // 2) Try "packedAssets" property
        var packedProp = reportType.GetProperty("packedAssets");
        if (packedProp != null)
        {
            object packedObj = null;
            try
            {
                packedObj = packedProp.GetValue(report, null);
            }
            catch (System.Reflection.TargetInvocationException tie)
            {
                Debug.LogWarning($"BuildReport.packedAssets getter threw: {tie.InnerException?.Message ?? tie.Message}. Falling back.");
                packedObj = null;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"Failed to read BuildReport.packedAssets: {ex.Message}");
                packedObj = null;
            }

            if (packedObj is System.Collections.IEnumerable packedEnum)
            {
                foreach (var p in packedEnum)
                {
                    if (p == null) continue;
                    var pType = p.GetType();

                    string name = null;
                    long size = 0;

                    var tryName = SafeGetPropertyValue(p, pType, "name") ??
                                  SafeGetPropertyValue(p, pType, "identifier") ??
                                  SafeGetPropertyValue(p, pType, "assetName");

                    if (tryName != null) name = tryName.ToString();

                    var trySize = SafeGetPropertyValue(p, pType, "size") ??
                                  SafeGetPropertyValue(p, pType, "totalSize");

                    if (trySize is long) size = (long)trySize;
                    else if (trySize is int) size = (int)trySize;
                    else if (trySize != null) long.TryParse(trySize.ToString(), out size);

                    if (string.IsNullOrEmpty(name)) name = "<packedAsset>";

                    var entry = new FileEntry
                    {
                        displayName = Path.GetFileName(name),
                        assetPath = name,
                        typeName = Path.GetExtension(name),
                        sizeInBytes = size,
                        includedBy = "BuildReport.packedAssets"
                    };
                    results.Add(entry);
                    totalBytes += size;
                }

                if (results.Count > 0)
                {
                    SortBy(sortColumn);
                    return true;
                }
            }
        }

        // 3) Fallback: use summary.totalSize (if available) to create an aggregate entry.
        try
        {
            // Box the summary (value type -> object) to avoid null-comparison issues.
            object summaryBoxed = null;
            try
            {
                // report.summary exists on most Unity versions; box it
                summaryBoxed = (object)report.summary;
            }
            catch
            {
                summaryBoxed = null;
            }

            long totalSizeFromSummary = 0;
            string outputPath = "BuildOutput";

            if (summaryBoxed != null)
            {
                var summaryType = summaryBoxed.GetType();
                var totalSizeObj = SafeGetPropertyValue(summaryBoxed, summaryType, "totalSize");
                if (totalSizeObj is long) totalSizeFromSummary = (long)totalSizeObj;
                else if (totalSizeObj is int) totalSizeFromSummary = (int)totalSizeObj;
                else if (totalSizeObj != null) long.TryParse(totalSizeObj.ToString(), out totalSizeFromSummary);

                var outObj = SafeGetPropertyValue(summaryBoxed, summaryType, "outputPath") ??
                             SafeGetPropertyValue(summaryBoxed, summaryType, "buildPath") ??
                             SafeGetPropertyValue(summaryBoxed, summaryType, "outputPathName");
                if (outObj != null) outputPath = outObj.ToString();
            }

            // Create an aggregate entry so the window still shows useful data
            var aggEntry = new FileEntry
            {
                displayName = "Build (total)",
                assetPath = outputPath,
                typeName = "BuildSummary",
                sizeInBytes = totalSizeFromSummary,
                includedBy = "BuildReport.summary"
            };
            results.Add(aggEntry);
            totalBytes = totalSizeFromSummary;

            SortBy(sortColumn);
            Debug.LogWarning("BuildReport did not expose file-level entries on this Unity version/context. Showing aggregate summary instead.");
            return true;
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"Failed to read BuildReport summary: {ex.Message}");
        }

        // Couldn't parse anything useful
        Debug.LogWarning("Unable to parse file-level BuildReport information on this Unity version/context.");
        return false;
    }

    private void EnsureResultCache()
    {
        if (results == null) results = new List<FileEntry>();

        int version = results.Count;
        if (resultCacheVersion == version && lastFilterText == filterText)
            return;

        resultCache.Clear();
        resultCacheIndices.Clear();

        // Collect indices of entries that match filter
        var indices = new List<int>(results.Count);
        if (string.IsNullOrEmpty(filterText))
        {
            for (int i = 0; i < results.Count; i++) indices.Add(i);
        }
        else
        {
            for (int i = 0; i < results.Count; i++)
            {
                var e = results[i];
                if (IsEntryMatchingFilter(e, filterText)) indices.Add(i);
            }
        }

        // Sort indices according to sortColumn / sortAscending
        indices.Sort((a, b) =>
        {
            var ea = results[a];
            var eb = results[b];

            int cmp = 0;
            switch (sortColumn)
            {
                case SortColumn.Name:
                    cmp = string.Compare(ea?.displayName ?? Path.GetFileName(ea?.assetPath ?? ""), eb?.displayName ?? Path.GetFileName(eb?.assetPath ?? ""), StringComparison.OrdinalIgnoreCase);
                    break;
                case SortColumn.Size:
                    var sa = ea?.sizeInBytes ?? 0L;
                    var sb = eb?.sizeInBytes ?? 0L;
                    cmp = sa.CompareTo(sb);
                    break;
                case SortColumn.Type:
                    cmp = string.Compare(ea?.typeName ?? "", eb?.typeName ?? "", StringComparison.OrdinalIgnoreCase);
                    break;
                case SortColumn.Path:
                    cmp = string.Compare(ea?.assetPath ?? "", eb?.assetPath ?? "", StringComparison.OrdinalIgnoreCase);
                    break;
            }

            return sortAscending ? cmp : -cmp;
        });

        // Build the cache strings + index mapping using the sorted result indices
        for (int i = 0; i < indices.Count; i++)
        {
            int origIndex = indices[i];
            var e = results[origIndex];
            resultCacheIndices.Add(origIndex);
            resultCache.Add(FormatCacheLine(e, origIndex));
        }

        resultCacheVersion = version;
        lastFilterText = filterText;
    }

    private void DrawResultsArea()
    {
        EnsureResultCache();

        EditorGUILayout.BeginVertical(GUI.skin.box);

        // Top controls: pagination toggle, filter, page size
        EditorGUILayout.BeginHorizontal();
        usePagination = EditorGUILayout.ToggleLeft("Use Pagination", usePagination, GUILayout.Width(140));

        GUILayout.Label("Filter:", GUILayout.Width(40));
        string newFilter = EditorGUILayout.TextField(filterText);
        if (newFilter != filterText)
        {
            filterText = newFilter;
            resultCacheVersion = -1;
        }

        GUILayout.FlexibleSpace();

        EditorGUI.BeginDisabledGroup(!usePagination);
        int newPageSizeIndex = EditorGUILayout.Popup("Page Size", pageSizeIndex, pageSizeOptions.Select(x => x.ToString()).ToArray(), GUILayout.Width(200));
        if (newPageSizeIndex != pageSizeIndex)
        {
            pageSizeIndex = newPageSizeIndex;
            currentPage = 0;
        }
        EditorGUI.EndDisabledGroup();

        EditorGUILayout.EndHorizontal();

        // Quick actions
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Select All on Page")) SelectAllOnPage(true);
        if (GUILayout.Button("Clear Selection on Page")) SelectAllOnPage(false);
        if (GUILayout.Button("Refresh Cache")) { resultCacheVersion = -1; EnsureResultCache(); }
        GUILayout.FlexibleSpace();
        EditorGUILayout.EndHorizontal();

        // Pagination info and navigation (above headers)
        int totalCount = resultCache.Count;
        if (usePagination)
        {
            int pageSize = pageSizeOptions[Mathf.Clamp(pageSizeIndex, 0, pageSizeOptions.Length - 1)];
            int totalPages = Mathf.Max(1, Mathf.CeilToInt((float)totalCount / pageSize));
            currentPage = Mathf.Clamp(currentPage, 0, totalPages - 1);

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label($"Results: {totalCount}", GUILayout.Width(120));
            GUILayout.Label($"Page: {currentPage + 1}/{totalPages}", GUILayout.Width(100));
            if (GUILayout.Button("<< Prev", GUILayout.Width(70))) { currentPage = Mathf.Max(0, currentPage - 1); resultsScroll = Vector2.zero; }
            if (GUILayout.Button("Next >>", GUILayout.Width(70))) { currentPage = Mathf.Min(totalPages - 1, currentPage + 1); resultsScroll = Vector2.zero; }
            GUILayout.FlexibleSpace();
            int jumpTo = EditorGUILayout.IntField("Go to page", currentPage + 1, GUILayout.Width(120));
            if (jumpTo < 1) jumpTo = 1;
            if (jumpTo > totalPages) jumpTo = totalPages;
            if (jumpTo - 1 != currentPage) { currentPage = jumpTo - 1; resultsScroll = Vector2.zero; }
            EditorGUILayout.EndHorizontal();
        }
        else
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label($"Results: {totalCount}", GUILayout.Width(120));
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }

        // Column headers (clickable to sort) - placed immediately above the list
        EditorGUILayout.BeginHorizontal(EditorStyles.boldLabel);
        GUILayout.Space(4); // left padding for checkbox column

        // Checkbox header placeholder
        GUILayout.Label("", GUILayout.Width(20));

        // Name header
        if (GUILayout.Button(HeaderLabelWithSort("Name", SortColumn.Name), GUILayout.Width(260)))
        {
            if (sortColumn == SortColumn.Name) sortAscending = !sortAscending;
            else { sortColumn = SortColumn.Name; sortAscending = true; }
            resultCacheVersion = -1;
            currentPage = 0;
        }

        // Size header
        if (GUILayout.Button(HeaderLabelWithSort("Size", SortColumn.Size), GUILayout.Width(90)))
        {
            if (sortColumn == SortColumn.Size) sortAscending = !sortAscending;
            else { sortColumn = SortColumn.Size; sortAscending = true; }
            resultCacheVersion = -1;
            currentPage = 0;
        }

        // Type header
        if (GUILayout.Button(HeaderLabelWithSort("Type", SortColumn.Type), GUILayout.Width(110)))
        {
            if (sortColumn == SortColumn.Type) sortAscending = !sortAscending;
            else { sortColumn = SortColumn.Type; sortAscending = true; }
            resultCacheVersion = -1;
            currentPage = 0;
        }

        // Path header (fill remaining)
        if (GUILayout.Button(HeaderLabelWithSort("Path", SortColumn.Path)))
        {
            if (sortColumn == SortColumn.Path) sortAscending = !sortAscending;
            else { sortColumn = SortColumn.Path; sortAscending = true; }
            resultCacheVersion = -1;
            currentPage = 0;
        }

        EditorGUILayout.EndHorizontal();
        GUILayout.Box(GUIContent.none, GUILayout.Height(1), GUILayout.ExpandWidth(true));

        // The list itself
        if (usePagination)
        {
            int pageSize = pageSizeOptions[Mathf.Clamp(pageSizeIndex, 0, pageSizeOptions.Length - 1)];
            int startIndex = currentPage * pageSize;
            int endIndex = Mathf.Min(startIndex + pageSize, totalCount);

            int visibleRowCount = Mathf.Max(1, endIndex - startIndex);
            float height = Mathf.Min(600, visibleRowCount * (EditorGUIUtility.singleLineHeight + 4) + 10);

            resultsScroll = EditorGUILayout.BeginScrollView(resultsScroll, GUILayout.Height(height));
            for (int i = startIndex; i < endIndex; i++)
            {
                DrawResultRowFromCache(i);
            }
            EditorGUILayout.EndScrollView();
        }
        else
        {
            int visibleRowCount = Mathf.Max(1, totalCount);
            float height = Mathf.Min(800, visibleRowCount * (EditorGUIUtility.singleLineHeight + 4) + 10);

            resultsScroll = EditorGUILayout.BeginScrollView(resultsScroll, GUILayout.Height(height));
            for (int i = 0; i < totalCount; i++)
            {
                DrawResultRowFromCache(i);
            }
            EditorGUILayout.EndScrollView();
        }

        // Footer: totals (Total Files, Overall Size, Selected count)
        long overallSize = 0;
        try { overallSize = results.Sum(r => r?.sizeInBytes ?? 0L); } catch { overallSize = 0; }
        int totalFiles = results?.Count ?? 0;
        int selectedCount = selectedPaths.Count;

        EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
        GUILayout.Label($"Total Files: {totalFiles}", GUILayout.Width(140));
        GUILayout.Label($"Total Size: {FormatBytes(overallSize)}", GUILayout.Width(200));
        GUILayout.Label($"Selected: {selectedCount}", GUILayout.Width(120));
        GUILayout.FlexibleSpace();
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.EndVertical();
    }

    private string HeaderLabelWithSort(string label, SortColumn col)
    {
        if (sortColumn != col) return label;
        return sortAscending ? $"{label} ▲" : $"{label} ▼";
    }

    private void DrawResultRowFromCache(int cacheIndex)
    {
        if (_monoStyle == null)
        {
            _monoStyle = new GUIStyle(EditorStyles.label);
            _monoStyle.font = EditorStyles.miniLabel.font;
            _monoStyle.fontSize = 11;
            _monoStyle.richText = false;
        }

        if (cacheIndex < 0 || cacheIndex >= resultCache.Count) return;

        int originalIndex = resultCacheIndices[cacheIndex];
        FileEntry e = null;
        if (originalIndex >= 0 && originalIndex < results.Count) e = results[originalIndex];

        EditorGUILayout.BeginHorizontal();

        // Selection checkbox (uses assetPath as key)
        bool isSelected = false;
        string key = e?.assetPath ?? $"__idx_{originalIndex}";
        if (selectedPaths.Contains(key)) isSelected = true;
        bool newSel = EditorGUILayout.Toggle(isSelected, GUILayout.Width(18));
        if (newSel != isSelected)
        {
            if (newSel) selectedPaths.Add(key);
            else selectedPaths.Remove(key);
        }

        // Name (clickable)
        string name = e?.displayName ?? Path.GetFileName(e?.assetPath ?? "");
        if (GUILayout.Button(name, GUILayout.Width(260)))
        {
            if (e != null && !string.IsNullOrEmpty(e.assetPath))
            {
                var obj = AssetDatabase.LoadMainAssetAtPath(e.assetPath);
                if (obj != null) EditorGUIUtility.PingObject(obj);
            }
        }

        // Size
        GUILayout.Label(FormatBytes(e?.sizeInBytes ?? 0), GUILayout.Width(90));

        // Type
        GUILayout.Label(e?.typeName ?? "", GUILayout.Width(110));

        // Path (selectable), use small height line
        EditorGUILayout.SelectableLabel(e?.assetPath ?? "", GUILayout.Height(EditorGUIUtility.singleLineHeight));

        GUILayout.FlexibleSpace();

        // Quick buttons
        if (e != null && !string.IsNullOrEmpty(e.assetPath))
        {
            if (GUILayout.Button("Ping", GUILayout.Width(50)))
            {
                var obj = AssetDatabase.LoadMainAssetAtPath(e.assetPath);
                if (obj != null) EditorGUIUtility.PingObject(obj);
            }
            if (GUILayout.Button("Show", GUILayout.Width(50)))
            {
                EditorUtility.RevealInFinder(GetAbsolutePath(e.assetPath));
            }
        }
        else
        {
            GUILayout.Space(110);
        }

        EditorGUILayout.EndHorizontal();
    }

    private void SelectAllOnPage(bool select)
    {
        EnsureResultCache();
        int totalCount = resultCache.Count;
        int pageSize = pageSizeOptions[Mathf.Clamp(pageSizeIndex, 0, pageSizeOptions.Length - 1)];
        if (!usePagination)
        {
            for (int i = 0; i < totalCount; i++)
                SetResultSelectedFromCacheIndex(i, select);
        }
        else
        {
            int startIndex = currentPage * pageSize;
            int endIndex = Mathf.Min(startIndex + pageSize, totalCount);
            for (int i = startIndex; i < endIndex; i++)
                SetResultSelectedFromCacheIndex(i, select);
        }
    }

    private void SetResultSelectedFromCacheIndex(int cacheIndex, bool select)
    {
        if (cacheIndex < 0 || cacheIndex >= resultCache.Count) return;
        int originalIndex = resultCacheIndices[cacheIndex];
        if (originalIndex < 0 || originalIndex >= results.Count) return;
        var e = results[originalIndex];
        string key = e?.assetPath ?? $"__idx_{originalIndex}";
        if (select) selectedPaths.Add(key);
        else selectedPaths.Remove(key);
    }

    private string[] GetTexturePathsFromResults()
    {
        if (results == null || results.Count == 0)
            return new string[0];

        var exts = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".tga", ".psd", ".bmp", ".tif", ".tiff", ".gif" };

        var texturePaths = results
            .Where(r =>
            {
                if (r == null) return false;
                var path = r.assetPath ?? "";
                if (string.IsNullOrEmpty(path)) return false;

                var ext = System.IO.Path.GetExtension(path).ToLowerInvariant();
                if (exts.Contains(ext)) return true;

                var t = (r.typeName ?? "");
                if (!string.IsNullOrEmpty(t) && t.IndexOf("Texture", StringComparison.OrdinalIgnoreCase) >= 0) return true;

                return false;
            })
            .Select(r => r.assetPath)
            .Where(p => !string.IsNullOrEmpty(p))
            .Distinct()
            .ToArray();

        return texturePaths;
    }

    private bool IsEntryMatchingFilter(FileEntry e, string f)
    {
        if (string.IsNullOrEmpty(f)) return true;
        if (e == null) return false;
        if (!string.IsNullOrEmpty(e.displayName) && e.displayName.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if (!string.IsNullOrEmpty(e.assetPath) && e.assetPath.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if (!string.IsNullOrEmpty(e.typeName) && e.typeName.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    private string FormatCacheLine(FileEntry e, int index)
    {
        // Keep cached string small but useful:
        // "[index]  <size>   <type>   <displayName>   <path>"
        var sizeStr = FormatBytes(e?.sizeInBytes ?? 0);
        var typeStr = string.IsNullOrEmpty(e?.typeName) ? "" : e.typeName;
        var name = e?.displayName ?? Path.GetFileName(e?.assetPath ?? "");
        var path = e?.assetPath ?? "";
        return $"[{index}] {sizeStr}\t{typeStr}\t{name}\t{path}";
    }

    // lightweight Bytes formatting to use in cache (if you already have one, reuse it)
    private string FormatBytes(long b)
    {
        if (b < 1024) return b + " B";
        if (b < 1024 * 1024) return (b / 1024f).ToString("F2") + " KB";
        if (b < 1024 * 1024 * 1024) return (b / (1024f * 1024f)).ToString("F2") + " MB";
        return (b / (1024f * 1024f * 1024f)).ToString("F2") + " GB";
    }
}