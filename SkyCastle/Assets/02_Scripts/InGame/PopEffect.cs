using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>강화한 순간 대상이 통 튀어 올랐다가 원래 크기로 돌아온다.</summary>
    public sealed class PopEffect : MonoBehaviour
    {
        [SerializeField] private float _seconds = 0.35f;
        [Tooltip("튀는 세기. 0.25면 최대 25%쯤 늘어난다")]
        [SerializeField] private float _strength = 0.25f;

        private Vector2 _scale = Vector2.one;
        private float _stretch;
        private float _playing;
        private float _time = float.MaxValue;

        /// <summary>평소 크기를 정한다.</summary>
        public void SetScale(Vector2 scale)
        {
            _scale = scale;
            Apply(0);
        }

        /// <summary>계속 유지되는 늘어남. 양수면 위로 길쭉하고 음수면 옆으로 길쭉하다.</summary>
        public void SetStretch(float stretch)
        {
            _stretch = stretch;
            if (_time >= _seconds)
            {
                Apply(0);
            }
        }

        public void Play() => Play(_strength);

        /// <summary>세기를 정해 튄다. 스프링처럼 크게 늘어나야 할 때 쓴다.</summary>
        public void Play(float strength)
        {
            _playing = strength;
            _time = 0;
        }

        private void OnDisable()
        {
            _time = float.MaxValue;
            _stretch = 0;
            Apply(0);
        }

        private void Update()
        {
            if (_time >= _seconds)
            {
                return;
            }

            _time += Time.deltaTime;
            var t = Mathf.Clamp01(_time / _seconds);
            Apply(_playing * Mathf.Sin(t * Mathf.PI * 3) * (1 - t));
        }

        private void Apply(float stretch)
        {
            stretch += _stretch;
            transform.localScale = new Vector3(_scale.x * (1 - stretch * 0.5f), _scale.y * (1 + stretch), 1);
        }
    }
}
