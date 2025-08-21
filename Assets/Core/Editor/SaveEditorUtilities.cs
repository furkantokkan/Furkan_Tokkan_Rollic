#if UNITY_EDITOR
using Core.Runtime.Utilities; 
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Core.EditorUtilities
{
    public static class SaveEditorUtilities
    {
        private const string SaveSubFolder = "save";
        private const string SaveFileName = "save.dat";

        private static string SaveFolderPath =>
            Path.Combine(Application.persistentDataPath, SaveSubFolder);

        private static string SaveFilePath =>
            Path.Combine(SaveFolderPath, SaveFileName);

        [MenuItem("Tools/Core/Save/Reset Save", priority = 0)]
        private static void ResetSave()
        {
            if (!EditorUtility.DisplayDialog(
                    "Reset Save",
                    $"Delete current save file?\n\n{SaveFilePath}",
                    "Delete", "Cancel"))
                return;

            try
            {
                if (File.Exists(SaveFilePath))
                {
                    File.Delete(SaveFilePath);
                    Debug.Log($"[Save] Deleted: {SaveFilePath}");
                }
                else
                {
                    Debug.Log("[Save] No save file found to delete.");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[Save] Delete failed: {e.Message}");
            }

            try
            {
                SaveManager.DeleteSaveFile();
            }
            catch { /* ignore if SaveManager not initialized */ }

            AssetDatabase.Refresh();
        }

        [MenuItem("Tools/Core/Save/Open Save Folder", priority = 1)]
        private static void OpenSaveFolder()
        {
#if UNITY_EDITOR_WIN
            EditorUtility.RevealInFinder(SaveFolderPath.Replace("/", "\\"));
#else
            EditorUtility.RevealInFinder(SaveFolderPath);
#endif
        }

        [MenuItem("Tools/Core/Save/Print Info (if loaded)", priority = 2)]
        private static void PrintInfo()
        {
            try
            {
                SaveManager.PrintInfo();
            }
            catch
            {
                Debug.Log("[Save] SaveManager is not initialized.");
            }
        }

        [MenuItem("Tools/Core/Save/Copy Path to Clipboard", priority = 3)]
        private static void CopyPath()
        {
            EditorGUIUtility.systemCopyBuffer = SaveFilePath;
            Debug.Log($"[Save] Copied path: {SaveFilePath}");
        }
    }
}
#endif
