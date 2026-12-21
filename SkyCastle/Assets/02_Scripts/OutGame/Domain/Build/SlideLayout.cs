using System.Collections.Generic;

namespace SkyCastle.Domain
{
    /// <summary>슬라이드에 붙인 파츠. 칸마다 파츠 하나.</summary>
    public sealed class SlideLayout
    {
        // 저장은 업그레이드 표에 "part:x:y:id" 키로 함께 넣는다. 서버 표를 바꾸지 않고 저장하기 위한 임시 방법.
        private const string KeyPrefix = "part:";

        private readonly Dictionary<PartCell, string> _parts = new Dictionary<PartCell, string>();

        public IReadOnlyDictionary<PartCell, string> Parts => _parts;

        public bool Has(PartCell cell) => _parts.ContainsKey(cell);

        public string IdAt(PartCell cell) => _parts.TryGetValue(cell, out var id) ? id : null;

        public int Count(string id)
        {
            var count = 0;
            foreach (var placed in _parts.Values)
            {
                if (placed == id)
                {
                    count++;
                }
            }

            return count;
        }

        public void Place(PartCell cell, string id) => _parts[cell] = id;

        public bool Remove(PartCell cell) => _parts.Remove(cell);

        public static bool IsLayoutKey(string key) => key.StartsWith(KeyPrefix);

        public void WriteTo(Dictionary<string, int> target)
        {
            foreach (var pair in _parts)
            {
                target[$"{KeyPrefix}{pair.Key.X}:{pair.Key.Y}:{pair.Value}"] = 1;
            }
        }

        public void ReadFrom(Dictionary<string, int> source)
        {
            _parts.Clear();
            foreach (var key in source.Keys)
            {
                if (!IsLayoutKey(key))
                {
                    continue;
                }

                var fields = key.Substring(KeyPrefix.Length).Split(':');
                if (fields.Length == 3 && int.TryParse(fields[0], out var x) && int.TryParse(fields[1], out var y))
                {
                    _parts[new PartCell(x, y)] = fields[2];
                }
            }
        }
    }
}
