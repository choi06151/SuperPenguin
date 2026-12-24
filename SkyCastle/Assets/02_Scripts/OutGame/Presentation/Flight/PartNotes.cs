using System.Collections.Generic;
using SkyCastle.Domain;

namespace SkyCastle.Presentation
{
    /// <summary>파츠 종류마다 화면에 적는 말과 소리. 파츠를 늘리면 여기에 한 줄을 더한다.</summary>
    internal static class PartNotes
    {
        private const string Speed = "속력 {0}";

        private static readonly PartNote None = new PartNote { Effect = "", Hint = "", Bonus = "" };

        private static readonly Dictionary<PartKind, PartNote> Notes = new Dictionary<PartKind, PartNote>
        {
            [PartKind.Speed] = new PartNote
            {
                Effect = Speed, Hint = "지나가면 빨라져요",
                Bonus = "가속 고리 보너스!", Paper = BonusPaper.Speed, Sound = SoundId.Speed,
            },
            [PartKind.Spring] = new PartNote
            {
                Effect = "점프 {0}", Hint = "띠용! 더 높이 떠요",
                Bonus = "스프링 점프 보너스!", Sound = SoundId.Spring,
            },
            [PartKind.Spin] = new PartNote
            {
                Effect = "회전 {0}", Hint = "빠르게 지날수록 많이 돌아 돈을 벌어요",
                Bonus = "회전 문 보너스!", Sound = SoundId.Spin,
            },
            [PartKind.Magnet] = new PartNote
            {
                Effect = "끌힘 {0}", Hint = "하늘의 좋은 것이 끌려와요",
                Bonus = "자석 보너스!", Sound = SoundId.Magnet,
            },
            [PartKind.Balloon] = new PartNote
            {
                Effect = "떠 있기 {0}", Hint = "풍선을 달고 천천히 떨어져요",
                Bonus = "풍선 보너스!", Sound = SoundId.Balloon,
            },
            [PartKind.Cloud] = new PartNote
            {
                Effect = "튕기기 {0}", Format = effect => $"{effect * 100:0}%", Hint = "땅에 닿으면 구름이 한 번 더 튕겨 줘요",
                Bonus = "구름 도약대 보너스!", Sound = SoundId.Cloud,
            },
            [PartKind.Tunnel] = new PartNote
            {
                Effect = "내리막 {0}", Hint = "내리막에 붙여요. 가파를수록 빨라져요!",
                Bonus = "얼음 터널 보너스!", BonusEffect = Speed, Paper = BonusPaper.Speed, Sound = SoundId.Tunnel,
                Miss = "얼음 터널 헛바람...", MissReason = "내리막에 붙여 줘요",
            },
            [PartKind.Cannon] = new PartNote
            {
                Effect = "오르막 {0}", Hint = "오르막에 붙여요. 가파를수록 세게 쏴요!",
                Bonus = "<size=60>대포 발사 보너스!!</size>", BonusEffect = Speed, Paper = BonusPaper.Speed, Sound = SoundId.Cannon,
                Miss = "대포 헛방...", MissReason = "오르막에 붙여 줘요",
            },
            [PartKind.Booster] = new PartNote
            {
                Effect = "옆 파츠 {0}", Hint = "바로 앞뒤 자리의 파츠가 세져요",
                Bonus = "확성기 보너스!", Sound = SoundId.Horn,
            },
        };

        /// <summary>기획 데이터에만 있고 아직 모르는 파츠면 빈 말을 준다.</summary>
        public static PartNote Of(PartKind kind) => Notes.TryGetValue(kind, out var note) ? note : None;
    }
}
