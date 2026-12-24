using System.Collections.Generic;

namespace SkyCastle.Domain
{
    /// <summary>점프대 모양. 슬라이드 끝에서부터 차례로 이어 붙인 조각의 순서.</summary>
    public sealed class RampLayout
    {
        // 저장은 업그레이드 표에 "ramp:순서:id" 키로 함께 넣는다. 파츠 배치와 같은 임시 방법.
        private const string KeyPrefix = "ramp:";

        private readonly List<string> _pieces = new List<string>();

        public IReadOnlyList<string> Pieces => _pieces;

        public int Count(string id)
        {
            var count = 0;
            foreach (var piece in _pieces)
            {
                if (piece == id)
                {
                    count++;
                }
            }

            return count;
        }

        public void Add(string id) => _pieces.Add(id);

        public void Replace(int index, string id) => _pieces[index] = id;

        public string RemoveLast()
        {
            if (_pieces.Count == 0)
            {
                return null;
            }

            var id = _pieces[_pieces.Count - 1];
            _pieces.RemoveAt(_pieces.Count - 1);
            return id;
        }

        public static bool IsLayoutKey(string key) => key.StartsWith(KeyPrefix);

        public void WriteTo(Dictionary<string, int> target)
        {
            for (var i = 0; i < _pieces.Count; i++)
            {
                target[$"{KeyPrefix}{i}:{_pieces[i]}"] = 1;
            }
        }

        public void ReadFrom(Dictionary<string, int> source)
        {
            _pieces.Clear();
            var found = new SortedDictionary<int, string>();
            foreach (var key in source.Keys)
            {
                if (!IsLayoutKey(key))
                {
                    continue;
                }

                var fields = key.Substring(KeyPrefix.Length).Split(':');
                if (fields.Length == 2 && int.TryParse(fields[0], out var index))
                {
                    found[index] = fields[1];
                }
            }

            _pieces.AddRange(found.Values);
        }
    }
}
