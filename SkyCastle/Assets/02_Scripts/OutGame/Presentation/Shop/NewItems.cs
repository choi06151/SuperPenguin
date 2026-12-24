using System;
using System.Collections.Generic;
using System.Linq;
using SkyCastle.Domain;

namespace SkyCastle.Presentation
{
    /// <summary>새로 열렸는데 플레이어가 아직 보지 않은 상품. NEW 딱지를 붙일 때 본다.</summary>
    public sealed class NewItems
    {
        private readonly HashSet<string> _ids = new HashSet<string>();
        private readonly GameState _state;
        private readonly ItemBook _items;
        private double _seen; // 여기까지의 해금은 이미 알렸다(최고 거리 m)

        public NewItems(GameState state, ItemBook items)
        {
            _state = state;
            _items = items;
            _seen = state.Player.Intel;
        }

        public bool Contains(string id) => _ids.Contains(id);

        public bool Any(Func<string, bool> condition) => _ids.Any(condition);

        /// <summary>샀거나 보았다. 딱지를 뗀다.</summary>
        public void Forget(string id) => _ids.Remove(id);

        public void ForgetWhere(Predicate<string> condition) => _ids.RemoveWhere(condition);

        /// <summary>지난번에 본 뒤로 최고 거리가 늘어 열린 상품을 찾는다. 하나라도 있으면 true.</summary>
        public bool FindUnlocked()
        {
            var ids = _items.UnlockedBetween(_seen, _state.Player.Intel).Select(x => x.Id).ToList();
            _seen = _state.Player.Intel;
            _ids.UnionWith(ids);
            return ids.Count > 0;
        }
    }
}
