using System;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>
    /// 비행을 화면에서 얼마나 빠르고 크게 보여 줄지 정한다.
    /// 경로의 모양은 물리 그대로이고, 몇 m가 화면 몇 유닛인지와 재생 속도만 날아갈 거리에 맞춘다.
    /// </summary>
    [Serializable]
    public sealed class FlightPacing
    {
        [Tooltip("10m를 날 때와 가장 멀리(아래 자릿수) 날 때의 화면 속력(유닛/초)")]
        [SerializeField] private Vector2 _cruise = new Vector2(6f, 45f);
        [Tooltip("가장 빠른 속력이 되는 거리의 자릿수(16 = 1e16m)와 빨라지는 곡선. 1보다 작으면 초반에 더 빨리 빨라진다")]
        [SerializeField] private float _cruiseDigits = 16f;
        [SerializeField] private float _cruiseCurve = 0.7f;
        [Tooltip("그 자릿수를 넘으면 한 자리마다 더 빨라지는 속력과, 그렇게 더할 수 있는 최대 속력(유닛/초)")]
        [SerializeField] private Vector2 _cruiseBeyond = new Vector2(0.4f, 20f);
        [Tooltip("튀어나가는 순간 더 빨라지는 배율과 잦아드는 시간(초). 점프대에서 빨라진 만큼만 세지고, 느려졌으면 느린 채로 나간다")]
        [SerializeField] private float _burst = 1f;
        [SerializeField] private float _burstSeconds = 0.5f;
        [Tooltip("점프대에서 아무것도 얻지 못했을 때의 배율(0~1)과, 가장 세지는 데 필요한 점프대 속력 배율")]
        [Range(0, 1)] [SerializeField] private float _plainBurst = 0.4f;
        [SerializeField] private float _burstFull = 4f;
        [Tooltip("점프대에서 느려진 비행은 화면에서도 이만큼까지 느리고 낮게 난다")]
        [Range(0.1f, 1)] [SerializeField] private float _weakest = 0.25f;
        [Tooltip("땅을 향해 발사해 곧바로 꽂힐 때의 재생 시간(초)")]
        [SerializeField] private float _plungeSeconds = 0.35f;
        [Tooltip("힘이 하나도 없을 때 비행 재생 시간의 비율")]
        [Range(0.1f, 1)] [SerializeField] private float _weakSeconds = 0.5f;
        [Tooltip("땅에 닿기 전 이 시간(초)부터 느려지고, 가장 빠른 비행은 이 배율까지 느려진다. 기물을 노릴 틈을 준다")]
        [SerializeField] private float _brakeSeconds = 0.8f;
        [Range(0.1f, 1)] [SerializeField] private float _brake = 0.45f;
        [Tooltip("꼭대기처럼 천천히 움직이는 곳을 원래보다 이 배율까지만 빨리 감는다")]
        [SerializeField] private float _maxHaste = 4f;
        [Tooltip("위아래로 움직이는 길은 앞으로 가는 길의 이 배율까지만 늘려 보여 준다")]
        [SerializeField] private float _maxClimb = 0.8f;
        [Tooltip("높이 1m를 화면에서 적어도 이만큼(유닛), 꼭대기는 적어도 아래 높이만큼 올려 보여 준다. 높이 날 때 땅이 화면에서 벗어나게 한다")]
        [SerializeField] private float _minRise = 0.14f;
        [SerializeField] private float _minPeak = 28f;
        [Tooltip("날갯짓·제트·구름으로 비행이 길어져도 한 비행의 재생 시간은 대략 이만큼을 넘지 않는다(초). 다 쓴 뒤에는 새 길을 아래 시간 안에 보여 준다")]
        [SerializeField] private float _longestSeconds = 13f;
        [SerializeField] private float _hurrySeconds = 1f;

        /// <summary>느린 곳을 빨리 감을 수 있는 배율.</summary>
        public float MaxHaste => _maxHaste;

        /// <summary>점프대를 떠나는 기세(0~1). 들어설 때보다 느려졌으면 그 비율이고, 루프나 다리에서 떨어지면 가장 약하다.</summary>
        public float Vigor(LaunchRun run) => run.FellFrom != null ? _weakest : Mathf.Clamp((float)run.Ride.Exit, _weakest, 1);

        /// <summary>
        /// 튀어나가는 순간의 화면 속력이 pace보다 얼마나 빠른가(비율, 느리면 -). 점프대에서 빨라진 만큼 세게 튀어나가고,
        /// 느려졌으면 점프대 끝에서 보이던 속력에서 이어진다.
        /// </summary>
        public float LaunchKick(LaunchRun run, float pace)
        {
            var plain = _burst * _plainBurst;
            if (run.Ride.Exit >= 1 && run.FellFrom == null)
            {
                return Mathf.Lerp(plain, _burst, (float)(Math.Log(run.Ride.Exit) / Math.Log(_burstFull)));
            }

            var carried = Mathf.Min(0, run.Ride.ExitScreenSpeed / pace - 1);
            return Mathf.Lerp(carried, plain, Mathf.InverseLerp(RampRide.Limp, 1, Vigor(run)));
        }

        /// <summary>날아오른 지 played초 뒤에 튀어나가던 기세가 남긴 속력 배율.</summary>
        public float Burst(float kick, float played) => 1 + kick * Mathf.Exp(-played / _burstSeconds);

        /// <summary>땅에 닿기까지 left초 남았을 때 느려지는 배율. speed는 화면에서 얼마나 빠른가(0~1).</summary>
        public float Brake(float speed, float left) => Mathf.Lerp(1, _brake, speed * Mathf.Clamp01(1 - left / _brakeSeconds));

        /// <summary>땅이 가까워 느려지기 시작했는가.</summary>
        public bool IsBraking(float left) => left <= _brakeSeconds;

        /// <summary>path를 처음부터 끝까지 보여 줄 시간(초).</summary>
        public float Seconds(FlightTrajectory path, float vigor)
        {
            var shortest = Mathf.Lerp(_plungeSeconds, 1.5f, (float)path.EndTime); // 땅으로 곧장 쏘았으면 뜸 들이지 않고 꽂힌다
            return Mathf.Clamp((float)Math.Min(path.EndTime, 2 + Math.Log10(1 + path.EndTime)), shortest, 8f) * Mathf.Lerp(_weakSeconds, 1, vigor);
        }

        /// <summary>played초를 보여 준 비행에서 새로 난 길을 hold초 보여 주려 할 때 실제로 줄 수 있는 시간.</summary>
        public float Allow(float hold, float played) => Mathf.Min(hold, Mathf.Max(_hurrySeconds, _longestSeconds - played));

        /// <summary>range m를 나는 비행의 화면 속력(유닛/초). 거리가 한 자리 늘 때마다 빨라진다.</summary>
        public float Cruise(double range)
        {
            var digits = (float)Math.Log10(Math.Max(10, range));
            var reached = Mathf.Clamp01((digits - 1) / (_cruiseDigits - 1));
            return Mathf.Lerp(_cruise.x, _cruise.y, Mathf.Pow(reached, _cruiseCurve))
                + Mathf.Clamp((digits - _cruiseDigits) * _cruiseBeyond.x, 0, _cruiseBeyond.y);
        }

        /// <summary>높이 1m가 화면 몇 유닛인가. scale은 앞으로 1m가 몇 유닛인지, run은 화면에서 앞으로 가는 길이(유닛).</summary>
        public double Rise(double scale, double peak, float run, float vigor)
        {
            var top = Math.Max(1, peak);
            return Math.Max(Math.Min(scale, _maxClimb * run / top), Math.Min(_minRise, _minPeak * vigor / top));
        }
    }
}
