using System;
using System.Collections.Generic;

namespace SkyCastle.Domain
{
    /// <summary>슬라이드와 점프대에 붙인 파츠. 자리마다 파츠 하나.</summary>
    public sealed class SlideLayout
    {
        // 저장은 업그레이드 표에 "part:s번호:id"(슬라이드)·"part:r번호:id"(점프대) 키로 함께 넣는다. 서버 표를 바꾸지 않고 저장하기 위한 임시 방법.
        // 값은 파츠 레벨이다. 예전 저장은 모두 1이라 그대로 레벨 1로 읽힌다.
        // 예전 격자 배치 키 "part:x:y:id"는 읽지 않는다. 자리가 없어져 되살릴 수 없다.
        private const string KeyPrefix = "part:";
        private const char SlideMark = 's';
        private const char RampMark = 'r';

        private readonly Dictionary<PartSlot, PlacedPart> _parts = new Dictionary<PartSlot, PlacedPart>();

        public IReadOnlyDictionary<PartSlot, PlacedPart> Parts => _parts;

        public bool Has(PartSlot slot) => _parts.ContainsKey(slot);

        public string IdAt(PartSlot slot) => _parts.TryGetValue(slot, out var part) ? part.Id : null;

        /// <summary>그 자리 파츠의 레벨. 비었으면 0.</summary>
        public int LevelAt(PartSlot slot) => _parts.TryGetValue(slot, out var part) ? part.Level : 0;

        /// <summary>같은 파츠를 지금까지 산 개수. 합친 것도 센다(레벨의 합).</summary>
        public int Count(string id)
        {
            var count = 0;
            foreach (var placed in _parts.Values)
            {
                if (placed.Id == id)
                {
                    count += placed.Level;
                }
            }

            return count;
        }

        /// <summary>빈 자리면 붙이고, 같은 파츠가 있으면 합쳐 레벨을 올린다.</summary>
        public void Place(PartSlot slot, string id) => _parts[slot] = new PlacedPart(id, LevelAt(slot) + 1);

        public bool Remove(PartSlot slot) => _parts.Remove(slot);

        public static bool IsLayoutKey(string key) => key.StartsWith(KeyPrefix);

        public void WriteTo(Dictionary<string, int> target)
        {
            foreach (var pair in _parts)
            {
                target[$"{KeyPrefix}{(pair.Key.OnRamp ? RampMark : SlideMark)}{pair.Key.Index}:{pair.Value.Id}"] = pair.Value.Level;
            }
        }

        public void ReadFrom(Dictionary<string, int> source)
        {
            _parts.Clear();
            foreach (var pair in source)
            {
                var key = pair.Key;
                if (!IsLayoutKey(key))
                {
                    continue;
                }

                var fields = key.Substring(KeyPrefix.Length).Split(':');
                if (fields.Length == 2 && fields[0].Length > 1 && (fields[0][0] == SlideMark || fields[0][0] == RampMark)
                    && int.TryParse(fields[0].Substring(1), out var index))
                {
                    _parts[new PartSlot(fields[0][0] == RampMark, index)] = new PlacedPart(fields[1], Math.Max(1, pair.Value));
                }
            }
        }
    }
}
