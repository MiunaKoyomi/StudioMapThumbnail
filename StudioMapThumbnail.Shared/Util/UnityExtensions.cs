using UnityEngine;

namespace StudioMapThumbnail
{
    internal static class UnityExtensions
    {
        public static T GetOrAddComponent<T>(this GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        public static T GetOrAddComponent<T>(this Component comp) where T : Component
        {
            return comp.gameObject.GetOrAddComponent<T>();
        }

        public static Vector2 AssignX(this Vector2 p, float x)
        {
            p.x = x;
            return p;
        }

        public static Vector2 AssignY(this Vector2 p, float y)
        {
            p.y = y;
            return p;
        }

        public static Vector2 AddX(this Vector2 p, float x)
        {
            p.x += x;
            return p;
        }

        public static Vector2 AddY(this Vector2 p, float y)
        {
            p.y += y;
            return p;
        }

        public static Vector3 AddY(this Vector3 p, float y)
        {
            p.y += y;
            return p;
        }
    }
}
