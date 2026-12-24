using System;
using System.Collections.Generic;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>
    /// 점프대를 타는 속력. 모양이 속력에 곱하는 값(규칙이 정한다)과, 화면에서 보이는 빠르기를 길의 점마다 구한다.
    /// 실제 속력은 몇만 m/s까지 커지므로 화면에서는 들어설 때의 몇 배인지만 보여 준다. 실제로 느려진 만큼 화면에서도 느려지고, 그 속력 그대로 튀어나간다.
    /// </summary>
    [Serializable]
    public sealed class RampRide
    {
        /// <summary>점프대에서 이보다 느려지면 힘이 빠진 것으로 본다.</summary>
        public const float Limp = 0.75f;

        [Tooltip("화면에서 가장 느릴 때와 빠를 때(유닛/초), 점프대에 들어설 때의 최고 속력")]
        [SerializeField] private Vector2 _speed = new Vector2(3f, 42f);
        [SerializeField] private float _enterSpeed = 18f;
        [Tooltip("이 배율만큼 빨라질 때마다 화면 속력과 가장 빠른 속력의 차이가 약 1/3로 준다")]
        [SerializeField] private float _softness = 6f;
        [Tooltip("한 번 내려가며 이 배율 넘게 빨라지면 알린다")]
        [SerializeField] private float _notable = 1.4f;
        [Tooltip("점프대를 타는 시간은 이만큼(초)을 넘지 않는다. 길어지면 느린 곳부터 빨리 지나간다")]
        [SerializeField] private float _longestSeconds = 7f;
        [Tooltip("끝에서 이만큼(유닛) 남으면 재촉을 풀어, 날아오를 속력으로 되돌린다")]
        [SerializeField] private float _settle = 3f;

        private readonly List<double> _gains = new List<double>();
        private readonly List<float> _screen = new List<float>();
        private readonly List<RampDrop> _drops = new List<RampDrop>();

        /// <summary>점프대 모양이 속력에 곱한 값을 모두 합친 것. 점프대가 없으면 1.</summary>
        public double Total { get; private set; }

        /// <summary>눈에 띄게 빨라진 내리막들. 지나는 순서다.</summary>
        public IReadOnlyList<RampDrop> Drops => _drops;

        /// <summary>점프대 길의 point번째 점에 닿을 때 속력에 곱하는 값.</summary>
        public double Gain(int point) => _gains[point];

        /// <summary>point번째 점에서 화면에 보이는 속력(유닛/초).</summary>
        public float ScreenSpeed(int point) => _screen[point];

        /// <summary>화면 속력이 가장 빠를 때를 1로 본 빠르기.</summary>
        public float Thrill(float screenSpeed) => Mathf.InverseLerp(_speed.x, _speed.y, screenSpeed);

        /// <summary>점프대를 떠날 때 속력이 들어설 때의 몇 배인가. 파츠까지 친 값이고, 점프대가 없으면 1.</summary>
        public double Exit { get; private set; }

        /// <summary>힘이 빠진 채로 점프대를 떠나는가.</summary>
        public bool IsLimp => Exit < Limp;

        /// <summary>점프대를 떠나는 순간 화면에 보이는 속력(유닛/초).</summary>
        public float ExitScreenSpeed { get; private set; }

        /// <summary>모양이 속력에 곱하는 값을 구한다. from은 슬라이드 끝이다. 루프 안에서는 오르내려도 바뀌지 않고, 회오리가 내려간 만큼만 곧게 떨어진 것으로 친다.</summary>
        public void Build(RampView ramp, Vector3 from, ILaunchStats stats)
        {
            _gains.Clear();
            _drops.Clear();
            Total = 1;
            var fallen = 0.0;
            var gained = 1.0;
            var previous = from;
            for (var i = 0; i < ramp.Count; i++)
            {
                var point = ramp.Point(i);
                var gain = 1.0;
                var loop = ramp.IsLoop(i);
                var drop = loop ? ramp.SinkAt(i) : previous.y - point.y;
                if (!loop || drop > 0)
                {
                    if (drop <= 0)
                    {
                        EndDrop(i, ref gained, ref fallen);
                    }

                    gain = stats.RampGain(drop, loop ? drop : Vector3.Distance(previous, point), fallen);
                    fallen += Math.Max(0, drop);
                    gained *= drop > 0 ? gain : 1;
                }

                Total *= gain;
                _gains.Add(gain);
                previous = point;
            }

            EndDrop(ramp.Count - 1, ref gained, ref fallen);
        }

        /// <summary>실제 속력(speeds, m/s)에서 화면 속력을 구한다. 점프대는 speeds의 enter번째 다음부터이고, enterScreen은 그때 화면에서 보이던 속력이다. path는 speeds와 짝이 되는 점들이다.</summary>
        public void Pace(IReadOnlyList<double> speeds, IReadOnlyList<Vector3> path, int enter, float enterScreen)
        {
            _screen.Clear();
            Exit = 1;
            ExitScreenSpeed = enterScreen;
            var start = Mathf.Clamp(enterScreen, _speed.x, _enterSpeed);
            for (var i = enter + 1; i < speeds.Count; i++)
            {
                Exit = speeds[i] / speeds[enter];
                ExitScreenSpeed = Exit <= 1
                    ? Mathf.Max(_speed.x, start * (float)Exit)
                    : Mathf.Lerp(_speed.y, start, Mathf.Exp(-(float)(Math.Log(Exit) / Math.Log(_softness))));
                _screen.Add(ExitScreenSpeed);
            }

            Hurry(path, enter + 1);
        }

        /// <summary>긴 점프대가 지루하지 않게, 가장 느린 곳들의 속력을 끌어올려 타는 시간을 맞춘다. 빠른 내리막은 그대로 두어 오르내림의 차이가 남는다.</summary>
        private void Hurry(IReadOnlyList<Vector3> path, int first)
        {
            const int Tries = 20;
            if (Seconds(path, first, 0) <= _longestSeconds)
            {
                return;
            }

            var low = 0f;
            var high = _speed.y;
            while (Seconds(path, first, high) > _longestSeconds)
            {
                high *= 2;
            }

            for (var i = 0; i < Tries; i++)
            {
                var middle = (low + high) / 2;
                if (Seconds(path, first, middle) > _longestSeconds)
                {
                    low = middle;
                }
                else
                {
                    high = middle;
                }
            }

            var left = 0f;
            for (var i = _screen.Count - 1; i >= 0; i--)
            {
                left += i < _screen.Count - 1 ? Vector3.Distance(path[first + i], path[first + i + 1]) : 0;
                _screen[i] = Mathf.Lerp(_screen[i], Mathf.Max(_screen[i], high), left / _settle);
            }
        }

        /// <summary>가장 느린 속력을 slowest로 끌어올리면 점프대를 타는 데 걸리는 시간(초).</summary>
        private float Seconds(IReadOnlyList<Vector3> path, int first, float slowest)
        {
            var seconds = 0f;
            for (var i = 0; i < _screen.Count - 1; i++)
            {
                seconds += Vector3.Distance(path[first + i], path[first + i + 1]) / Mathf.Max(_screen[i], slowest);
            }

            return seconds;
        }

        private void EndDrop(int point, ref double gained, ref double fallen)
        {
            if (gained >= _notable)
            {
                _drops.Add(new RampDrop(point, gained, Total));
            }

            gained = 1;
            fallen = 0;
        }
    }
}
