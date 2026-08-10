using System;
using System.Collections;
using UnityEngine;

namespace StudioMapThumbnail
{
    internal static class CallUtil
    {
        private static MonoBehaviour _host;

        public static void Init(MonoBehaviour host) => _host = host;

        public static void DelayCall(int delayFrames, Action function)
        {
            if (_host != null)
                _host.StartCoroutine(DelayRoutine(delayFrames, function));
        }

        private static IEnumerator DelayRoutine(int delayFrames, Action function)
        {
            for (int i = 0; i < delayFrames; i++)
                yield return null;
            try
            {
                function?.Invoke();
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
        }
    }
}
