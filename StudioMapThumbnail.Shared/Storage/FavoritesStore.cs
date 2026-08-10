using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace StudioMapThumbnail
{
    /// <summary>
    /// 收藏：mapNo + 跨语言稳定 id（fileName）。
    /// 兼容旧格式 [1,2,3]；新格式 [{"n":1,"f":"Pool"},...]。
    /// </summary>
    internal sealed class FavoritesStore
    {
        private sealed class Entry
        {
            public int MapNo;
            public string StableId;
        }

        private readonly string _gameId;
        private readonly List<Entry> _order = new List<Entry>();
        private readonly HashSet<int> _set = new HashSet<int>();

        public FavoritesStore(string gameId)
        {
            _gameId = gameId;
            Load();
        }

        public IList<int> Items
        {
            get
            {
                var list = new List<int>(_order.Count);
                for (int i = 0; i < _order.Count; i++)
                    list.Add(_order[i].MapNo);
                return list;
            }
        }

        public bool Contains(int mapNo) => _set.Contains(mapNo);

        public bool Toggle(int mapNo, string stableId)
        {
            if (_set.Contains(mapNo))
            {
                _set.Remove(mapNo);
                for (int i = _order.Count - 1; i >= 0; i--)
                {
                    if (_order[i].MapNo == mapNo)
                        _order.RemoveAt(i);
                }

                Save();
                return false;
            }

            _set.Add(mapNo);
            _order.Add(new Entry
            {
                MapNo = mapNo,
                StableId = string.IsNullOrEmpty(stableId) ? null : stableId
            });
            Save();
            return true;
        }

        public void Remove(int mapNo)
        {
            if (!_set.Remove(mapNo))
                return;
            for (int i = _order.Count - 1; i >= 0; i--)
            {
                if (_order[i].MapNo == mapNo)
                    _order.RemoveAt(i);
            }

            Save();
        }

        /// <summary>
        /// 列表重建后：用 fileName 把失效的 mapNo 重绑到当前会话；并回填缺失的 stableId。
        /// </summary>
        public void Remap(Func<int, string> getStableId, Func<string, int> findKeyByStableId)
        {
            if (getStableId == null || findKeyByStableId == null)
                return;

            bool changed = false;
            var seen = new HashSet<int>();
            var next = new List<Entry>(_order.Count);

            for (int i = 0; i < _order.Count; i++)
            {
                Entry e = _order[i];
                int mapNo = e.MapNo;
                string sid = e.StableId;

                string liveSid = getStableId(mapNo);
                if (!string.IsNullOrEmpty(liveSid))
                {
                    if (!string.Equals(sid, liveSid, StringComparison.Ordinal))
                    {
                        sid = liveSid;
                        changed = true;
                    }
                }
                else if (!string.IsNullOrEmpty(sid))
                {
                    int remapped = findKeyByStableId(sid);
                    if (remapped >= 0 && remapped != mapNo)
                    {
                        Log.Info("Favorite remap " + mapNo + " → " + remapped + " via " + sid);
                        mapNo = remapped;
                        changed = true;
                        liveSid = getStableId(mapNo);
                        if (!string.IsNullOrEmpty(liveSid))
                            sid = liveSid;
                    }
                }

                if (!seen.Add(mapNo))
                {
                    changed = true;
                    continue;
                }

                next.Add(new Entry { MapNo = mapNo, StableId = sid });
            }

            if (!changed && next.Count == _order.Count)
                return;

            _order.Clear();
            _set.Clear();
            for (int i = 0; i < next.Count; i++)
            {
                _order.Add(next[i]);
                _set.Add(next[i].MapNo);
            }

            Save();
        }

        private void Load()
        {
            _order.Clear();
            _set.Clear();
            string path = PluginPaths.FavoritesPath(_gameId);
            if (!File.Exists(path))
                return;
            try
            {
                string text = File.ReadAllText(path).Trim();
                if (text.Length < 2 || text[0] != '[')
                    return;

                // 新格式：含 "n":
                if (text.IndexOf("\"n\"", StringComparison.Ordinal) >= 0)
                {
                    LoadObjectArray(text);
                    return;
                }

                // 旧格式：[1,2,3]
                text = text.Substring(1, text.Length - 2);
                foreach (string part in text.Split(','))
                {
                    string s = part.Trim();
                    if (s.Length == 0)
                        continue;
                    int n;
                    if (int.TryParse(s, out n) && _set.Add(n))
                        _order.Add(new Entry { MapNo = n, StableId = null });
                }
            }
            catch (Exception ex)
            {
                Log.Error("Favorites load failed: " + ex.Message);
            }
        }

        private void LoadObjectArray(string text)
        {
            // 极简解析：按 {"n":…,"f":"…"} 块切
            int i = 0;
            while (i < text.Length)
            {
                int start = text.IndexOf('{', i);
                if (start < 0)
                    break;
                int end = text.IndexOf('}', start + 1);
                if (end < 0)
                    break;
                string block = text.Substring(start + 1, end - start - 1);
                i = end + 1;

                int mapNo = int.MinValue;
                string sid = null;
                foreach (string raw in block.Split(','))
                {
                    string piece = raw.Trim();
                    if (piece.StartsWith("\"n\"", StringComparison.Ordinal))
                    {
                        int colon = piece.IndexOf(':');
                        if (colon >= 0)
                            int.TryParse(piece.Substring(colon + 1).Trim(), out mapNo);
                    }
                    else if (piece.StartsWith("\"f\"", StringComparison.Ordinal))
                    {
                        int colon = piece.IndexOf(':');
                        if (colon >= 0)
                            sid = Unquote(piece.Substring(colon + 1).Trim());
                    }
                }

                if (mapNo == int.MinValue || !_set.Add(mapNo))
                    continue;
                _order.Add(new Entry
                {
                    MapNo = mapNo,
                    StableId = string.IsNullOrEmpty(sid) ? null : sid
                });
            }
        }

        private static string Unquote(string s)
        {
            if (string.IsNullOrEmpty(s))
                return s;
            s = s.Trim();
            if (s.Length >= 2 && s[0] == '"' && s[s.Length - 1] == '"')
                return s.Substring(1, s.Length - 2).Replace("\\\"", "\"");
            return s;
        }

        private static string Quote(string s)
        {
            if (s == null)
                return "\"\"";
            return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        }

        private void Save()
        {
            var sb = new StringBuilder();
            sb.Append('[');
            for (int i = 0; i < _order.Count; i++)
            {
                if (i > 0)
                    sb.Append(',');
                Entry e = _order[i];
                sb.Append("{\"n\":");
                sb.Append(e.MapNo);
                sb.Append(",\"f\":");
                sb.Append(Quote(e.StableId ?? ""));
                sb.Append('}');
            }
            sb.Append(']');
            File.WriteAllText(PluginPaths.FavoritesPath(_gameId), sb.ToString());
        }
    }
}
