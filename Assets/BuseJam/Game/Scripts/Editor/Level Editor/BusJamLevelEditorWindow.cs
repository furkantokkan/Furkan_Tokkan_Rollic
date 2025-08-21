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
        const int DbPickerId = 9001;

        [SerializeField] private LevelDatabase levelDatabase;
        [SerializeField] private LevelData targetLevel;

        private int popupIndex = -1;
        private int width = 8;
        private int height = 8;
        private float timeLimit = 100f;

        private GridType[,] grid;
        private GridType brush = GridType.Tile;

        private readonly List<(GridType type, Color color)> palette = new();
        private bool showSizeWarning;

        [MenuItem("Tools/BusJam/Level Editor")]
        private static void Open()
        {
            var w = GetWindow<BusJamLevelEditorWindow>("BusJam Level Editor");
            w.minSize = new Vector2(720, 520);
            w.Show();
        }

        private void OnGUI()
        {
            HandleObjectPickerEvents();

            DrawDatabaseHeader();
            EditorGUILayout.Space(8);
            DrawLevelSettings();
            EditorGUILayout.Space(8);
            DrawPalette();
            EditorGUILayout.Space(8);
            DrawGrid();
        }

        private void DrawDatabaseHeader()
        {
            using (new EditorGUILayout.VerticalScope(GUI.skin.box))
            {
                EditorGUILayout.LabelField("Database & Level", EditorStyles.boldLabel);

                // --- Level Database as a normal ObjectField ---
                EditorGUI.BeginChangeCheck();
                var newDb = (LevelDatabase)EditorGUILayout.ObjectField(
                    "Level Database", levelDatabase, typeof(LevelDatabase), false);
                if (EditorGUI.EndChangeCheck())
                {
                    SetDatabase(newDb);   
                }

                // Target level popup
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

        private void DrawLevelSettings()
        {
            using (new EditorGUILayout.VerticalScope(GUI.skin.box))
            {
                EditorGUILayout.LabelField("Level Settings", EditorStyles.boldLabel);

                using (new EditorGUI.DisabledScope(targetLevel == null))
                {
                    EditorGUILayout.BeginHorizontal();
                    int rawW = EditorGUILayout.IntField("Width", width);
                    int rawH = EditorGUILayout.IntField("Height", height);
                    EditorGUILayout.EndHorizontal();

                    showSizeWarning = false;
                    if (rawW > 10 || rawH > 10) showSizeWarning = true;

                    width = Mathf.Clamp(rawW, 1, 10);
                    height = Mathf.Clamp(rawH, 1, 10);

                    float newTL = EditorGUILayout.FloatField("Time Limit (sec)", Mathf.Max(0f, timeLimit));

                    if (grid == null || grid.GetLength(0) != width || grid.GetLength(1) != height)
                    {
                        EnsureGridSize(width, height);
                        SaveAllToLevelData();
                    }

                    if (!Mathf.Approximately(newTL, timeLimit))
                    {
                        timeLimit = newTL;
                        SaveAllToLevelData();
                    }

                    if (showSizeWarning)
                        EditorGUILayout.HelpBox("Max grid size is 10 x 10. Values were clamped.", MessageType.Warning);
                }
            }
        }

        private void DrawPalette()
        {
            using (new EditorGUILayout.VerticalScope(GUI.skin.box))
            {
                EditorGUILayout.LabelField("Palette", EditorStyles.boldLabel);

                if (palette.Count == 0)
                {
                    EditorGUILayout.HelpBox("Palette requires a LevelDatabase with PlaceableObjects.", MessageType.Info);
                    return;
                }

                const int h = 22;
                using (new EditorGUILayout.HorizontalScope())
                {
                    foreach (var (type, color) in palette)
                    {
                        var bg = GUI.backgroundColor;
                        GUI.backgroundColor = brush == type ? new Color(0.8f, 0.95f, 1f) : Color.white;

                        var r = GUILayoutUtility.GetRect(72, h);
                        EditorGUI.DrawRect(r, color);
                        if (GUI.Button(r, type.ToString(), EditorStyles.miniButton))
                            brush = type;

                        GUI.backgroundColor = bg;
                    }
                }

                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(grid == null))
                    {
                        if (GUILayout.Button("Fill Tiles", GUILayout.Height(20)))
                        {
                            ForEachCell((x, y) => grid[x, y] = GridType.Tile);
                            SaveAllToLevelData();
                            Repaint();
                        }
                        if (GUILayout.Button("Clear All", GUILayout.Height(20)))
                        {
                            ForEachCell((x, y) => grid[x, y] = GridType.Empty);
                            SaveAllToLevelData();
                            Repaint();
                        }
                    }
                }
            }
        }

        private void DrawGrid()
        {
            if (grid == null)
            {
                EditorGUILayout.HelpBox("Select/Create a level to initialize.", MessageType.Warning);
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

        private void HandleObjectPickerEvents()
        {
            if (Event.current.commandName == "ObjectSelectorUpdated" &&
                EditorGUIUtility.GetObjectPickerControlID() == DbPickerId)
            {
                var picked = EditorGUIUtility.GetObjectPickerObject() as LevelDatabase;
                if (picked && picked != levelDatabase)
                    SetDatabase(picked);
                Repaint();
            }
        }

        private void SetDatabase(LevelDatabase db)
        {
            levelDatabase = db;
            RebuildPalette();
            RebuildPopup();
            Repaint();
        }

        private void RebuildPalette()
        {
            palette.Clear();

            palette.Add((GridType.Empty, new Color(0.15f, 0.15f, 0.15f)));
            palette.Add((GridType.Tile, new Color(0.35f, 0.55f, 0.35f)));

            if (levelDatabase == null) return;

            foreach (var go in EnumerateGridObjects(levelDatabase))
            {
                if (go == null) continue;
                var t = go.GridType;
                if (t == GridType.Empty || t == GridType.Tile) continue;
                palette.Add((t, go.EditorColor));
            }
        }

        private static IEnumerable<GridObject> EnumerateGridObjects(LevelDatabase db)
        {
            if (!db) yield break;

            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            foreach (var p in db.GetType().GetProperties(flags))
            {
                if (!typeof(IEnumerable).IsAssignableFrom(p.PropertyType)) continue;
                if (!IsEnumerableOf<GridObject>(p.PropertyType)) continue;

                var value = p.GetValue(db) as IEnumerable;
                if (value == null) continue;

                foreach (var item in value)
                    if (item is GridObject go) yield return go;
            }

            foreach (var f in db.GetType().GetFields(flags))
            {
                if (!typeof(IEnumerable).IsAssignableFrom(f.FieldType)) continue;
                if (!IsEnumerableOf<GridObject>(f.FieldType)) continue;

                var value = f.GetValue(db) as IEnumerable;
                if (value == null) continue;

                foreach (var item in value)
                    if (item is GridObject go) yield return go;
            }

            static bool IsEnumerableOf<T>(Type t)
            {
                if (t.IsArray) return t.GetElementType() == typeof(T);
                if (t.IsGenericType && typeof(IEnumerable<>).IsAssignableFrom(t.GetGenericTypeDefinition()))
                    return t.GetGenericArguments()[0] == typeof(T);
                return t.GetInterfaces().Any(i =>
                    i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>) &&
                    i.GetGenericArguments()[0] == typeof(T));
            }
        }

        private void RebuildPopup()
        {
            targetLevel = null;
            popupIndex = -1;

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

            EnsureGridSize(width, height);
            Array.Clear(grid, 0, grid.Length);

            var gen = targetLevel.GeneratorInformation;
            if (gen != null)
            {
                foreach (var info in gen)
                {
                    var p = info.GridPosition;
                    if (p.X >= 0 && p.X < width && p.Y >= 0 && p.Y < height)
                        grid[p.X, p.Y] = info.GridType;
                }
            }

            Repaint();
        }

        private void SaveAllToLevelData()
        {
            if (targetLevel == null || grid == null) return;

            var list = new List<LevelGeneratorInformation>(width * height);
            ForEachCell((x, y) =>
            {
                var t = grid[x, y];
                if (t == GridType.Empty) return;
                list.Add(new LevelGeneratorInformation(t, new GridPosition(x, y), CharacterStatusType.None));
            });

            targetLevel.EditorApply(width, height, timeLimit, list.ToArray());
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

            asset.EditorApply(width, height, timeLimit, Array.Empty<LevelGeneratorInformation>());

            int idx = levelDatabase.EditorAppendLevel(asset);

            var finalName = $"{levelDatabase.name} Level {idx + 1}";
            var currentPath = AssetDatabase.GetAssetPath(asset);
            AssetDatabase.RenameAsset(currentPath, finalName);
            AssetDatabase.SaveAssets();

            targetLevel = asset;
            RebuildPopup();
            PullFromLevelData();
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

        private static bool hookInstalled;
        private static LevelData cachedAssign;

        private void AssignDebugAndPlay()
        {
            if (targetLevel == null)
            {
                Debug.LogWarning("[LevelEditor] Select a level to test.");
                return;
            }

            var svc = FindObjectOfType<LevelService>(true);
            if (!svc)
            {
                Debug.LogWarning("[LevelEditor] LevelService not found in scene.");
                return;
            }

            svc.DebugLevelData = targetLevel;
            svc.AutoLoadDebugOnStart = true;
            EditorUtility.SetDirty(svc);

            cachedAssign = targetLevel;

            if (!hookInstalled)
            {
                EditorApplication.playModeStateChanged += OnPlayState;
                hookInstalled = true;
            }

            EditorApplication.isPlaying = true;
        }

        private static void OnPlayState(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredEditMode) return;

            var level = UnityEngine.Object.FindObjectOfType<LevelService>(true);
            if (!level) return;

            if (level.DebugLevelData == cachedAssign)
                level.DebugLevelData = null;
            level.AutoLoadDebugOnStart = false;

            EditorUtility.SetDirty(level);
            Debug.Log("[LevelEditor] Cleared LevelService debug assignment.");
        }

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
            return f.type == default ? new Color(0.2f, 0.2f, 0.2f) : f.color;
        }
    }
}
#endif
