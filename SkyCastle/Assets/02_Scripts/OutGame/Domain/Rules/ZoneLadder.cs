using System;
using System.Collections.Generic;
using System.Linq;

namespace SkyCastle.Domain
{
    /// <summary>
    /// 한 축(높이·거리·칭호)의 구간을 낮은 것부터 늘어놓은 사다리.
    /// 표에 적힌 마지막 구간을 넘으면 마지막 loop개를 같은 간격으로 되풀이해서 구간이 끝없이 이어진다.
    /// </summary>
    public sealed class ZoneLadder
    {
        private readonly List<UniversityDefinition> _zones;
        private readonly int _loop;
        private readonly double _ratio;

        /// <summary>loop가 0이면 되풀이하지 않고 마지막 구간에 머문다.</summary>
        public ZoneLadder(IEnumerable<UniversityDefinition> zones, int loop)
        {
            _zones = zones.OrderBy(x => x.MinIntel).ToList();
            _loop = _zones.Count > 1 ? Math.Clamp(loop, 0, _zones.Count - 1) : 0;
            _ratio = _loop > 0 ? _zones[_zones.Count - 1].MinIntel / Math.Max(1, _zones[_zones.Count - 2].MinIntel) : 1;
        }

        private int Last => _zones.Count - 1;

        /// <summary>value(m)가 속한 구간 번호. 0부터.</summary>
        public int IndexOf(double value)
        {
            var index = Math.Max(0, _zones.Count(x => x.MinIntel <= value) - 1);
            if (_loop > 0 && index == Last)
            {
                index += Math.Max(0, (int)Math.Floor(Math.Log(value / StartOf(Last)) / Math.Log(_ratio)));
                while (StartOf(index + 1) <= value) // 로그 오차로 문턱에서 한 칸 모자라는 것을 바로잡는다
                {
                    index++;
                }
            }

            return index;
        }

        /// <summary>그 구간이 시작하는 곳(m).</summary>
        public double StartOf(int index) => _zones.Count == 0 ? 0
            : index <= Last ? _zones[index].MinIntel
            : _zones[Last].MinIntel * Math.Pow(_ratio, index - Last);

        /// <summary>그 구간의 그림 번호. 되풀이하는 구간은 처음 나왔던 그림을 다시 쓴다.</summary>
        public int ArtOf(int index) => index <= Last ? index : _loop == 0 ? Last : Last - _loop + 1 + (index - Last - 1) % _loop;

        /// <summary>그 구간의 이름. 되풀이하면 뒤에 몇 번째인지 붙는다.</summary>
        public string NameOf(int index) => _zones.Count == 0 ? ""
            : index <= Last || _loop == 0 ? _zones[ArtOf(index)].Name
            : $"{_zones[ArtOf(index)].Name} {2 + (index - Last - 1) / _loop}";

        /// <summary>value가 몇 번째 구간의 어디쯤인가. 정수 부분은 구간 번호, 소수 부분은 구간 안에서 자릿수로 나눈 위치다.</summary>
        public double PositionOf(double value)
        {
            var index = IndexOf(value);
            var start = Math.Max(1, StartOf(index));
            var end = index < Last || _loop > 0 ? StartOf(index + 1) : start * 100;
            return index + Math.Clamp(Math.Log(Math.Max(1, value / start)) / Math.Log(end / start), 0, 0.999);
        }
    }
}
