#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Game.Runtime.Gameplay;
using Game.Runtime.Level;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.LevelEditor
{
    public sealed class BusJamLevelEditorWindow : EditorWindow
    {
        // --------- Serialized refs ----------
        [SerializeField] private LevelDatabase levelDatabase;
        [SerializeField] private LevelData targetLevel;

        // --------- UI state ----------
        private int popupIndex = -1;
        private int width = 8;
        private int height = 8;
        private float timeLimit = 100f;

        // grid buffer (always mirrors targetLevel)
        private GridType[,] grid;
        private GridType brush = GridType.Tile;

        // palette entries: always visible (default colors even without DB)
        private readonly List<(GridType type, Color color)> palette = new();

        // bus order temp buffer (mirrors targetLevel.BusOrder)
        private readonly List<BusType> busOrder = new();

        // single persistent window instance for playmode callback
        private static BusJamLevelEditorWindow instance;

        [MenuItem("Tools/BusJam/Level Editor")]
        private static void Open()
        {
            var w = GetWindow<BusJamLevelEditorWindow>("BusJam Level Editor");
            w.minSize = new Vector2(720, 520);
            w.Show();
        }

        private void OnEnable()
        {
            instance = this;
            BuildDefaultPalette();
            if (levelDatabase) RebuildPaletteFromDatabase();
            if (targetLevel) PullFromLevelData();
            EditorApplication.playModeStateChanged += OnPlayState;
        }

        private void OnDisable()
        {
            if (instance == this) instance = null;
            EditorApplication.playModeStateChanged -= OnPlayState;
        }

        private void OnFocus()
        {
            // keep matrix in sync with the selected asset on focus
            if (targetLevel) PullFromLevelData();
        }

        private void OnGUI()
        {
            DrawDatabaseHeader();
            EditorGUILayout.Space(8);
            DrawLevelSettings();      // width/height/timeLimit + bus order
            EditorGUILayout.Space(8);
            DrawPalette();            // always visible, 2 rows
            EditorGUILayout.Space(8);
            DrawGrid();               // paint/edit
        }

        // ================================================================================================
        // Header (DB + Target + create/delete/test)
        // ================================================================================================
        private void DrawDatabaseHeader()
        {
            using (new EditorGUILayout.VerticalScope(GUI.skin.box))
            {
                EditorGUILayout.LabelField("Database & Level", EditorStyles.boldLabel);

                // Level Database as a plain ObjectField
                EditorGUI.BeginChangeCheck();
                var newDb = (LevelDatabase)EditorGUILayout.ObjectField("Level Database", levelDatabase, typeof(LevelDatabase), false);
                if (EditorGUI.EndChangeCheck())
                {
                    SetDatabase(newDb);
                }

                // Select target from database
                using (new EditorGUI.DisabledScope(levelDatabase == null || levelDatabase.Levels == null || levelDatabase.Levels.Length == 0))
                {
                    var names = levelDatabase?.Levels?
                        .Select((ld, i) => ld ? $"{i + 1}. {ld.name}" : "(null)")
                        .ToArray() ?? Array.Empty<string>();

                    int next = EditorGUILayout.Popup("Target LevelData",
                        Mathf.Clamp(popupIndex, 0, Mathf.Max(0, names.Length - 1)),
                        names);

                    if (names.Length > 0 && next != popupIndex)
                    {
                        popupIndex = next;
                        targetLevel = levelDatabase.Levels[popupIndex];
                        PullFromLevelData();
                    }
                }

                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(levelDatabase == null))
                    {
                        if (GUILayout.Button("Create Level", GUILayout.Height(24))) CreateLevelAssetSilent();

                        using (new EditorGUI.DisabledScope(targetLevel == null))
                        {
                            if (GUILayout.Button("Delete Level", GUILayout.Height(24))) DeleteLevelAsset();
                            if (GUILayout.Button("Test Level", GUILayout.Height(24))) AssignDebugAndPlay();
                        }
                    }
                }
            }
        }

        // ================================================================================================
        // Level settings (size, time, bus order)
        // ================================================================================================
        private void DrawLevelSettings()
        {
            using (new EditorGUILayout.VerticalScope(GUI.skin.box))
            {
                EditorGUILayout.LabelField("Level Settings", EditorStyles.boldLabel);

                using (new EditorGUI.DisabledScope(targetLevel == null))
                {
                    // Size
                    EditorGUILayout.BeginHorizontal();
                    int newW = EditorGUILayout.IntField("Width", width);
                    int newH = EditorGUILayout.IntField("Height", height);
                    EditorGUILayout.EndHorizontal();

                    newW = Mathf.Clamp(newW, 1, 10);
                    newH = Mathf.Clamp(newH, 1, 10);

                    // Time limit
                    float newTL = Mathf.Max(0f, EditorGUILayout.FloatField("Time Limit (sec)", timeLimit));

                    // Apply changes
                    if (newW != width || newH != height)
                    {
                        width = newW; height = newH;
                        EnsureGridSize(width, height);
                        SaveAllToLevelData();
                        Repaint();
                    }
                    if (!Mathf.Approximately(newTL, timeLimit))
                    {
                        timeLimit = newTL;
                        SaveAllToLevelData();
                        Repaint();
                    }

                    // Bus Order editor
                    EditorGUILayout.Space(6);
                    EditorGUILayout.LabelField("Bus Order", EditorStyles.boldLabel);

                    // list
                    for (int i = 0; i < busOrder.Count; i++)
                    {
                        EditorGUILayout.BeginHorizontal();
                        var val = (BusType)EditorGUILayout.EnumPopup($"[{i + 1}]", busOrder[i]);
                        if (!Equals(val, busOrder[i]))
                        {
                            busOrder[i] = val;
                            SaveBusOrderToLevel();
                        }

                        // move up/down
                        using (new EditorGUI.DisabledScope(i == 0))
                        { if (GUILayout.Button("▲", GUILayout.Width(28))) { Swap(busOrder, i, i - 1); SaveBusOrderToLevel(); } }
                        using (new EditorGUI.DisabledScope(i >= busOrder.Count - 1))
                        { if (GUILayout.Button("▼", GUILayout.Width(28))) { Swap(busOrder, i, i + 1); SaveBusOrderToLevel(); } }

                        // delete
                        if (GUILayout.Button("✕", GUILayout.Width(28)))
                        {
                            busOrder.RemoveAt(i);
                            SaveBusOrderToLevel();
                            i--;
                        }
                        EditorGUILayout.EndHorizontal();
                    }

                    // add/clear
                    EditorGUILayout.BeginHorizontal();
                    if (GUILayout.Button("Add Bus", GUILayout.Width(100)))
                    {
                        busOrder.Add(default);
                        SaveBusOrderToLevel();
                    }
                    using (new EditorGUI.DisabledScope(grid == null))
                    {
                        if (GUILayout.Button("Auto", GUILayout.Width(100)))
                        {
                            AutoFillBusOrder();
                        }
                    }
                    using (new EditorGUI.DisabledScope(busOrder.Count == 0))
                    {
                        if (GUILayout.Button("Clear Buses", GUILayout.Width(100)))
                        {
                            busOrder.Clear();
                            SaveBusOrderToLevel();
                        }
                    }
                    EditorGUILayout.EndHorizontal();

                    // Note: if you later add Bus color persistence, save it here similarly.
                }
            }
        }

        // ================================================================================================
        // Palette (always visible, two rows)
        // ================================================================================================
        private void DrawPalette()
        {
            using (new EditorGUILayout.VerticalScope(GUI.skin.box))
            {
                EditorGUILayout.LabelField("Palette", EditorStyles.boldLabel);

                // ensure defaults exist; then extend from DB if available
                if (palette.Count == 0) BuildDefaultPalette();

                // two-row layout
                int count = palette.Count;
                int firstRow = Mathf.CeilToInt(count / 2f);
                DrawPaletteRow(0, firstRow);
                DrawPaletteRow(firstRow, count - firstRow);

                // quick ops
                EditorGUILayout.Space(2);
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(grid == null))
                    {
                        if (GUILayout.Button("Fill Tiles", GUILayout.Height(20)))
                        { ForEachCell((x, y) => grid[x, y] = GridType.Tile); SaveAllToLevelData(); Repaint(); }
                        if (GUILayout.Button("Clear All", GUILayout.Height(20)))
                        { ForEachCell((x, y) => grid[x, y] = GridType.Empty); SaveAllToLevelData(); Repaint(); }
                    }
                }
            }
        }

        private void DrawPaletteRow(int start, int len)
        {
            if (len <= 0) return;
            const int h = 22;
            using (new EditorGUILayout.HorizontalScope())
            {
                for (int i = 0; i < len; i++)
                {
                    var (type, color) = palette[start + i];
                    var bg = GUI.backgroundColor;
                    GUI.backgroundColor = brush == type ? new Color(0.8f, 0.95f, 1f) : Color.white;

                    var r = GUILayoutUtility.GetRect(72, h);
                    EditorGUI.DrawRect(r, color);
                    if (GUI.Button(r, type.ToString(), EditorStyles.miniButton))
                        brush = type;

                    GUI.backgroundColor = bg;
                }
            }
        }

        private void BuildDefaultPalette()
        {
            palette.Clear();
            // Always available defaults
            palette.Add((GridType.Empty, new Color(0.16f, 0.16f, 0.16f)));
            palette.Add((GridType.Tile, new Color(0.35f, 0.55f, 0.35f)));

            // Common character colors (fallback if DB not present)
            AddIfKnown(GridType.Red, new Color(0.81f, 0.20f, 0.20f));
            AddIfKnown(GridType.Green, new Color(0.18f, 0.68f, 0.30f));
            AddIfKnown(GridType.Pink, new Color(0.92f, 0.46f, 0.73f));
            AddIfKnown(GridType.Blue, new Color(0.18f, 0.48f, 0.88f));
            AddIfKnown(GridType.Yellow, new Color(0.92f, 0.82f, 0.18f));
            AddIfKnown(GridType.Teal, new Color(0.08f, 0.72f, 0.68f));
            AddIfKnown(GridType.Purple, new Color(0.55f, 0.33f, 0.80f));

            void AddIfKnown(GridType t, Color c)
            {
                // avoid duplicates if enum does not contain
                if (!palette.Any(p => p.type.Equals(t)))
                    palette.Add((t, c));
            }
        }

        private void RebuildPaletteFromDatabase()
        {
            if (!levelDatabase) return;

            // extend/override defaults with DB editor colors (if any)
            foreach (var go in EnumerateGridObjects(levelDatabase))
            {
                if (go == null) continue;
                var t = go.GridType;
                Color col = go.EditorColor;
                int idx = palette.FindIndex(p => p.type.Equals(t));
                if (idx >= 0) palette[idx] = (t, col);
                else palette.Add((t, col));
            }
        }

        private static IEnumerable<GridObject> EnumerateGridObjects(LevelDatabase db)
        {
            if (!db) yield break;

            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            // properties
            foreach (var p in db.GetType().GetProperties(flags))
            {
                if (!typeof(IEnumerable).IsAssignableFrom(p.PropertyType)) continue;
                if (!IsEnumerableOf<GridObject>(p.PropertyType)) continue;
                if (p.GetValue(db) is not IEnumerable value) continue;
                foreach (var item in value) if (item is GridObject go) yield return go;
            }
            // fields
            foreach (var f in db.GetType().GetFields(flags))
            {
                if (!typeof(IEnumerable).IsAssignableFrom(f.FieldType)) continue;
                if (!IsEnumerableOf<GridObject>(f.FieldType)) continue;
                if (f.GetValue(db) is not IEnumerable value) continue;
                foreach (var item in value) if (item is GridObject go) yield return go;
            }

            static bool IsEnumerableOf<T>(Type t)
            {
                if (t.IsArray) return t.GetElementType() == typeof(T);
                if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(IEnumerable<>))
                    return t.GetGenericArguments()[0] == typeof(T);
                return t.GetInterfaces().Any(i => i.IsGenericType &&
                                                  i.GetGenericTypeDefinition() == typeof(IEnumerable<>) &&
                                                  i.GetGenericArguments()[0] == typeof(T));
            }
        }

        // ================================================================================================
        // Grid
        // ================================================================================================
        private void DrawGrid()
        {
            if (grid == null)
            {
                EditorGUILayout.HelpBox("Select/Create a level to initialize.", MessageType.Info);
                return;
            }

            int w = grid.GetLength(0);
            int h = grid.GetLength(1);
            float totalW = position.width - 40f;
            float cell = Mathf.Clamp(Mathf.Floor(totalW / Mathf.Max(1, w)), 22f, 64f);

            var area = GUILayoutUtility.GetRect(w * cell, h * cell);
            var start = new Vector2(area.x, area.y);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    var r = new Rect(start.x + x * cell, start.y + y * cell, cell, cell);

                    EditorGUI.DrawRect(r, new Color(0f, 0f, 0f, 0.25f));

                    var gt = grid[x, y];
                    var col = ColorFor(gt);
                    EditorGUI.DrawRect(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), col);

                    Handles.color = new Color(0, 0, 0, 0.35f);
                    Handles.DrawAAPolyLine(2f,
                        new Vector3(r.xMin, r.yMin),
                        new Vector3(r.xMax, r.yMin),
                        new Vector3(r.xMax, r.yMax),
                        new Vector3(r.xMin, r.yMax),
                        new Vector3(r.xMin, r.yMin));

                    HandlePaint(r, x, y);
                }
            }
        }

        private void HandlePaint(Rect rect, int x, int y)
        {
            var e = Event.current;
            if (!rect.Contains(e.mousePosition)) return;

            if (e.type == EventType.MouseDown && e.button == 0)
            { grid[x, y] = brush; e.Use(); SaveAllToLevelData(); Repaint(); }
            else if (e.type == EventType.MouseDrag && e.button == 0)
            { grid[x, y] = brush; e.Use(); SaveAllToLevelData(); Repaint(); }
            else if (e.type == EventType.MouseDown && e.button == 1)
            { grid[x, y] = GridType.Empty; e.Use(); SaveAllToLevelData(); Repaint(); }
        }

        // ================================================================================================
        // DB / Target management
        // ================================================================================================
        private void SetDatabase(LevelDatabase db)
        {
            levelDatabase = db;
            BuildDefaultPalette();
            RebuildPaletteFromDatabase();
            RebuildPopup();
            Repaint();
        }

        private void RebuildPopup()
        {
            popupIndex = -1;
            targetLevel = null;

            if (levelDatabase != null && levelDatabase.Levels != null && levelDatabase.Levels.Length > 0)
            {
                popupIndex = 0;
                targetLevel = levelDatabase.Levels[0];
                PullFromLevelData();
            }
        }

        private void PullFromLevelData()
        {
            if (targetLevel == null) return;

            width = Mathf.Clamp(targetLevel.Width, 1, 10);
            height = Mathf.Clamp(targetLevel.Height, 1, 10);
            timeLimit = targetLevel.TimeLimit;

            busOrder.Clear();
            if (targetLevel.BusOrder != null) busOrder.AddRange(targetLevel.BusOrder);

            EnsureGridSize(width, height);
            ForEachCell((x, y) => grid[x, y] = GridType.Empty);

            var gen = targetLevel.GeneratorInformation;
            if (gen != null)
            {
                foreach (var info in gen)
                {
                    var p = info.GridPosition;

                    int yView = (height - 1) - p.Y;

                    if (p.X >= 0 && p.X < width && yView >= 0 && yView < height)
                        grid[p.X, yView] = info.GridType;
                }
            }

            Repaint();
        }


        private void SaveAllToLevelData()
        {
            if (targetLevel == null || grid == null) return;

            var list = new List<LevelGeneratorInformation>(width * height);
            ForEachCell((x, yView) =>
            {
                var t = grid[x, yView];
                if (t == GridType.Empty) return;

                int yData = (height - 1) - yView;

                list.Add(new LevelGeneratorInformation(
                    t,
                    new GridPosition(x, yData)
                    ));
            });

            targetLevel.EditorApply(width, height, timeLimit, list.ToArray());
        }


        private void SaveBusOrderToLevel()
        {
            if (targetLevel == null) return;
            targetLevel.EditorSetBusOrder(busOrder.ToArray());
        }

        private void CreateLevelAssetSilent()
        {
            if (levelDatabase == null)
            {
                Debug.LogWarning("[LevelEditor] Assign a LevelDatabase first.");
                return;
            }

            var dbPath = AssetDatabase.GetAssetPath(levelDatabase);
            if (string.IsNullOrEmpty(dbPath))
            {
                Debug.LogWarning("[LevelEditor] Could not resolve LevelDatabase path.");
                return;
            }

            var parent = Path.GetDirectoryName(dbPath)?.Replace("\\", "/") ?? "Assets";
            var folder = $"{parent}/Level Data";
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder(parent, "Level Data");
                AssetDatabase.SaveAssets();
            }

            int nextIndex = (levelDatabase.Levels?.Length ?? 0);
            string fileName = $"{levelDatabase.name} Level {nextIndex + 1}.asset";
            string assetPath = AssetDatabase.GenerateUniqueAssetPath(Path.Combine(folder, fileName));

            var asset = ScriptableObject.CreateInstance<LevelData>();
            AssetDatabase.CreateAsset(asset, assetPath);
            AssetDatabase.SaveAssets();

            // initialize empty matrix and time
            asset.EditorApply(width, height, timeLimit, Array.Empty<LevelGeneratorInformation>());

            // append to DB and rename to final index
            int idx = levelDatabase.EditorAppendLevel(asset);
            var finalName = $"{levelDatabase.name} Level {idx + 1}";
            var currentPath = AssetDatabase.GetAssetPath(asset);
            AssetDatabase.RenameAsset(currentPath, finalName);
            AssetDatabase.SaveAssets();

            // make it the target; pull view (matrix shows this level)
            targetLevel = asset;
            popupIndex = idx;
            PullFromLevelData();  // ensures matrix is shown/cleared for new asset
        }

        private void DeleteLevelAsset()
        {
            if (targetLevel == null) return;

            var path = AssetDatabase.GetAssetPath(targetLevel);
            if (string.IsNullOrEmpty(path)) return;

            if (!EditorUtility.DisplayDialog("Delete LevelData?",
                    $"Delete asset and remove from database?\n{path}", "Delete", "Cancel"))
                return;

            levelDatabase?.EditorRemoveLevel(targetLevel);

            AssetDatabase.DeleteAsset(path);
            AssetDatabase.SaveAssets();

            targetLevel = null;
            RebuildPopup();
        }

        // ================================================================================================
        // Playtest hook: do NOT clear the matrix; only clear LevelService debug fields
        // ================================================================================================
        private static LevelData cachedAssign;

        private void AssignDebugAndPlay()
        {
            if (targetLevel == null)
            {
                Debug.LogWarning("[LevelEditor] Select a level to test.");
                return;
            }

            var svc = UnityEngine.Object.FindObjectOfType<LevelService>(true);
            if (!svc)
            {
                Debug.LogWarning("[LevelEditor] LevelService not found in scene.");
                return;
            }

            // prefer public properties if you added them; else use SerializedObject on fields
            var so = new SerializedObject(svc);
            var debugProp = so.FindProperty("debugLevelData") ?? so.FindProperty("DebugLevelData");
            var autoProp = so.FindProperty("autoLoadDebugOnStart") ?? so.FindProperty("AutoLoadDebugOnStart");
            so.Update();
            if (debugProp != null) debugProp.objectReferenceValue = targetLevel;
            if (autoProp != null) autoProp.boolValue = true;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(svc);

            cachedAssign = targetLevel;
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayState(PlayModeStateChange s)
        {
            if (s == PlayModeStateChange.EnteredEditMode)
            {
                // clear debug assignment in the scene, but refresh the window grid from target level
                var svc = UnityEngine.Object.FindObjectOfType<LevelService>(true);
                if (svc)
                {
                    var so = new SerializedObject(svc);
                    var debugProp = so.FindProperty("debugLevelData") ?? so.FindProperty("DebugLevelData");
                    var autoProp = so.FindProperty("autoLoadDebugOnStart") ?? so.FindProperty("AutoLoadDebugOnStart");
                    so.Update();
                    if (debugProp != null && debugProp.objectReferenceValue == cachedAssign)
                        debugProp.objectReferenceValue = null;
                    if (autoProp != null) autoProp.boolValue = false;
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(svc);
                    Debug.Log("[LevelEditor] Cleared LevelService debug assignment.");
                }

                // keep matrix in sync with selected target level
                if (instance != null && instance.targetLevel != null)
                    instance.PullFromLevelData();
            }
        }

        // ================================================================================================
        // Helpers
        // ================================================================================================
        private void EnsureGridSize(int w, int h)
        {
            w = Mathf.Max(1, w); h = Mathf.Max(1, h);
            if (grid == null || grid.GetLength(0) != w || grid.GetLength(1) != h)
                grid = new GridType[w, h];
        }

        private void ForEachCell(Action<int, int> a)
        {
            if (grid == null) return;
            int w = grid.GetLength(0);
            int h = grid.GetLength(1);
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                    a(x, y);
        }

        private Color ColorFor(GridType t)
        {
            var f = palette.FirstOrDefault(p => p.type == t);
            return f.type.Equals(default(GridType)) ? new Color(0.2f, 0.2f, 0.2f) : f.color;
        }

        private static void Swap<T>(List<T> list, int a, int b)
        {
            if (a < 0 || b < 0 || a >= list.Count || b >= list.Count) return;
            (list[a], list[b]) = (list[b], list[a]);
        }

        private void AutoFillBusOrder()
        {
            if (grid == null) return;

            var orderedTypes = new List<BusType>();
            var characterCounts = new Dictionary<BusType, int>();
            int w = grid.GetLength(0);
            int h = grid.GetLength(1);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (!TryGetBusType(grid[x, y], out var busType))
                        continue;

                    if (!characterCounts.ContainsKey(busType))
                    {
                        characterCounts.Add(busType, 0);
                        orderedTypes.Add(busType);
                    }

                    characterCounts[busType]++;
                }
            }

            busOrder.Clear();
            for (int i = 0; i < orderedTypes.Count; i++)
            {
                var busType = orderedTypes[i];
                int busCount = Mathf.CeilToInt(characterCounts[busType] / 3f);
                for (int busIndex = 0; busIndex < busCount; busIndex++)
                    busOrder.Add(busType);
            }

            SaveBusOrderToLevel();
            Repaint();
        }

        private static bool TryGetBusType(GridType gridType, out BusType busType)
        {
            switch (gridType)
            {
                case GridType.Blue:
                    busType = BusType.Blue;
                    return true;
                case GridType.Green:
                    busType = BusType.Green;
                    return true;
                case GridType.Pink:
                    busType = BusType.Pink;
                    return true;
                case GridType.Purple:
                    busType = BusType.Purple;
                    return true;
                case GridType.Red:
                    busType = BusType.Red;
                    return true;
                case GridType.Teal:
                    busType = BusType.Teal;
                    return true;
                case GridType.Yellow:
                    busType = BusType.Yellow;
                    return true;
                default:
                    busType = default;
                    return false;
            }
        }
    }
}
#endif
