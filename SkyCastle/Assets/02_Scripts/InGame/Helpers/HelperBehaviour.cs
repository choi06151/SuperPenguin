using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>해금하면 일정 간격으로 동작하는 조력자. 새 조력자는 상속해 추가한다.</summary>
    public abstract class HelperBehaviour : MonoBehaviour
    {
        private string _id;
        private float _timer;

        protected IStageStats Stats { get; private set; }

        protected void Setup(IStageStats stats, string id)
        {
            Stats = stats;
            _id = id;
        }

        protected virtual void OnFrame(int level, float timer)
        {
        }

        protected abstract void Act(int level, HelperDefinition definition);

        private void Update()
        {
            if (Stats == null)
            {
                return;
            }

            var level = Stats.HelperLevel(_id);
            var definition = Stats.FindHelper(_id);
            if (level > 0 && definition != null)
            {
                _timer += Time.deltaTime;
                if (_timer >= definition.IntervalSec)
                {
                    _timer = 0;
                    Act(level, definition);
                }
            }

            OnFrame(level, _timer);
        }
    }
}
