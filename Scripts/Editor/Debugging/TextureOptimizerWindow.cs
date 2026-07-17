// File: Assets/Editor/TextureOptimizerWindow.cs
// Texture optimizer editor window with persistent options, per-item and batch apply,
// persistent JSON backup, restore functionality, and performance improvements
// (pagination + cached index list + selection HashSet).
//
// Place in an Editor folder (e.g. Assets/Editor/)

using UnityEngine;
using UnityEditor;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

public class TextureOptimizerWindow : EditorWindow
{
    // Persistent prefs keys
    private const string PrefBackupFolder = "TextureOptimizer_BackupFolder";
    private const string PrefLastBackupFile = "TextureOptimizer_LastBackupFile";
    private const string PrefLastOptions = "TextureOptimizer_LastOptionsJson";

    // Serializable optimization options used by the optimizer window
    [Serializable]
    public class TextureOptimizationOptions
    {
        public int maxSize = 1024;
        public TextureImporterCompression compression = TextureImporterCompression.Compressed;
        public bool crunched = true;
        public int compressionQuality = 50; // 0..100

        // Additional options that reduce size / change import behaviour
        public bool generateMipMaps = false;
        public bool sRGB = true;
        public FilterMode filterMode = FilterMode.Bilinear;
        public TextureWrapMode wrapMode = TextureWrapMode.Repeat;
        public TextureImporterNPOTScale npotScale = TextureImporterNPOTScale.ToNearest;

        // Android override: if set, optimizer will attempt to set Android platform format to this value
        public bool overrideAndroidFormat = false;
        public string androidFormatName = "Automatic";
    }

    // Serializable surrogate for platform settings
    [Serializable]
    private class SerializablePlatformSettings
    {
        public string name;
        public bool overridden;
        public int maxTextureSize;
        public int format; // TextureImporterFormat as int (if available)
        public int compressionQuality;
    }

    // Snapshot of importer settings we save so we can restore later
    [Serializable]
    private class OriginalSettings
    {
        public int maxTextureSize;
        public int textureCompression; // TextureImporterCompression as int
        public bool crunchedCompression;
        public int compressionQuality;
        public bool mipmapEnabled;
        public bool srgbTexture;
        public int filterMode; // as int
        public int wrapMode; // as int
        public TextureImporterNPOTScale npotScale;

        public bool hasAndroidPlatform = false;
        public SerializablePlatformSettings androidPlatform;
    }

    [Serializable]
    private class BackupContainer
    {
        public string projectPath;
        public string createdUtc;
        public List<BackupEntry> entries = new List<BackupEntry>();
    }

    [Serializable]
    private class BackupEntry
    {
        public string assetPath;
        public OriginalSettings settings;
    }

    private class TextureItem
    {
        public bool selected;
        public string assetPath;
        public string displayName;
        public long diskSizeBytes;
        public TextureImporter importer; // cached importer
        public int currentMaxSize;
        public TextureImporterCompression currentCompression;
        public bool currentCrunched;
        public int currentCompressionQuality;
    }

    // UI & data
    private Vector2 scroll;
    private List<TextureItem> items = new List<TextureItem>();
    private Dictionary<string, OriginalSettings> originals = new Dictionary<string, OriginalSettings>(StringComparer.OrdinalIgnoreCase);

    // Options instance (persisted to EditorPrefs)
    public TextureOptimizationOptions options = new TextureOptimizationOptions();

    // Filtering / selection
    private string filterText = "";
    private bool showOnlySelected = false;

    // Backup folder / last file preferences
    private string backupFolder;
    private string lastBackupFile;

    // UI state
    private bool optimizationOptionsFoldout = true;

    // Performance / pagination & caching
    private bool usePagination = true;
    private int[] pageSizeOptions = new[] { 50, 100, 200, 500, 1000 };
    private int pageSizeIndex = 2; // default -> 200
    private int currentPage = 0;
    private Vector2 resultsScroll = Vector2.zero;

    // Cache: map of visible cached indices -> original items index
    private List<int> resultCacheIndices = new List<int>();
    private int resultCacheVersion = -1;
    private string lastFilterText = null;

    private GUIStyle _monoStyle;

    // Selections stored here (assetPath keyed)
    private HashSet<string> selectedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    // Sorting
    private enum SortColumn { Name, MaxSize, Compression, Crunch, Quality, DiskSize, Path }
    private SortColumn sortColumn = SortColumn.Name;
    private bool sortAscending = true;

    // Editor window open menu
    [MenuItem("Window/Texture Optimizer")]
    public static void OpenWindowStandalone()
    {
        var w = GetWindow<TextureOptimizerWindow>("Texture Optimizer");
        w.minSize = new Vector2(700, 300);
    }

    // Called by AndroidBuildFileExplorer to open with a preselected set of texture asset paths
    public static void OpenWithAssets(IEnumerable<string> textureAssetPaths)
    {
        var w = GetWindow<TextureOptimizerWindow>("Texture Optimizer");
        w.PopulateFromPaths(textureAssetPaths);
        w.Show();
    }

