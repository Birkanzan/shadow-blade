using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace ShadowBlade.EditorTools
{
    /// <summary>
    /// Game penceresini tek tıkla 1920x1080 (16:9) çözünürlüğe ayarlar.
    /// Unity bunun için genel bir API sunmadığından editörün iç sınıflarına yansıma ile erişir;
    /// Unity sürümü değişip bu iç yapı bulunamazsa uyarı verir ve hiçbir şeyi bozmaz.
    /// </summary>
    public static class GameViewResolution
    {
        private const int Width = 1920;
        private const int Height = 1080;
        private const string Label = "Gölge Yolu 16:9";

        [MenuItem("Shadow Blade/Game View 1920x1080 (16:9)")]
        public static void SetFullHd()
        {
            try
            {
                Assembly editor = typeof(Editor).Assembly;
                Type sizesType = editor.GetType("UnityEditor.GameViewSizes");
                Type singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
                object sizes = singleton.GetProperty("instance").GetValue(null);
                object group = sizesType.GetProperty("currentGroup").GetValue(sizes);
                Type groupType = group.GetType();

                int index = FindSize(group, groupType);
                if (index < 0)
                {
                    Type sizeType = editor.GetType("UnityEditor.GameViewSize");
                    Type sizeKind = editor.GetType("UnityEditor.GameViewSizeType");
                    object fixedRes = Enum.Parse(sizeKind, "FixedResolution");
                    object size = Activator.CreateInstance(sizeType, fixedRes, Width, Height, Label);
                    groupType.GetMethod("AddCustomSize").Invoke(group, new[] { size });
                    sizesType.GetMethod("SaveToHDD")?.Invoke(sizes, null);
                    index = FindSize(group, groupType);
                }

                Type gameViewType = editor.GetType("UnityEditor.GameView");
                EditorWindow gameView = EditorWindow.GetWindow(gameViewType);
                PropertyInfo selected = gameViewType.GetProperty("selectedSizeIndex",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                selected.SetValue(gameView, index);
                gameView.Repaint();
                Debug.Log($"Game penceresi {Width}x{Height} (16:9) olarak ayarlandı.");
            }
            catch (Exception e)
            {
                Debug.LogWarning("Game penceresi çözünürlüğü otomatik ayarlanamadı. Game penceresinin üstündeki " +
                                 "çözünürlük menüsünden 16:9 veya 1920x1080 seçin.\n" + e.Message);
            }
        }

        private static int FindSize(object group, Type groupType)
        {
            int total = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null);
            MethodInfo getSize = groupType.GetMethod("GetGameViewSize");
            for (int i = 0; i < total; i++)
            {
                object size = getSize.Invoke(group, new object[] { i });
                Type t = size.GetType();
                int w = (int)t.GetProperty("width").GetValue(size);
                int h = (int)t.GetProperty("height").GetValue(size);
                string kind = t.GetProperty("sizeType").GetValue(size).ToString();
                if (w == Width && h == Height && kind == "FixedResolution")
                    return i;
            }
            return -1;
        }
    }
}
