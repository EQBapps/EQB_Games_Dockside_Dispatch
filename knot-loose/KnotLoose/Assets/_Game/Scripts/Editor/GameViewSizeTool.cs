using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace KnotLoose.EditorTools
{
    /// <summary>
    /// Sets the Game view to an exact resolution, for checking the layout at every screen size (PLAN.md, screen-size test
    /// matrix) and for store captures. Unity has no public API for this, so it goes through the Game view's internals by
    /// reflection: the size is added to the current platform's list once ("KL 1080x2400"), then selected.
    /// Script: KnotLoose.EditorTools.GameViewSizeTool.Set(1080, 2400)
    /// </summary>
    public static class GameViewSizeTool
    {
        private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        public static string Set(int width, int height)
        {
            var asm = typeof(Editor).Assembly;
            var sizesType = asm.GetType("UnityEditor.GameViewSizes");
            var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            var sizes = singleton.GetProperty("instance", Any).GetValue(null);
            var groupType = sizesType.GetProperty("currentGroupType", Any).GetValue(sizes);
            var group = sizesType.GetMethod("GetGroup", Any).Invoke(sizes, new[] { groupType });
            var g = group.GetType();
            int total = (int)g.GetMethod("GetTotalCount", Any).Invoke(group, null);
            string label = $"KL {width}x{height}";
            int index = -1;
            for (int i = 0; i < total; i++)
            {
                var size = g.GetMethod("GetGameViewSize", Any).Invoke(group, new object[] { i });
                var st = size.GetType();
                if ((int)st.GetProperty("width", Any).GetValue(size) == width &&
                    (int)st.GetProperty("height", Any).GetValue(size) == height &&
                    st.GetProperty("sizeType", Any).GetValue(size).ToString() == "FixedResolution")
                {
                    index = i;
                    break;
                }
            }
            if (index < 0)
            {
                var sizeType = asm.GetType("UnityEditor.GameViewSize");
                var kindType = asm.GetType("UnityEditor.GameViewSizeType");
                var fixedRes = Enum.Parse(kindType, "FixedResolution");
                var newSize = Activator.CreateInstance(sizeType, fixedRes, width, height, label);
                g.GetMethod("AddCustomSize", Any).Invoke(group, new[] { newSize });
                index = total;
            }

            var gvType = asm.GetType("UnityEditor.GameView");
            var gv = EditorWindow.GetWindow(gvType, false, null, false);
            var prop = gvType.GetProperty("selectedSizeIndex", Any);
            if (prop != null && prop.CanWrite) prop.SetValue(gv, index);
            else gvType.GetMethod("SizeSelectionCallback", Any)?.Invoke(gv, new object[] { index, null });
            gv.Repaint();
            return $"Game view {width}x{height} (size {index})";
        }
    }
}