    private void OnEnable()
    {
        backupFolder = EditorPrefs.GetString(PrefBackupFolder, "");
        lastBackupFile = EditorPrefs.GetString(PrefLastBackupFile, "");

        // Load last options if present
        var json = EditorPrefs.GetString(PrefLastOptions, "");
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                var loaded = JsonUtility.FromJson<TextureOptimizationOptions>(json);
                if (loaded != null) options = loaded;
            }
            catch { }
        }
    }

    private void OnDisable()
    {
        // Persist options
        try
        {
            var json = JsonUtility.ToJson(options);
            EditorPrefs.SetString(PrefLastOptions, json);
        }
        catch { }
    }

    private void OnGUI()
    {
        DrawToolbar();
        DrawGlobalSettings(); // includes options UI
        GUILayout.Space(6);
        DrawResultsArea();    // the optimized, paginated list with headers & sorting
        GUILayout.Space(6);
        DrawFooter();
    }

    #region Toolbar / Global Settings / Footer (unchanged behavior mostly)

    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

        if (GUILayout.Button("Refresh", EditorStyles.toolbarButton))
        {
            RefreshAllItems();
        }

        if (GUILayout.Button("Select All", EditorStyles.toolbarButton))
        {
            foreach (var it in items) selectedPaths.Add(it.assetPath);
            Repaint();
        }

        if (GUILayout.Button("Clear Selection", EditorStyles.toolbarButton))
        {
            selectedPaths.Clear();
            Repaint();
        }

        if (GUILayout.Button("Backup originals now", EditorStyles.toolbarButton))
        {
            BackupOriginalsForAll();
            EditorUtility.DisplayDialog("Backup", $"Backed up originals for {originals.Count} textures (session only).", "OK");
        }

        if (GUILayout.Button("Choose Backup Folder", EditorStyles.toolbarButton))
        {
            var dir = EditorUtility.OpenFolderPanel("Choose folder to save backups", backupFolder, "");
            if (!string.IsNullOrEmpty(dir))
            {
                backupFolder = dir;
                EditorPrefs.SetString(PrefBackupFolder, backupFolder);
            }
        }

        if (GUILayout.Button("Save Backup", EditorStyles.toolbarButton))
        {
            SaveBackupToDefaultFolder();
        }

        if (GUILayout.Button("Save Backup As...", EditorStyles.toolbarButton))
        {
            var dir = EditorUtility.OpenFolderPanel("Choose folder to save backup", backupFolder, "");
            if (!string.IsNullOrEmpty(dir))
            {
                var saved = SaveBackupToFolder(dir);
                if (saved)
                {
                    backupFolder = dir;
                    EditorPrefs.SetString(PrefBackupFolder, backupFolder);
                }
            }
        }

        if (GUILayout.Button("Load Backup...", EditorStyles.toolbarButton))
        {
            var path = EditorUtility.OpenFilePanel("Select Texture Optimizer backup file", backupFolder, "json");
            if (!string.IsNullOrEmpty(path))
            {
                LoadBackupFromFile(path);
            }
        }

        if (!string.IsNullOrEmpty(lastBackupFile))
        {
            if (GUILayout.Button("Load Last Backup", EditorStyles.toolbarButton))
            {
                if (File.Exists(lastBackupFile))
                    LoadBackupFromFile(lastBackupFile);
                else
                    EditorUtility.DisplayDialog("Not found", $"Last backup file not found:\n{lastBackupFile}", "OK");
            }
        }

        GUILayout.FlexibleSpace();

        if (GUILayout.Button("Re-check importer (reload)", EditorStyles.toolbarButton))
        {
            RefreshAllItems();
        }

        EditorGUILayout.EndHorizontal();
    }

    private void DrawGlobalSettings()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        optimizationOptionsFoldout = EditorGUILayout.Foldout(optimizationOptionsFoldout, "Texture Optimization Options", true);
        if (!optimizationOptionsFoldout)
        {
            EditorGUILayout.EndVertical();
            return;
        }

        EditorGUILayout.LabelField("Global optimization settings (applied when using Apply / Apply to Selected / Apply to All):", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();
        options.maxSize = EditorGUILayout.IntPopup("Max Size", options.maxSize,
            new[] { "32", "64", "128", "256", "512", "1024", "2048", "4096", "8192" },
            new[] { 32, 64, 128, 256, 512, 1024, 2048, 4096, 8192 });
        options.compression = (TextureImporterCompression)EditorGUILayout.EnumPopup("Compression", options.compression);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        options.crunched = EditorGUILayout.ToggleLeft("Use Crunch", options.crunched, GUILayout.Width(140));
        options.compressionQuality = EditorGUILayout.IntSlider("Crunch Quality", options.compressionQuality, 0, 100);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        options.generateMipMaps = EditorGUILayout.ToggleLeft("Generate MipMaps", options.generateMipMaps, GUILayout.Width(150));
        options.sRGB = EditorGUILayout.ToggleLeft("sRGB (Color Texture)", options.sRGB, GUILayout.Width(160));
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        options.filterMode = (FilterMode)EditorGUILayout.EnumPopup("Filter Mode", options.filterMode, GUILayout.Width(220));
        options.wrapMode = (TextureWrapMode)EditorGUILayout.EnumPopup("Wrap Mode", options.wrapMode, GUILayout.Width(220));
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        options.npotScale = (TextureImporterNPOTScale)EditorGUILayout.EnumPopup("NPOT Scale", options.npotScale);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        options.overrideAndroidFormat = EditorGUILayout.ToggleLeft("Override Android Format", options.overrideAndroidFormat, GUILayout.Width(180));
        using (new EditorGUI.DisabledScope(!options.overrideAndroidFormat))
        {
            options.androidFormatName = EditorGUILayout.TextField("Android Format", options.androidFormatName);
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.HelpBox("These options will be applied to the textures when you click Apply (per-item) or Apply to Selected/All. Use backups to restore originals.", MessageType.Info);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Apply to Selected"))
        {
            var selectedPathsArr = GetSelectedAssetPaths();
            if (selectedPathsArr.Length > 0 && EditorUtility.DisplayDialog("Apply settings", $"Apply global settings to {selectedPathsArr.Length} selected textures?", "Apply", "Cancel"))
            {
                ApplyGlobalToSelected();
            }
            else if (selectedPathsArr.Length == 0)
            {
                EditorUtility.DisplayDialog("No selection", "No textures selected.", "OK");
            }
        }

        if (GUILayout.Button("Apply to All"))
        {
            if (EditorUtility.DisplayDialog("Apply to all", $"Apply global settings to all {items.Count} textures?", "Apply", "Cancel"))
            {
                ApplyGlobalToAll();
            }
        }

        if (GUILayout.Button("Auto-detect reasonable max sizes"))
        {
            AutoDetectMaxSizes();
        }

        GUILayout.FlexibleSpace();
        EditorGUILayout.EndHorizontal();

        // Restore buttons
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Restore Selected"))
        {
            var selectedPathsArr = GetSelectedAssetPaths();
            if (selectedPathsArr.Length == 0)
            {
                EditorUtility.DisplayDialog("Restore", "No textures selected.", "OK");
            }
            else
            {
                if (EditorUtility.DisplayDialog("Restore originals", $"Restore original importer settings for {selectedPathsArr.Length} selected textures?", "Restore", "Cancel"))
                {
                    RestoreSelected();
                }
            }
        }

        if (GUILayout.Button("Restore All"))
        {
            if (originals.Count == 0)
            {
                EditorUtility.DisplayDialog("Restore", "No originals backed up in this session or loaded backup.", "OK");
            }
            else if (EditorUtility.DisplayDialog("Restore all", $"Restore original importer settings for all {originals.Count} backed-up textures?", "Restore", "Cancel"))
            {
                RestoreAll();
            }
        }

        EditorGUILayout.EndHorizontal();

        // Filtering toggle
        EditorGUILayout.BeginHorizontal();
        filterText = EditorGUILayout.TextField("Filter (name/path):", filterText);
        showOnlySelected = EditorGUILayout.ToggleLeft("Show only selected", showOnlySelected, GUILayout.Width(150));
        // Invalidate cache when filter changes via UI
        if (GUI.changed)
        {
            resultCacheVersion = -1;
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.EndVertical();
    }

    private void DrawFooter()
    {
        // compute sums for visible/filtered results or for all? We'll display totals for the current items (unfiltered)
        long totalDisk = items.Sum(i => i.diskSizeBytes);
        long sumOfMaxSizes = items.Sum(i => i.currentMaxSize);
        long sumPixelArea = items.Sum(i => (long)i.currentMaxSize * (long)i.currentMaxSize);

        EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
        GUILayout.Label($"Textures: {items.Count}", GUILayout.Width(120));
        GUILayout.Label($"Selected: {selectedPaths.Count}", GUILayout.Width(140));
        GUILayout.Label($"Sum MaxSize: {sumOfMaxSizes}", GUILayout.Width(140));
        GUILayout.Label($"Total Disk: {FormatBytes(totalDisk)}", GUILayout.Width(180));
        GUILayout.Label($"Sum MaxSize^2 (pixels): {sumPixelArea:N0}", GUILayout.Width(200));
        GUILayout.FlexibleSpace();
        GUILayout.Label("Use Undo (Ctrl+Z) to revert recent changes.", EditorStyles.miniLabel);
        EditorGUILayout.EndHorizontal();
    }

    #endregion

    #region Results cache / Pagination / Sorting / Drawing

    private void EnsureResultCache()
    {
        if (items == null) items = new List<TextureItem>();

        int version = items.Count;
        if (resultCacheVersion == version && lastFilterText == filterText)
            return;

        resultCacheIndices.Clear();

        // collect indices matching filter & showOnlySelected
        var indices = new List<int>(items.Count);
        if (string.IsNullOrEmpty(filterText) && !showOnlySelected)
        {
            for (int i = 0; i < items.Count; i++) indices.Add(i);
        }
        else
        {
            for (int i = 0; i < items.Count; i++)
            {
                var e = items[i];
                if (e == null) continue;
                if (showOnlySelected && !selectedPaths.Contains(e.assetPath)) continue;
                if (!string.IsNullOrEmpty(filterText))
                {
                    if ((e.displayName != null && e.displayName.IndexOf(filterText, StringComparison.OrdinalIgnoreCase) >= 0)
                        || (e.assetPath != null && e.assetPath.IndexOf(filterText, StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        indices.Add(i);
                    }
                }
                else
                {
                    indices.Add(i);
                }
            }
        }

        // Sort indices according to column
        indices.Sort((a, b) =>
        {
            var ea = items[a];
            var eb = items[b];
            int cmp = 0;
            switch (sortColumn)
            {
                case SortColumn.Name:
                    cmp = string.Compare(ea?.displayName ?? Path.GetFileName(ea?.assetPath ?? ""), eb?.displayName ?? Path.GetFileName(eb?.assetPath ?? ""), StringComparison.OrdinalIgnoreCase);
                    break;
                case SortColumn.MaxSize:
                    cmp = ea.currentMaxSize.CompareTo(eb.currentMaxSize);
                    break;
                case SortColumn.Compression:
                    cmp = ea.currentCompression.CompareTo(eb.currentCompression);
                    break;
                case SortColumn.Crunch:
                    cmp = ea.currentCrunched.CompareTo(eb.currentCrunched);
                    break;
                case SortColumn.Quality:
                    cmp = ea.currentCompressionQuality.CompareTo(eb.currentCompressionQuality);
                    break;
                case SortColumn.DiskSize:
                    cmp = ea.diskSizeBytes.CompareTo(eb.diskSizeBytes);
                    break;
                case SortColumn.Path:
                    cmp = string.Compare(ea?.assetPath ?? "", eb?.assetPath ?? "", StringComparison.OrdinalIgnoreCase);
                    break;
            }
            return sortAscending ? cmp : -cmp;
        });

        // fill cache indices with sorted indices
        resultCacheIndices.AddRange(indices);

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
            currentPage = 0;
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
        if (GUILayout.Button("Refresh List")) { RefreshAllItems(); }
        if (GUILayout.Button("Refresh Cache")) { resultCacheVersion = -1; EnsureResultCache(); }
        GUILayout.FlexibleSpace();
        EditorGUILayout.EndHorizontal();

        // Pagination info and navigation (above headers)
        int totalCount = resultCacheIndices.Count;
        int pageSize = pageSizeOptions[Mathf.Clamp(pageSizeIndex, 0, pageSizeOptions.Length - 1)];
        int totalPages = Mathf.Max(1, Mathf.CeilToInt((float)totalCount / pageSize));
        currentPage = Mathf.Clamp(currentPage, 0, Math.Max(0, totalPages - 1));

        if (usePagination)
        {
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

        // MaxSize header
        if (GUILayout.Button(HeaderLabelWithSort("MaxSize", SortColumn.MaxSize), GUILayout.Width(80)))
        {
            if (sortColumn == SortColumn.MaxSize) sortAscending = !sortAscending;
            else { sortColumn = SortColumn.MaxSize; sortAscending = true; }
            resultCacheVersion = -1;
            currentPage = 0;
        }

        // Compression header
        if (GUILayout.Button(HeaderLabelWithSort("Compression", SortColumn.Compression), GUILayout.Width(110)))
        {
            if (sortColumn == SortColumn.Compression) sortAscending = !sortAscending;
            else { sortColumn = SortColumn.Compression; sortAscending = true; }
            resultCacheVersion = -1;
            currentPage = 0;
        }

        // Crunch header
        if (GUILayout.Button(HeaderLabelWithSort("Crunch", SortColumn.Crunch), GUILayout.Width(70)))
        {
            if (sortColumn == SortColumn.Crunch) sortAscending = !sortAscending;
            else { sortColumn = SortColumn.Crunch; sortAscending = true; }
            resultCacheVersion = -1;
            currentPage = 0;
        }

        // Quality header
        if (GUILayout.Button(HeaderLabelWithSort("Quality", SortColumn.Quality), GUILayout.Width(80)))
        {
            if (sortColumn == SortColumn.Quality) sortAscending = !sortAscending;
            else { sortColumn = SortColumn.Quality; sortAscending = true; }
            resultCacheVersion = -1;
            currentPage = 0;
        }

        // Disk Size header
        if (GUILayout.Button(HeaderLabelWithSort("Disk Size", SortColumn.DiskSize), GUILayout.Width(100)))
        {
            if (sortColumn == SortColumn.DiskSize) sortAscending = !sortAscending;
            else { sortColumn = SortColumn.DiskSize; sortAscending = true; }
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
            int startIndex = currentPage * pageSize;
            int endIndex = Mathf.Min(startIndex + pageSize, totalCount);

            resultsScroll = EditorGUILayout.BeginScrollView(resultsScroll, GUILayout.ExpandHeight(true), GUILayout.MinHeight(200));
            for (int i = startIndex; i < endIndex; i++)
            {
                DrawResultRowFromCache(i);
            }
            EditorGUILayout.EndScrollView();
        }
        else
        {
            resultsScroll = EditorGUILayout.BeginScrollView(resultsScroll, GUILayout.ExpandHeight(true), GUILayout.MinHeight(200));
            for (int i = 0; i < totalCount; i++)
            {
                DrawResultRowFromCache(i);
            }
            EditorGUILayout.EndScrollView();
        }

        EditorGUILayout.EndVertical();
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

        if (cacheIndex < 0 || cacheIndex >= resultCacheIndices.Count) return;

        int origIdx = resultCacheIndices[cacheIndex];
        if (origIdx < 0 || origIdx >= items.Count) return;
        var it = items[origIdx];

        EditorGUILayout.BeginHorizontal();

        // Selection checkbox (uses assetPath as key)
        string key = it.assetPath ?? $"__idx_{origIdx}";
        bool isSelected = selectedPaths.Contains(key);
        bool newSel = EditorGUILayout.Toggle(isSelected, GUILayout.Width(18));
        if (newSel != isSelected)
        {
            if (newSel) selectedPaths.Add(key);
            else selectedPaths.Remove(key);
        }

        // Name (clickable)
        if (GUILayout.Button(it.displayName, GUILayout.Width(260)))
        {
            var obj = AssetDatabase.LoadMainAssetAtPath(it.assetPath);
            if (obj != null) EditorGUIUtility.PingObject(obj);
        }

        // MaxSize
        GUILayout.Label(it.currentMaxSize.ToString(), GUILayout.Width(80));

        // Compression
        GUILayout.Label(it.currentCompression.ToString(), GUILayout.Width(110));

        // Crunch
        GUILayout.Label(it.currentCrunched ? "Yes" : "No", GUILayout.Width(70));

        // Quality
        GUILayout.Label(it.currentCompressionQuality.ToString(), GUILayout.Width(80));

        // Disk size
        GUILayout.Label(FormatBytes(it.diskSizeBytes), GUILayout.Width(100));

        // Path (selectable)
        EditorGUILayout.SelectableLabel(it.assetPath, GUILayout.Height(EditorGUIUtility.singleLineHeight));

        // Per-item actions
        if (GUILayout.Button("Edit", GUILayout.Width(60)))
        {
            ShowTextureInspectorAtPath(it.assetPath);
        }

        if (GUILayout.Button("Apply", GUILayout.Width(60)))
        {
            if (EditorUtility.DisplayDialog("Apply", $"Apply global optimization options to {it.displayName}?", "Apply", "Cancel"))
            {
                ApplySettingsToOne(it, options);
                resultCacheVersion = -1; // update UI values
            }
        }

        if (GUILayout.Button("Restore", GUILayout.Width(60)))
        {
            if (EditorUtility.DisplayDialog("Restore", $"Restore original importer settings for\n{it.displayName}?", "Restore", "Cancel"))
            {
                RestoreOne(it);
                resultCacheVersion = -1;
            }
        }

        EditorGUILayout.EndHorizontal();
    }

    private string HeaderLabelWithSort(string label, SortColumn col)
    {
        if (sortColumn != col) return label;
        return sortAscending ? $"{label} ▲" : $"{label} ▼";
    }

    #endregion

    #region Populate / Refresh / Item creation

    // Populate the window using the provided asset paths
    public void PopulateFromPaths(IEnumerable<string> assetPaths)
    {
        items.Clear();
        selectedPaths.Clear();
        if (assetPaths == null) return;

        var unique = assetPaths.Where(p => !string.IsNullOrEmpty(p)).Distinct().ToArray();
        foreach (var p in unique)
        {
            // Validate it's a texture-type asset
            Type mainType = AssetDatabase.GetMainAssetTypeAtPath(p);
            if (mainType == null) continue;
            if (mainType != typeof(Texture2D) && !IsImageFile(p)) continue;

            var it = CreateItemForPath(p);
            if (it != null) items.Add(it);
        }

        resultCacheVersion = -1;
        Repaint();
    }

    // Build items by scanning project for textures (useful when opening window standalone)
    private void RefreshAllItems()
    {
        // If there are already items, re-evaluate their importer info
        if (items != null && items.Count > 0)
        {
            for (int i = 0; i < items.Count; i++)
            {
                var newIt = CreateItemForPath(items[i].assetPath);
                if (newIt != null) items[i] = newIt;
            }

            resultCacheVersion = -1;
            Repaint();
            return;
        }

        // If empty, populate by querying all textures in project
        var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" });
        items.Clear();
        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var it = CreateItemForPath(path);
            if (it != null) items.Add(it);
        }

        resultCacheVersion = -1;
        Repaint();
    }

    private TextureItem CreateItemForPath(string path)
    {
        try
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return null;

            var ti = new TextureItem();
            ti.selected = false;
            ti.assetPath = path;
            ti.displayName = Path.GetFileName(path);

            // disk size of source file
            var abs = GetAbsolutePath(path);
            try
            {
                if (File.Exists(abs))
                {
                    var fi = new FileInfo(abs);
                    ti.diskSizeBytes = fi.Length;
                }
                else
                {
                    ti.diskSizeBytes = 0;
                }
            }
            catch { ti.diskSizeBytes = 0; }

            ti.importer = importer;
            ti.currentMaxSize = importer.maxTextureSize;
            ti.currentCompression = importer.textureCompression;
            ti.currentCrunched = importer.crunchedCompression;
            ti.currentCompressionQuality = importer.compressionQuality;

            return ti;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Failed to create texture item for {path}: {ex.Message}");
            return null;
        }
    }

    #endregion

    #region Apply / Restore / Backup logic (unchanged behavior)

    // Core apply method now accepts the options object
    private void ApplySettingsToOne(TextureItem item, TextureOptimizationOptions opts)
    {
        if (item == null || item.importer == null)
            return;

        // Backup original settings if not present
        BackupOriginalIfMissing(item);

        var importer = item.importer;
        Undo.RecordObject(importer, "Texture Importer Change");

        // Basic settings
        importer.maxTextureSize = opts.maxSize;
        importer.textureCompression = opts.compression;
        importer.crunchedCompression = opts.crunched;
        importer.compressionQuality = Mathf.Clamp(opts.compressionQuality, 0, 100);

        // Mipmaps
        try
        {
            importer.mipmapEnabled = opts.generateMipMaps;
        }
        catch { }

        // sRGB property (property name may differ across Unity versions - use reflection as fallback)
        SetImporterBoolPropertyIfExists(importer, new[] { "sRGBTexture", "srgbTexture", "sRGB" }, opts.sRGB);

        // FilterMode and WrapMode (if available)
        try
        {
            var pFilter = importer.GetType().GetProperty("filterMode", BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
            if (pFilter != null && pFilter.CanWrite)
            {
                pFilter.SetValue(importer, opts.filterMode, null);
            }
        }
        catch { }

        try
        {
            var pWrap = importer.GetType().GetProperty("wrapMode", BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
            if (pWrap != null && pWrap.CanWrite)
            {
                pWrap.SetValue(importer, opts.wrapMode, null);
            }
        }
        catch { }

        // NPOT scale
        try
        {
            importer.npotScale = opts.npotScale;
        }
        catch { }

        // Android platform override
        try
        {
            var platformSettings = importer.GetPlatformTextureSettings("Android");
            platformSettings.overridden = true;
            platformSettings.maxTextureSize = opts.maxSize;

            if (opts.overrideAndroidFormat && !string.IsNullOrEmpty(opts.androidFormatName))
            {
                try
                {
                    object parsed = null;
                    parsed = Enum.Parse(typeof(TextureImporterFormat), opts.androidFormatName, true);
                    if (parsed != null)
                    {
                        platformSettings.format = (TextureImporterFormat)parsed;
                    }
                }
                catch { /* ignore unparsable format name */ }
            }

            importer.SetPlatformTextureSettings(platformSettings);
        }
        catch
        {
            try
            {
                var ps = new TextureImporterPlatformSettings();
                ps.name = "Android";
                ps.overridden = true;
                ps.maxTextureSize = opts.maxSize;
                ps.format = TextureImporterFormat.Automatic;
                importer.SetPlatformTextureSettings(ps);
            }
            catch { }
        }

        // Save & reimport
        try
        {
            importer.SaveAndReimport();
        }
        catch
        {
            AssetDatabase.ImportAsset(item.assetPath, ImportAssetOptions.ForceUpdate);
        }

        // Update cached info
        var updated = CreateItemForPath(item.assetPath);
        if (updated != null)
        {
            item.currentMaxSize = updated.currentMaxSize;
            item.currentCompression = updated.currentCompression;
            item.currentCrunched = updated.currentCrunched;
            item.currentCompressionQuality = updated.currentCompressionQuality;
            item.diskSizeBytes = updated.diskSizeBytes;
            item.importer = updated.importer;
        }
    }

    private void ApplyGlobalToSelected()
    {
        var selected = GetSelectedAssetPaths();
        int applied = 0;
        foreach (var p in selected)
        {
            var it = items.FirstOrDefault(i => string.Equals(i.assetPath, p, StringComparison.OrdinalIgnoreCase));
            if (it != null)
            {
                ApplySettingsToOne(it, options);
                applied++;
            }
        }

        resultCacheVersion = -1;
        EditorUtility.DisplayDialog("Done", $"Applied to {applied} textures.", "OK");
    }

    private void ApplyGlobalToAll()
    {
        foreach (var it in items.ToArray())
        {
            ApplySettingsToOne(it, options);
        }

        resultCacheVersion = -1;
        EditorUtility.DisplayDialog("Done", $"Applied to {items.Count} textures.", "OK");
    }

    private void AutoDetectMaxSizes()
    {
        // Auto-detect a reasonable max size by reading texture dimensions where available
        // This operation may be a bit heavy; we only load textures when available.
        foreach (var it in items)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(it.assetPath);
            if (tex != null)
            {
                int w = tex.width;
                int h = tex.height;
                int max = Mathf.NextPowerOfTwo(Mathf.Max(w, h));
                int[] candidates = new[] { 32, 64, 128, 256, 512, 1024, 2048, 4096, 8192 };
                int chosen = candidates.Last();
                foreach (var c in candidates)
                {
                    if (max <= c) { chosen = c; break; }
                }
                it.currentMaxSize = chosen;
            }
        }

        resultCacheVersion = -1;
        EditorUtility.DisplayDialog("Auto-detect", "Suggested max sizes updated in the listing (apply settings to commit).", "OK");
    }

    private void ShowTextureInspectorAtPath(string path)
    {
        var importer = AssetImporter.GetAtPath(path);
        if (importer != null)
        {
            Selection.activeObject = importer;
            EditorGUIUtility.PingObject(importer);
        }
        else
        {
            var obj = AssetDatabase.LoadMainAssetAtPath(path);
            if (obj != null)
            {
                Selection.activeObject = obj;
                EditorGUIUtility.PingObject(obj);
            }
            else
            {
                EditorUtility.RevealInFinder(GetAbsolutePath(path));
            }
        }
    }

    // Restore helpers

    private void BackupOriginalIfMissing(TextureItem item)
    {
        if (item == null || item.importer == null) return;
        if (string.IsNullOrEmpty(item.assetPath)) return;
        if (originals.ContainsKey(item.assetPath)) return;

        try
        {
            var importer = item.importer;
            var s = new OriginalSettings();
            s.maxTextureSize = importer.maxTextureSize;
            s.textureCompression = (int)importer.textureCompression;
            s.crunchedCompression = importer.crunchedCompression;
            s.compressionQuality = importer.compressionQuality;

            try { s.mipmapEnabled = importer.mipmapEnabled; } catch { s.mipmapEnabled = false; }
            s.srgbTexture = GetImporterBoolProperty(importer, new[] { "sRGBTexture", "srgbTexture", "sRGB" }, true);
            try
            {
                var pFilter = importer.GetType().GetProperty("filterMode", BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
                if (pFilter != null && pFilter.CanRead)
                {
                    var val = pFilter.GetValue(importer, null);
                    s.filterMode = val != null ? (int)(FilterMode)val : 0;
                }
            }
            catch { }

            try
            {
                var pWrap = importer.GetType().GetProperty("wrapMode", BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
                if (pWrap != null && pWrap.CanRead)
                {
                    var val = pWrap.GetValue(importer, null);
                    s.wrapMode = val != null ? (int)(TextureWrapMode)val : 0;
                }
            }
            catch { }

            try { s.npotScale = importer.npotScale; } catch { s.npotScale = TextureImporterNPOTScale.ToNearest; }

            try
            {
                var android = importer.GetPlatformTextureSettings("Android");
                s.hasAndroidPlatform = true;
                s.androidPlatform = new SerializablePlatformSettings
                {
                    name = android.name,
                    overridden = android.overridden,
                    maxTextureSize = android.maxTextureSize,
                    format = (int)android.format,
                    compressionQuality = android.compressionQuality
                };
            }
            catch
            {
                s.hasAndroidPlatform = false;
                s.androidPlatform = null;
            }

            originals[item.assetPath] = s;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Failed to backup original importer settings for {item.assetPath}: {ex.Message}");
        }
    }

    private void BackupOriginalsForAll()
    {
        foreach (var it in items)
            BackupOriginalIfMissing(it);
    }

    private void RestoreOne(TextureItem item)
    {
        if (item == null || item.importer == null) return;
        if (!originals.TryGetValue(item.assetPath, out var s))
        {
            EditorUtility.DisplayDialog("No backup", $"No original settings backed up for {item.displayName} in this session or loaded backup.", "OK");
            return;
        }

        try
        {
            var importer = item.importer;
            Undo.RecordObject(importer, "Restore Texture Importer");

            importer.maxTextureSize = s.maxTextureSize;
            importer.textureCompression = (TextureImporterCompression)s.textureCompression;
            importer.crunchedCompression = s.crunchedCompression;
            importer.compressionQuality = s.compressionQuality;

            try { importer.mipmapEnabled = s.mipmapEnabled; } catch { }
            SetImporterBoolPropertyIfExists(importer, new[] { "sRGBTexture", "srgbTexture", "sRGB" }, s.srgbTexture);

            // Set filter/wrap if possible
            try
            {
                var pFilter = importer.GetType().GetProperty("filterMode", BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
                if (pFilter != null && pFilter.CanWrite)
                    pFilter.SetValue(importer, (FilterMode)s.filterMode, null);
            }
            catch { }

            try
            {
                var pWrap = importer.GetType().GetProperty("wrapMode", BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
                if (pWrap != null && pWrap.CanWrite)
                    pWrap.SetValue(importer, (TextureWrapMode)s.wrapMode, null);
            }
            catch { }

            try { importer.npotScale = s.npotScale; } catch { }

            if (s.hasAndroidPlatform && s.androidPlatform != null)
            {
                try
                {
                    var ps = new TextureImporterPlatformSettings();
                    ps.name = s.androidPlatform.name;
                    ps.overridden = s.androidPlatform.overridden;
                    ps.maxTextureSize = s.androidPlatform.maxTextureSize;
                    try { ps.format = (TextureImporterFormat)s.androidPlatform.format; } catch { }
                    ps.compressionQuality = s.androidPlatform.compressionQuality;
                    importer.SetPlatformTextureSettings(ps);
                }
                catch { /* ignore if platform setting cannot be set */ }
            }

            try
            {
                importer.SaveAndReimport();
            }
            catch
            {
                AssetDatabase.ImportAsset(item.assetPath, ImportAssetOptions.ForceUpdate);
            }

            // update cached item
            var updated = CreateItemForPath(item.assetPath);
            if (updated != null)
            {
                item.currentMaxSize = updated.currentMaxSize;
                item.currentCompression = updated.currentCompression;
                item.currentCrunched = updated.currentCrunched;
                item.currentCompressionQuality = updated.currentCompressionQuality;
                item.diskSizeBytes = updated.diskSizeBytes;
                item.importer = updated.importer;
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Failed to restore {item.assetPath}: {ex.Message}");
        }
    }

    private void RestoreSelected()
    {
        var selected = GetSelectedAssetPaths();
        int restored = 0;
        foreach (var p in selected)
        {
            var it = items.FirstOrDefault(i => string.Equals(i.assetPath, p, StringComparison.OrdinalIgnoreCase));
            if (it != null && originals.ContainsKey(it.assetPath))
            {
                RestoreOne(it);
                restored++;
            }
        }

        resultCacheVersion = -1;
        EditorUtility.DisplayDialog("Restore", $"Restored {restored} textures.", "OK");
    }

    private void RestoreAll()
    {
        int restored = 0;
        foreach (var it in items)
        {
            if (originals.ContainsKey(it.assetPath))
            {
                RestoreOne(it);
                restored++;
            }
        }

        resultCacheVersion = -1;
        EditorUtility.DisplayDialog("Restore", $"Restored {restored} textures.", "OK");
    }

    #endregion

    #region Backup save/load

    private bool SaveBackupToFolder(string folder)
    {
        try
        {
            if (string.IsNullOrEmpty(folder)) folder = backupFolder;
            if (string.IsNullOrEmpty(folder))
            {
                EditorUtility.DisplayDialog("Save Backup", "No folder chosen for backups. Choose a folder first.", "OK");
                return false;
            }

            BackupOriginalsForAll();

            var container = new BackupContainer();
            container.projectPath = Application.dataPath;
            container.createdUtc = DateTime.UtcNow.ToString("o");

            foreach (var kv in originals)
            {
                var be = new BackupEntry();
                be.assetPath = kv.Key;
                be.settings = kv.Value;
                container.entries.Add(be);
            }

            var json = JsonUtility.ToJson(container, true);
            var filename = $"TextureOptimizerBackup_{DateTime.Now:yyyyMMdd_HHmmss}.json";
            var fullPath = Path.Combine(folder, filename);

            File.WriteAllText(fullPath, json);
            EditorUtility.DisplayDialog("Saved", $"Backup saved to:\n{fullPath}", "OK");

            lastBackupFile = fullPath;
            EditorPrefs.SetString(PrefLastBackupFile, lastBackupFile);

            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"Failed to save backup: {ex.Message}");
            EditorUtility.DisplayDialog("Error", $"Failed to save backup:\n{ex.Message}", "OK");
            return false;
        }
    }

    private void SaveBackupToDefaultFolder()
    {
        if (string.IsNullOrEmpty(backupFolder))
        {
            var suggested = Path.Combine(Application.dataPath, "Editor");
            var folderChoice = EditorUtility.OpenFolderPanel("Select folder to save backup", suggested, "");
            if (string.IsNullOrEmpty(folderChoice)) return;
            backupFolder = folderChoice;
            EditorPrefs.SetString(PrefBackupFolder, backupFolder);
        }

        SaveBackupToFolder(backupFolder);
    }

    private void LoadBackupFromFile(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                EditorUtility.DisplayDialog("Not found", $"Backup file not found:\n{path}", "OK");
                return;
            }

            var json = File.ReadAllText(path);
            var container = JsonUtility.FromJson<BackupContainer>(json);
            if (container == null || container.entries == null)
            {
                EditorUtility.DisplayDialog("Invalid file", "Backup file did not contain valid data.", "OK");
                return;
            }

            originals.Clear();
            foreach (var entry in container.entries)
            {
                if (string.IsNullOrEmpty(entry.assetPath) || entry.settings == null) continue;
                originals[entry.assetPath] = entry.settings;
            }

            lastBackupFile = path;
            EditorPrefs.SetString(PrefLastBackupFile, lastBackupFile);

            EditorUtility.DisplayDialog("Loaded", $"Loaded backup with {originals.Count} entries.", "OK");
        }
        catch (Exception ex)
        {
            Debug.LogError($"Failed to load backup: {ex.Message}");
            EditorUtility.DisplayDialog("Error", $"Failed to load backup:\n{ex.Message}", "OK");
        }
    }

    #endregion

    #region Utility helpers

    private static bool IsImageFile(string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        return ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".tga" || ext == ".psd" || ext == ".gif" || ext == ".bmp" || ext == ".tif" || ext == ".tiff";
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
            var projectRoot = Application.dataPath.Substring(0, Application.dataPath.Length - "Assets".Length);
            var candidate = Path.Combine(projectRoot, unityPath).Replace('\\', '/');
            return candidate;
        }
        else
        {
            return unityPath;
        }
    }

    private string FormatBytes(long b)
    {
        if (b < 1024) return b + " B";
        if (b < 1024 * 1024) return (b / 1024f).ToString("F2") + " KB";
        if (b < 1024 * 1024 * 1024) return (b / (1024f * 1024f)).ToString("F2") + " MB";
        return (b / (1024f * 1024f * 1024f)).ToString("F2") + " GB";
    }

    // Reflection helper: try to set a boolean property present under one of candidate names
    private static void SetImporterBoolPropertyIfExists(TextureImporter importer, string[] candidateNames, bool value)
    {
        foreach (var name in candidateNames)
        {
            try
            {
                var pi = importer.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
                if (pi != null && pi.CanWrite && pi.PropertyType == typeof(bool))
                {
                    pi.SetValue(importer, value, null);
                    return;
                }
            }
            catch { }
        }

        // try field fallback
        foreach (var name in candidateNames)
        {
            try
            {
                var fi = importer.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.IgnoreCase);
                if (fi != null && fi.FieldType == typeof(bool))
                {
                    fi.SetValue(importer, value);
                    return;
                }
            }
            catch { }
        }
    }

    private static bool GetImporterBoolProperty(TextureImporter importer, string[] candidateNames, bool defaultValue)
    {
        foreach (var name in candidateNames)
        {
            try
            {
                var pi = importer.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
                if (pi != null && pi.CanRead && pi.PropertyType == typeof(bool))
                {
                    return (bool)pi.GetValue(importer, null);
                }
            }
            catch { }
        }

        foreach (var name in candidateNames)
        {
            try
            {
                var fi = importer.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.IgnoreCase);
                if (fi != null && fi.FieldType == typeof(bool))
                {
                    return (bool)fi.GetValue(importer);
                }
            }
            catch { }
        }

        return defaultValue;
    }

    // Returns currently selected asset paths from selectedPaths intersected with known items
    private string[] GetSelectedAssetPaths()
    {
        if (selectedPaths == null || selectedPaths.Count == 0) return new string[0];
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in selectedPaths)
        {
            if (string.IsNullOrEmpty(p)) continue;
            // keep only those we know about
            if (items.Any(i => string.Equals(i.assetPath, p, StringComparison.OrdinalIgnoreCase)))
                set.Add(p);
        }
        return set.ToArray();
    }

    // Select all / clear selection for current page or all
    private void SelectAllOnPage(bool select)
    {
        EnsureResultCache();
        int totalCount = resultCacheIndices.Count;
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

        resultCacheVersion = -1;
        Repaint();
    }

    private void SetResultSelectedFromCacheIndex(int cacheIndex, bool select)
    {
        if (cacheIndex < 0 || cacheIndex >= resultCacheIndices.Count) return;
        int origIdx = resultCacheIndices[cacheIndex];
        if (origIdx < 0 || origIdx >= items.Count) return;
        var it = items[origIdx];
        string key = it.assetPath ?? $"__idx_{origIdx}";
        if (select) selectedPaths.Add(key);
        else selectedPaths.Remove(key);
    }

    #endregion
}