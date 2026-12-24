using System;
using UnityEngine;

namespace SkyCastle.Presentation
{
    /// <summary>파츠 한 종류를 화면에 적는 말과 소리.</summary>
    internal sealed class PartNote
    {
        private const double Useless = 0.01; // 효과가 이보다 작으면 헛수고다

        /// <summary>카드에 적는 효과. {0}에 세기가 들어간다.</summary>
        public string Effect { get; set; }

        /// <summary>붙였을 때 알려 주는 쓰임새.</summary>
        public string Hint { get; set; }

        /// <summary>지나갈 때 띄우는 말.</summary>
        public string Bonus { get; set; }

        /// <summary>지나갈 때 적는 효과. 없으면 카드와 같다.</summary>
        public string BonusEffect { get; set; }

        public SoundId Sound { get; set; }

        /// <summary>지나갈 때 붙는 종이의 색.</summary>
        public Color Paper { get; set; } = BonusPaper.Part;

        /// <summary>경사가 맞지 않아 헛수고였을 때의 말과 까닭. 헛수고가 없는 파츠면 null.</summary>
        public string Miss { get; set; }
        public string MissReason { get; set; }

        /// <summary>세기를 적는 방법.</summary>
        public Func<double, string> Format { get; set; } = NumberFormat.Percent;

        public string EffectText(double effect) => string.Format(Effect, Format(effect));

        public string BonusText(double effect) => string.Format(BonusEffect ?? Effect, Format(effect));

        public bool IsMiss(double effect) => Miss != null && effect < Useless;
    }
}
