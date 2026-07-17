using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    public class ContextMenuActionsInvoker : MonoBehaviour
    {
        #region VARIABLES

        [Header("VARIABLES")]
        [SerializeField] private TMP_FontAsset TextMeshToSet;

        [SerializeField] private int ImageMaxSizeToSet = 512;
        [SerializeField, Range(0, 100)] private int ImageCompressorQualityToSet = 50;

        [SerializeField] private List<TextMeshHistroyListClass> textMeshHistroyListClasses = new List<TextMeshHistroyListClass>();
        [SerializeField] private List<ImageHistoryListClass> imageHistoryListClasses = new List<ImageHistoryListClass>();

        #endregion

        #region CONTEXT MENUS

        [ContextMenu("Set Text Mesh Font")]
        private void SetTextMeshFont()
        {
            var textMeshes = FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            if (textMeshes != null && textMeshes.Length > 0)
            {
                for (int i = 0; i < textMeshes.Length; i++)
                {
                    if (textMeshes[i] != null)
                    {
                        var existing = textMeshHistroyListClasses.FirstOrDefault(x => x.TextMesh == textMeshes[i]);
                        if (existing == null)
                        {
                            TextMeshHistroyListClass newEntry = new TextMeshHistroyListClass();
                            newEntry.TextMesh = textMeshes[i];
                            newEntry.LastFont = textMeshes[i].font;
                            textMeshHistroyListClasses.Add(newEntry);

                            textMeshes[i].font = TextMeshToSet;
                        }
                    }
                }
            }

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                EditorUtility.SetDirty(this);
            }
#endif
        }

        [ContextMenu("Reset Text Mesh Font")]
        private void ResetTextMeshFont()
        {
            if (textMeshHistroyListClasses != null && textMeshHistroyListClasses.Count > 0)
            {
                for (int i = 0; i < textMeshHistroyListClasses.Count; i++)
                {
                    if (textMeshHistroyListClasses[i] != null && textMeshHistroyListClasses[i].TextMesh != null)
                    {
                        textMeshHistroyListClasses[i].TextMesh.font = textMeshHistroyListClasses[i].LastFont;
                    }
                }

                textMeshHistroyListClasses.Clear();
            }

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                EditorUtility.SetDirty(this);
            }
#endif
        }

#if UNITY_EDITOR
        [ContextMenu("Set Image Quality")]
        private void SetImageQuality()
        {
            var images = FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (images != null && images.Length > 0)
            {
                foreach (var img in images)
                {
                    if (img != null && img.sprite != null && img.sprite.texture != null)
                    {
                        string path = AssetDatabase.GetAssetPath(img.sprite.texture);
                        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                        if (importer != null)
                        {
                            var existing = imageHistoryListClasses.FirstOrDefault(x => x.TexturePath == path);
                            if (existing == null)
                            {
                                ImageHistoryListClass newEntry = new ImageHistoryListClass();
                                newEntry.TexturePath = path;
                                newEntry.LastMaxSize = importer.maxTextureSize;
                                newEntry.LastCompressorQuality = importer.compressionQuality;
                                imageHistoryListClasses.Add(newEntry);
                            }

                            importer.maxTextureSize = ImageMaxSizeToSet;
                            importer.compressionQuality = ImageCompressorQualityToSet;
                            importer.SaveAndReimport();
                        }
                    }
                }
            }
            EditorUtility.SetDirty(this);
        }

        [ContextMenu("Reset Image Quality")]
        private void ResetImageQuality()
        {
            foreach (var entry in imageHistoryListClasses)
            {
                var importer = AssetImporter.GetAtPath(entry.TexturePath) as TextureImporter;
                if (importer != null)
                {
                    importer.maxTextureSize = entry.LastMaxSize;
                    importer.compressionQuality = entry.LastCompressorQuality;
                    importer.SaveAndReimport();
                }
            }
            imageHistoryListClasses.Clear();
            EditorUtility.SetDirty(this);
        }
#endif

        #endregion

        #region SUB CLASSES

        [System.Serializable]
        public class TextMeshHistroyListClass
        {
            public TextMeshProUGUI TextMesh;
            public TMP_FontAsset LastFont;
        }

        [System.Serializable]
        public class ImageHistoryListClass
        {
            public string TexturePath;
            public int LastMaxSize;
            public int LastCompressorQuality;
        }

        #endregion
    }
}