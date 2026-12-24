#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using SkyCastle.Domain;
using SkyCastle.UseCases;
using UnityEngine;

namespace SkyCastle.Infrastructure
{
    /// <summary>
    /// 에디터에서 Game 씬을 바로 실행할 때 쓰는 기획 데이터. 저장소의 server/sql/csv를 읽는다.
    /// 배포된 서버에는 아직 없는 값도 바로 시험할 수 있고, 서버가 깨어나기를 기다리지 않는다. 빌드에는 들어가지 않는다.
    /// </summary>
    public sealed class LocalCatalogRepository : ICatalogRepository
    {
        private static string Folder => Path.GetFullPath(Path.Combine(Application.dataPath, "../../server/sql/csv"));

        /// <summary>저장소의 데이터 파일이 제자리에 있는가.</summary>
        public static bool Exists => File.Exists(PathOf("upgrades")) && File.Exists(PathOf("universities"));

        public Awaitable<GameCatalog> LoadCatalogAsync()
        {
            var catalog = new GameCatalog
            {
                Upgrades = Read("upgrades", row => new UpgradeDefinition
                {
                    Id = row[0], Category = row[1], Name = row[2], BaseCost = Number(row[3]), CostGrowth = Number(row[4]),
                    MaxLevel = (int)Number(row[5]), EffectPerLevel = Number(row[6]), UnlockIntel = Number(row[7]),
                }),
                Universities = Read("universities", row => new UniversityDefinition
                {
                    Id = row[0], Name = row[1], MinIntel = Number(row[2]), Axis = row[3],
                }),
                DropItems = new List<DropDefinition>(),
                Helpers = new List<HelperDefinition>(),
                TalismanLevels = new List<TalismanDefinition>(),
            };
            var source = new AwaitableCompletionSource<GameCatalog>();
            source.SetResult(catalog);
            return source.Awaitable;
        }

        private static string PathOf(string table) => Path.Combine(Folder, table + ".csv");

        private static double Number(string text) => double.Parse(text, CultureInfo.InvariantCulture);

        /// <summary>첫 줄(열 이름)을 뺀 줄마다 하나씩 만든다.</summary>
        private static List<T> Read<T>(string table, Func<string[], T> create)
        {
            var rows = new List<T>();
            var lines = File.ReadAllLines(PathOf(table));
            for (var i = 1; i < lines.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(lines[i]))
                {
                    rows.Add(create(lines[i].Trim().Split(',')));
                }
            }

            return rows;
        }
    }
}
#endif
