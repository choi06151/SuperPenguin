using System;
using System.Collections.Generic;
using System.Linq;

namespace SkyCastle.Domain
{
    /// <summary>
    /// 어디에 무엇이 있는가: 높이 구간, 거리 구간(지역), 최고 거리로 받는 칭호, 하늘에서 만나는 것.
    /// 구간은 universities 표(이름, 시작 거리)를, 하늘에서 만나는 것은 upgrades 표를 읽는다.
    /// </summary>
    public sealed class WorldMap : IWorldMap
    {
        private const string SkyPrefix = "sky_";
        private const string VarietyRule = "sky_variety";
        private const string LoopRule = "world_loop";

        private readonly GameState _state;
        private ZoneLadder _heights;
        private ZoneLadder _distances;
        private ZoneLadder _titles;
        private List<SkyObject> _sky;
        private List<double> _skyHeights;

        public WorldMap(GameState state) => _state = state;

        /// <summary>높이 구간. 끝없이 이어진다.</summary>
        public ZoneLadder Heights => _heights ??= Ladder("height", (int)_state.Catalog.EffectOf(LoopRule));

        /// <summary>거리 구간. 끝없이 이어진다.</summary>
        public ZoneLadder Distances => _distances ??= Ladder("distance", (int)_state.Catalog.EffectOf(LoopRule));

        public int HeightZoneIndex(double height) => Heights.IndexOf(height);

        public int DistanceZoneIndex(double distance) => Distances.IndexOf(distance);

        public int HeightZoneArt(int zone) => Heights.ArtOf(zone);

        public int DistanceZoneArt(int zone) => Distances.ArtOf(zone);

        /// <summary>최고 거리로 받는 칭호(일반 펭귄, 날렵 펭귄…).</summary>
        public string TitleOf(double distance) => Titles.NameOf(Titles.IndexOf(distance));

        private ZoneLadder Titles => _titles ??= Ladder("title", 0);

        private ZoneLadder Ladder(string axis, int loop) =>
            new ZoneLadder(_state.Catalog.Universities.Where(x => x.Axis == axis), loop);

        /// <summary>하늘에서 만나는 것은 upgrades 표의 category가 sky_로 시작하는 행이다. unlock_intel이 나타나기 시작하는 높이(m)이고, 가장 늦게 열린 sky_variety개만 나온다.</summary>
        public IReadOnlyList<SkyObject> SkyObjectsAt(double height)
        {
            if (_sky == null)
            {
                var rows = _state.Catalog.Upgrades.Where(x => x.Category.StartsWith(SkyPrefix)).OrderBy(x => x.UnlockIntel).ToList();
                _sky = rows.Select(x => new SkyObject(x.Id, x.Name, SkyKindOf(x.Category), x.EffectPerLevel)).ToList();
                _skyHeights = rows.Select(x => x.UnlockIntel).ToList();
            }

            var unlocked = _skyHeights.Count(x => x <= height);
            var shown = Math.Min(unlocked, (int)_state.Catalog.EffectOf(VarietyRule));
            return _sky.GetRange(unlocked - shown, shown);
        }

        private static SkyKind SkyKindOf(string category)
        {
            switch (category)
            {
                case SkyPrefix + "up":
                    return SkyKind.Up;
                case SkyPrefix + "forward":
                    return SkyKind.Forward;
                case SkyPrefix + "money":
                    return SkyKind.Money;
                default:
                    return SkyKind.Bad;
            }
        }
    }
}
