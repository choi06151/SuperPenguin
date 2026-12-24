#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using SkyCastle.Domain;
using SkyCastle.UseCases;
using UnityEngine;

namespace SkyCastle.Infrastructure
{
    /// <summary>
    /// 에디터에서 Game 씬을 바로 실행할 때 쓰는 순위표. 저장소의 server/sql/csv/rivals.csv에 지어 둔 펭귄들과 내 기록을 함께 줄 세운다.
    /// 실제 유저의 기록이 아니며 빌드에는 들어가지 않는다.
    /// </summary>
    public sealed class LocalLeaderboardRepository : ILeaderboardRepository
    {
        private const int Shown = 20; // 서버의 get_ranking과 같은 수

        private readonly OfflineGateway _offline;

        public LocalLeaderboardRepository(OfflineGateway offline) => _offline = offline;

        /// <summary>지어 둔 기록 파일이 제자리에 있는가.</summary>
        public static bool Exists => File.Exists(FilePath);

        private static string FilePath => Path.GetFullPath(Path.Combine(Application.dataPath, "../../server/sql/csv/rivals.csv"));

        public async Awaitable<Leaderboard> LoadLeaderboardAsync()
        {
            await Awaitable.NextFrameAsync();
            var entries = ReadRivals();
            RankEntry me = null;
            var saved = _offline.Saved;
            if (saved != null && saved.Intel > 0)
            {
                me = new RankEntry { Nickname = _offline.Nickname, Distance = saved.Intel };
                entries.Add(me);
            }

            var byDistance = entries.OrderByDescending(x => x.Distance).ToList();
            for (var i = 0; i < byDistance.Count; i++)
            {
                byDistance[i].Rank = i + 1;
            }

            return new Leaderboard
            {
                Distance = byDistance.Take(Shown).ToList(),
                Me = me,
                Total = entries.Count,
            };
        }

        public async Awaitable<PenguinProfile> LoadProfileAsync(string nickname)
        {
            await Awaitable.NextFrameAsync();
            var row = ReadRows().FirstOrDefault(x => x[0] == nickname);
            if (row == null)
            {
                throw new ServiceException("NO_PLAYER", "그런 펭귄이 없습니다");
            }

            var upgrades = new Dictionary<string, int>();
            foreach (var pair in Words(row[2]).Concat(Words(row[4]).Select(x => "part:" + x)).Select(x => x.Split('=')))
            {
                upgrades[pair[0]] = int.Parse(pair[1], CultureInfo.InvariantCulture);
            }

            var pieces = Words(row[3]);
            for (var i = 0; i < pieces.Length; i++)
            {
                upgrades[$"ramp:{i}:ramp_{pieces[i]}"] = 1;
            }

            return new PenguinProfile { Nickname = row[0], Distance = Number(row[1]), Upgrades = upgrades };
        }

        private static List<RankEntry> ReadRivals() =>
            ReadRows().Select(row => new RankEntry { Nickname = row[0], Distance = Number(row[1]) }).ToList();

        /// <summary>별명, 거리, 강화("id=레벨"), 점프대 조각("ramp_"를 뺀 id), 파츠("s자리:id=레벨" 또는 "r칸:id=레벨"). 목록은 빈칸으로 나눈다.</summary>
        private static IEnumerable<string[]> ReadRows() =>
            File.ReadAllLines(FilePath).Skip(1).Where(line => !string.IsNullOrWhiteSpace(line)).Select(line => line.Trim().Split(','));

        private static string[] Words(string text) => text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

        private static double Number(string text) => double.Parse(text, CultureInfo.InvariantCulture);
    }
}
#endif
