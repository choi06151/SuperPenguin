using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>발사를 기다리는 동안 무대의 것을 누르는 장난. 펭귄, 해, 펀치 기계가 반응한다. 기록이나 돈에는 영향이 없다.</summary>
    public sealed class StagePokes : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private PenguinIdle _penguin;
        [SerializeField] private PunchMachine _punch;
        [SerializeField] private SunFace _sun;
        [SerializeField] private StageEffects _effects;
        [Tooltip("누를 수 있는 둥근 자리: 기준점에서 가운데까지의 거리와 반지름(유닛)")]
        [SerializeField] private Vector2 _penguinOffset = new Vector2(0, 0.8f);
        [SerializeField] private float _penguinRadius = 0.95f;
        [SerializeField] private Vector2 _punchOffset = new Vector2(-0.2f, 0.2f);
        [SerializeField] private float _punchRadius = 1.2f;
        [SerializeField] private Vector2 _sunOffset = new Vector2(0, 0.2f);
        [SerializeField] private float _sunRadius = 1.5f;
        [Tooltip("불안한 펭귄이 식은땀을 흘리는 간격(초)")]
        [SerializeField] private float _sweatInterval = 0.6f;

        private bool _teasing;
        private float _nextSweat;

        /// <summary>화면의 그 자리에 있는 것이 반응한다. 겹치면 더 가운데를 누른 쪽이다.</summary>
        public void Poke(Vector2 screenPoint)
        {
            Vector2 at = _camera.ScreenToWorldPoint(screenPoint);
            var penguin = _penguin.isActiveAndEnabled ? Closeness(at, _penguin.transform.position, _penguinOffset, _penguinRadius) : 0;
            var punch = Closeness(at, _punch.transform.position, _punchOffset, _punchRadius);
            var sun = _sun.IsUp ? Closeness(at, _sun.Center, _sunOffset, _sunRadius) : 0;
            var best = Mathf.Max(penguin, punch, sun);
            if (best <= 0)
            {
                return;
            }

            if (best == penguin)
            {
                PokePenguin();
            }
            else if (best == punch)
            {
                PokePunch();
            }
            else
            {
                _effects.PokeSun(_sun.Center, _sun.Poke());
            }
        }

        private void Awake()
        {
            _punch.Feinted += Feint;
            _punch.Fizzled += Fizzle;
        }

        private void Update()
        {
            if (_teasing && !_punch.IsTeasing)
            {
                _teasing = false; // 발사하거나 강화를 사서 장난이 끊겼다
            }

            if (_teasing && _penguin.isActiveAndEnabled && Time.time >= _nextSweat)
            {
                _nextSweat = Time.time + _sweatInterval;
                _effects.Sweat(Center(_penguin.transform.position, _penguinOffset * 1.7f));
            }
        }

        private void PokePenguin()
        {
            var dizzy = _penguin.Poke();
            _effects.PokePenguin(Center(_penguin.transform.position, _penguinOffset), dizzy);
        }

        private void PokePunch()
        {
            if (!_punch.Tease())
            {
                return;
            }

            _teasing = true;
            _effects.ChargePunch();
            if (_penguin.isActiveAndEnabled)
            {
                _penguin.Worry();
            }
        }

        private void Feint()
        {
            _effects.FeintPunch(Center(_punch.transform.position, _punchOffset + Vector2.right * _punchRadius));
            if (_penguin.isActiveAndEnabled)
            {
                _penguin.Startle();
            }
        }

        private void Fizzle()
        {
            _teasing = false;
            _effects.FizzlePunch(Center(_punch.transform.position, _punchOffset));
            if (_penguin.isActiveAndEnabled)
            {
                _penguin.Relax();
            }
        }

        private static Vector3 Center(Vector3 origin, Vector2 offset) => origin + (Vector3)offset;

        /// <summary>둥근 자리의 가운데면 1, 가장자리면 0.</summary>
        private static float Closeness(Vector2 at, Vector3 origin, Vector2 offset, float radius) =>
            1 - Vector2.Distance(at, Center(origin, offset)) / radius;
    }
}
