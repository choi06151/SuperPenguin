using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>강화 상품 하나의 외관. 처음 사면 나타나고, 몇 레벨마다 그림이 바뀌고, 매 레벨 조금씩 커진다.</summary>
    public sealed class UpgradeLook : MonoBehaviour
    {
        [Tooltip("상품 id (upgrades 표)")]
        [SerializeField] private string _id;
        [SerializeField] private SpriteRenderer[] _renderers;
        [Tooltip("단계별 그림")]
        [SerializeField] private Sprite[] _stages;
        [SerializeField] private int _levelsPerStage = 10;
        [Tooltip("처음 샀을 때와 끝까지 강화했을 때의 크기")]
        [SerializeField] private Vector2 _size = new Vector2(0.8f, 1.3f);
        [SerializeField] private int _maxLevel = 40;
        [Tooltip("단계가 오를 때마다 하나씩 더 나타나는 것(둘째 구름처럼)")]
        [SerializeField] private GameObject[] _extras;
        [Tooltip("사는 순간 튀는 정도와 시간(초)")]
        [SerializeField] private float _pop = 0.7f;
        [SerializeField] private float _popSeconds = 0.45f;

        private int _level = -1;
        private float _scale = 1;
        private float _time = float.MaxValue;

        public string Id => _id;

        public void Show(int level)
        {
            if (_level >= 0 && level > _level)
            {
                _time = 0;
            }

            _level = level;
            gameObject.SetActive(level > 0);
            if (level <= 0)
            {
                return;
            }

            foreach (var item in _renderers)
            {
                item.sprite = _stages[Mathf.Clamp(level / _levelsPerStage, 0, _stages.Length - 1)];
            }

            for (var i = 0; i < _extras.Length; i++)
            {
                _extras[i].SetActive(level / _levelsPerStage > i);
            }

            _scale = Mathf.Lerp(_size.x, _size.y, Mathf.Sqrt((float)level / _maxLevel)); // 처음 몇 레벨에 눈에 띄게 큰다
            Apply(1);
        }

        private void Update()
        {
            if (_time > _popSeconds)
            {
                return;
            }

            _time += Time.deltaTime;
            var t = Mathf.Clamp01(_time / _popSeconds);
            Apply(1 + _pop * (1 - t) * Mathf.Cos(t * Mathf.PI * 3)); // 커졌다 작아지며 잦아든다
        }

        private void Apply(float pop) => transform.localScale = new Vector3(_scale * pop, _scale * pop, 1);
    }
}
