using UnityEngine;
using System.IO;

public class ScreenshotCapture : MonoBehaviour
{
    public KeyCode captureKey = KeyCode.F12; // Key to press for screenshot
    public string folderName = "GameScreenshots";


    // Portrait sizes
    [SerializeField] private Vector2Int[] portraitSizes = {
        new Vector2Int(1080, 1920),
        new Vector2Int(720, 1280),
        new Vector2Int(1440, 2560)
    };

    // Landscape sizes
    [SerializeField] private Vector2Int[] landscapeSizes = {
        new Vector2Int(1920, 1080),
        new Vector2Int(1280, 720),
        new Vector2Int(2560, 1440)
    };

    public void CaptureAndResize()
    {
        string folderPath = Path.Combine(Application.dataPath, folderName);
        if (!Directory.Exists(folderPath))
            Directory.CreateDirectory(folderPath);

        string timestamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string originalPath = Path.Combine(folderPath, $"screenshot_{timestamp}.png");

        ScreenCapture.CaptureScreenshot(originalPath);
        Debug.Log($"Captured original screenshot: {originalPath}");

        StartCoroutine(ResizeAfterSave(originalPath, folderPath, timestamp));
    }

    System.Collections.IEnumerator ResizeAfterSave(string originalPath, string folderPath, string timestamp)
    {
        yield return new WaitForSeconds(0.5f);

        byte[] imageBytes = File.ReadAllBytes(originalPath);
        Texture2D tex = new Texture2D(2, 2);
        tex.LoadImage(imageBytes);

        bool isPortrait = tex.height > tex.width;
        Vector2Int[] sizes = isPortrait ? portraitSizes : landscapeSizes;

        foreach (var size in sizes)
        {
            Texture2D resized = ResizeTexture(tex, size.x, size.y);
            string resizedPath = Path.Combine(folderPath, $"screenshot_{size.x}x{size.y}_{timestamp}.png");
            File.WriteAllBytes(resizedPath, resized.EncodeToPNG());
            Debug.Log($"Saved resized screenshot: {resizedPath}");
        }
    }

    Texture2D ResizeTexture(Texture2D source, int newWidth, int newHeight)
    {
        RenderTexture rt = new RenderTexture(newWidth, newHeight, 24);
        RenderTexture.active = rt;
        Graphics.Blit(source, rt);
        Texture2D result = new Texture2D(newWidth, newHeight);
        result.ReadPixels(new Rect(0, 0, newWidth, newHeight), 0, 0);
        result.Apply();
        RenderTexture.active = null;
        rt.Release();
        return result;
    }
}
