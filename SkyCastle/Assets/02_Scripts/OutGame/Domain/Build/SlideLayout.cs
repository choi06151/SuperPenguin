using System.Collections.Generic;

namespace SkyCastle.Domain
{
    /// <summary>슬라이드와 점프대에 붙인 파츠. 자리마다 파츠 하나.</summary>
    public sealed class SlideLayout
    {
        // 저장은 업그레이드 표에 "part:s번호:id"(슬라이드)·"part:r번호:id"(점프대) 키로 함께 넣는다. 서버 표를 바꾸지 않고 저장하기 위한 임시 방법.
        // 예전 격자 배치 키 "part:x:y:id"는 읽지 않는다. 자리가 없어져 되살릴 수 없다.
        private const string KeyPrefix = "part:";
        private const char SlideMark = 's';
        private const char RampMark = 'r';

        private readonly Dictionary<PartSlot, string> _parts = new Dictionary<PartSlot, string>();

        public IReadOnlyDictionary<PartSlot, string> Parts => _parts;

        public bool Has(PartSlot slot) => _parts.ContainsKey(slot);

        public string IdAt(PartSlot slot) => _parts.TryGetValue(slot, out var id) ? id : null;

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

        public void Place(PartSlot slot, string id) => _parts[slot] = id;

        public bool Remove(PartSlot slot) => _parts.Remove(slot);

        public static bool IsLayoutKey(string key) => key.StartsWith(KeyPrefix);

        public void WriteTo(Dictionary<string, int> target)
        {
            foreach (var pair in _parts)
            {
                target[$"{KeyPrefix}{(pair.Key.OnRamp ? RampMark : SlideMark)}{pair.Key.Index}:{pair.Value}"] = 1;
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
                if (fields.Length == 2 && fields[0].Length > 1 && (fields[0][0] == SlideMark || fields[0][0] == RampMark)
                    && int.TryParse(fields[0].Substring(1), out var index))
                {
                    _parts[new PartSlot(fields[0][0] == RampMark, index)] = fields[1];
                }
            }
        }
    }
}
