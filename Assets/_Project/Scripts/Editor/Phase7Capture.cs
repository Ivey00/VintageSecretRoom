#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace VintageSecretRoom.Editor
{
    public static class Phase7Capture
    {
        public static object SetResolution(int width, int height)
        {
            var assembly = typeof(EditorWindow).Assembly; var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy;
            var sizesType = assembly.GetType("UnityEditor.GameViewSizes"); var sizes = sizesType.GetProperty("instance", flags).GetValue(null);
            var groupType = assembly.GetType("UnityEditor.GameViewSizeGroupType"); var group = sizesType.GetMethod("GetGroup", flags).Invoke(sizes, new[] { Enum.Parse(groupType, "Standalone") });
            int total = (int)group.GetType().GetMethod("GetTotalCount", flags).Invoke(group, null), index = -1;
            var sizeType = assembly.GetType("UnityEditor.GameViewSize");
            for (int i = 0; i < total; i++) { var size = group.GetType().GetMethod("GetGameViewSize", flags).Invoke(group, new object[] { i }); if ((int)sizeType.GetProperty("width", flags).GetValue(size) == width && (int)sizeType.GetProperty("height", flags).GetValue(size) == height) { index = i; break; } }
            if (index < 0)
            {
                var kind = assembly.GetType("UnityEditor.GameViewSizeType"); var constructor = sizeType.GetConstructor(flags, null, new[] { kind, typeof(int), typeof(int), typeof(string) }, null);
                var size = constructor.Invoke(new object[] { Enum.Parse(kind, "FixedResolution"), width, height, "VintageSecretRoom " + width + "x" + height }); group.GetType().GetMethod("AddCustomSize", flags).Invoke(group, new[] { size }); index = total;
            }
            var viewType = assembly.GetType("UnityEditor.GameView"); var view = EditorWindow.GetWindow(viewType); viewType.GetProperty("selectedSizeIndex", flags).SetValue(view, index); view.Focus(); view.Repaint(); return new { width, height, index };
        }
    }
}
#endif
