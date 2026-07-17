using UnityEngine;
using UnityEditor;
using System.IO;

[CustomEditor(typeof(ScreenshotCapture))]
public class ScreenshotCaptureEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        ScreenshotCapture script = (ScreenshotCapture)target;

        if (GUILayout.Button("📸 Capture Screenshot Now"))
        {
            script.CaptureAndResize();
        }

        if (GUILayout.Button("📂 Open Screenshot Folder"))
        {
            string folderPath = Path.Combine(Application.dataPath, script.folderName);
            if (!Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);

            EditorUtility.RevealInFinder(folderPath);
        }
    }
}
