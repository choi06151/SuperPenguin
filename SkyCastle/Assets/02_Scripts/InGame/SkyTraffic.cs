using System.Collections.Generic;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>
    /// 날아가는 동안 앞에서 다가오는 것들. 펭귄은 화면 가운데에 머물므로 물체를 펭귄 기준으로 움직인다.
    /// 날갯짓하면 물체가 아래로(펭귄이 위로), 쉬면 위로(펭귄이 아래로) 움직여서 골라 타거나 피할 수 있다.
    /// 실제 속력은 비행마다 크게 달라서, 어느 높이에서든 같은 빠르기로 다가오게 한다.
    /// </summary>
    public sealed class SkyTraffic : MonoBehaviour
    {
        [SerializeField] private SkyObjectView[] _views;
        [SerializeField] private SkyArt[] _arts;
        [Tooltip("다가오는 빠르기(유닛/초)와 나타나는 간격(초, 최소~최대)")]
        [SerializeField] private float _approach = 4.5f;
        [SerializeField] private Vector2 _interval = new Vector2(0.8f, 1.3f);
        [Tooltip("나타나는 자리: 펭귄 앞쪽 거리와 위아래로 흩어지는 폭(유닛)")]
        [SerializeField] private float _aheadX = 7f;
        [SerializeField] private float _spreadY = 3f;
        [Tooltip("날갯짓 한 번에 얻는 빠르기, 그 빠르기가 줄어드는 정도, 가만히 있을 때 내려가는 빠르기(유닛/초)")]
        [SerializeField] private float _flapSpeed = 0.9f;
        [SerializeField] private float _damping = 2f;
        [SerializeField] private float _sink = 1.2f;
        [Tooltip("펭귄 몸 가운데(발끝에서 위로)와 부딪히는 거리(유닛)")]
        [SerializeField] private float _bodyCenter = 0.6f;
        [SerializeField] private float _hitRadius = 1.15f;
        [Tooltip("땅에서 이 높이(유닛)보다 낮은 곳에는 그리지 않는다")]
        [SerializeField] private float _clearance = 1.2f;

        [Tooltip("자석의 세기 1마다 좋은 것이 펭귄 높이로 끌려오는 빠르기(유닛/초)")]
        [SerializeField] private float _pullSpeed = 1.6f;

        private float _climb;
        private float _nextSpawn;

        /// <summary>자석의 세기. 비행이 시작될 때 정한다.</summary>
        public float Magnet { get; set; }

        public void Clear()
        {
            _climb = 0;
            _nextSpawn = _interval.x / 2;
            foreach (var view in _views)
            {
                view.Hide();
            }
        }

        public void Flap() => _climb += _flapSpeed;

        /// <summary>
        /// 한 프레임 움직이고, 이번에 부딪힌 것을 돌려준다(없으면 null).
        /// candidates가 null이면 새로 나타나지 않는다. groundY는 화면에서 땅의 높이다.
        /// </summary>
        public SkyObject Step(Vector2 penguin, float groundY, IReadOnlyList<SkyObject> candidates)
        {
            _climb *= Mathf.Exp(-_damping * Time.deltaTime);
            _nextSpawn -= Time.deltaTime;
            if (_nextSpawn <= 0 && candidates != null && candidates.Count > 0)
            {
                Spawn(candidates[Random.Range(0, candidates.Count)]);
                _nextSpawn = Random.Range(_interval.x, _interval.y);
            }

            var center = penguin + Vector2.up * _bodyCenter;
            var move = new Vector2(-_approach, _sink - _climb) * Time.deltaTime;
            SkyObject hit = null;
            foreach (var view in _views)
            {
                if (!view.Visible)
                {
                    continue;
                }

                var pull = view.Object.Kind == SkyKind.Bad ? 0 : Magnet * _pullSpeed * Time.deltaTime;
                view.Step(move + Vector2.up * Mathf.Clamp(-view.Offset.y, -pull, pull), center);
                if (view.Offset.x < -_aheadX || center.y + view.Offset.y < groundY + _clearance)
                {
                    view.Hide();
                }
                else if (hit == null && !view.Hit && view.Offset.sqrMagnitude < _hitRadius * _hitRadius)
                {
                    view.Knock();
                    hit = view.Object;
                }
            }

            return hit;
        }

        private void Spawn(SkyObject sky)
        {
            foreach (var view in _views)
            {
                if (view.Visible)
                {
                    continue;
                }

                foreach (var art in _arts)
                {
                    if (art.Id == sky.Id)
                    {
                        view.Show(sky, art.Sprite, new Vector2(_aheadX, Random.Range(-_spreadY, _spreadY)));
                        return;
                    }
                }

                return;
            }
        }
    }
}
