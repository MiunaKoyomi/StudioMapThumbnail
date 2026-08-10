using System.Reflection;
using Studio;
using UnityEngine;

namespace StudioMapThumbnail
{
    internal static class MapListAccess
    {
        private static readonly FieldInfo TransformRootField =
            typeof(MapList).GetField("transformRoot", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        private static readonly FieldInfo ObjectNodeField =
            typeof(MapList).GetField("objectNode", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        public static Transform GetTransformRoot(MapList list)
        {
            if (list == null || TransformRootField == null)
                return null;
            return TransformRootField.GetValue(list) as Transform;
        }

        public static GameObject GetObjectNode(MapList list)
        {
            if (list == null || ObjectNodeField == null)
                return null;
            return ObjectNodeField.GetValue(list) as GameObject;
        }
    }
}
