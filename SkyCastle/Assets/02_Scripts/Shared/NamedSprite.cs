using System;
using UnityEngine;

namespace SkyCastle.Shared
{
    /// <summary>기획 데이터 id와 그림의 연결. 인스펙터에서 지정한다.</summary>
    [Serializable]
    public struct NamedSprite
    {
        [SerializeField] private string _id;
        [SerializeField] private Sprite _sprite;

        public string Id => _id;
        public Sprite Sprite => _sprite;
    }
}
