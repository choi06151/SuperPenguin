using System;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>펀치에 맞고 슬라이드와 점프대를 타서 길 끝에 닿을 때까지의 연출.</summary>
    public sealed class SlideAct : MonoBehaviour
    {
        [SerializeField] private Transform _penguin;
        [SerializeField] private SpriteFrameAnimator _animator;
        [SerializeField] private PopEffect _pop;
        [SerializeField] private PunchMachine _punch;
        [SerializeField] private LaunchTrack _track;
        [SerializeField] private StageScroll _scroll;
        [SerializeField] private StageEffects _effects;
        [Tooltip("발사를 누른 뒤 펀치를 내지르기까지 기다리는 시간")]
        [SerializeField] private float _punchDelay = 0.4f;
        [Tooltip("펀치에 맞는 순간 멈칫하는 시간(초)")]
        [SerializeField] private float _punchStop = 0.07f;
        [Tooltip("스프링을 밟고 트랙 위로 뛰어오르는 높이(유닛)와 시간(초)")]
        [SerializeField] private float _hopHeight = 2.2f;
        [SerializeField] private float _hopSeconds = 0.45f;
        [Tooltip("끊어진 다리를 건너뛰는 높이(유닛)")]
        [SerializeField] private float _leapHeight = 1.1f;
        [Tooltip("낙타등 봉우리에서 뜨는 높이(유닛)")]
        [SerializeField] private float _humpHeight = 1.3f;
        [Tooltip("발끝에서 몸 가운데까지의 높이(유닛). 공중제비의 축이다")]
        [SerializeField] private float _bodyCenter = 0.45f;

        private TrackCursor _cursor;
        private Hop _hop;
        private int _passed; // 지나간 파츠, 들어간 구간, 다 지난 구간, 다 내려온 내리막의 수
        private int _entered;
        private int _cleared;
        private int _dropped;

        /// <summary>파츠를 지나갔다. 뒤 값은 실제로 얻은 세기.</summary>
        public event Action<PartKind, double> PartPassed;

        /// <summary>루프·끊어진 다리를 지났다(true) / 속력이 모자라 떨어졌다(false).</summary>
        public event Action<PieceKind, bool> SpanFinished;

        /// <summary>점프대의 긴 내리막을 다 내려왔거나, 느려진 채로 점프대 끝에 닿았다. 값은 점프대에 들어선 뒤 속력이 모두 몇 배가 되었는가.</summary>
        public event Action<double> Dropped;

        /// <summary>펀치 기계를 출발대에 놓고 강화 레벨에 맞는 모습으로 바꾼다.</summary>
        public void Prepare(IUpgradeLevels levels)
        {
            _punch.Place(_track.Deck);
            _punch.Show(levels.UpgradeLevel("punch"));
            _punch.Rest();
        }

        /// <summary>잠깐 서 있다가 펀치 기계가 주먹을 내질러 펭귄을 밀쳐 낸다. 맞는 순간부터 미끄러진다.</summary>
        public async Awaitable PunchAsync(double push)
        {
            var strength = LaunchRun.Shown(push);
            _animator.Cut("brace"); // 맞기 전에 움찔한다
            _effects.Brace(_penguin.position);
            await Awaitable.WaitForSecondsAsync(_punchDelay, destroyCancellationToken);
            _punch.Strike(strength);
            while (!_punch.Hit)
            {
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }

            _pop.Play();
            _animator.Play("hit"); // 등이 우그러진 모습으로 멈칫한다
            _effects.Hit(_penguin.position);
            _effects.Punch(_penguin.position + Vector3.up * _bodyCenter, _punch.Power(strength));
            await Awaitable.WaitForSecondsAsync(_punchStop, destroyCancellationToken);
        }

        /// <summary>Build해 둔 길을 끝까지 탄다.</summary>
        public async Awaitable SlideAsync()
        {
            _animator.Play("slide");
            _cursor = new TrackCursor(_track.Points);
            _hop = new Hop(_hopSeconds);
            _passed = 0;
            _entered = 0;
            _cleared = 0;
            _dropped = 0;
            while (!_cursor.IsAtEnd)
            {
                var speed = ScreenSpeed();
                _cursor.Advance(speed * Time.deltaTime);
                if (_cursor.IsAtEnd)
                {
                    break;
                }

                Move(speed);
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }

            Finish();
        }

        /// <summary>지금 자리에서 화면에 보이는 속력(유닛/초).</summary>
        private float ScreenSpeed()
        {
            var point = _track.RampPoint(_cursor.Index);
            return point >= 0 ? _track.Run.Ride.ScreenSpeed(point) : _track.Run.SlideScreenSpeed(_cursor.Index, _cursor.Ratio);
        }

        private void Move(float speed)
        {
            var point = _cursor.Position;
            var rampPoint = _track.RampPoint(_cursor.Index);
            Follow(_cursor.Index, point);
            TriggerParts(_cursor.Index);
            if (_entered < _track.Spans.Count && rampPoint >= _track.Spans[_entered].Start)
            {
                EnterSpan(_track.Spans[_entered++]);
            }

            _hop.Step(Time.deltaTime);
            _penguin.position = new Vector3(point.x - _scroll.Offset.x, point.y - _scroll.Offset.y + _hop.Height, 0);
            _effects.Slide(_penguin.position, _cursor.Direction, speed, _hop.IsOver, (float)_cursor.Index / (_track.Points.Count - 1),
                rampPoint >= 0 ? _track.Run.Ride.Thrill(speed) : -1);
            Lean(_cursor.Direction, _hop.Angle);
            if (_cleared < _track.Spans.Count && rampPoint >= _track.Spans[_cleared].End)
            {
                ClearSpan(_track.Spans[_cleared++]);
            }

            FinishDrops(rampPoint);
        }

        /// <summary>길 끝에 닿았다. 너무 빨라 한 프레임에 지나친 것들을 마저 알린다.</summary>
        private void Finish()
        {
            var last = _track.Points.Count - 1;
            TriggerParts(last);
            Follow(last, _track.End);
            _hop.Step(Time.deltaTime);
            _penguin.position = new Vector3(_track.End.x - _scroll.Offset.x, _track.End.y - _scroll.Offset.y + _hop.Height, 0);
            if (_track.Run.FellFrom != null)
            {
                SpanFinished?.Invoke(_track.Run.FellFrom.Value, false);
                return;
            }

            while (_cleared < _track.Spans.Count)
            {
                ClearSpan(_track.Spans[_cleared++]);
            }

            FinishDrops(int.MaxValue);
            if (_track.Run.Ride.IsLimp)
            {
                Dropped?.Invoke(_track.Run.Ride.Exit); // 느려진 채로 끝에 닿았다
            }
        }

        /// <summary>점프대 구간에서는 펭귄이 화면에 머물고 카메라가 따라간다.</summary>
        private void Follow(int index, Vector3 point)
        {
            var pin = _track.Points[_track.SlideEnd];
            _scroll.MoveTo(index < _track.SlideEnd ? Vector2.zero
                : new Vector2(Mathf.Max(0, point.x - pin.x), Mathf.Max(0, point.y - pin.y)));
        }

        /// <summary>direction을 보고 서서, 발끝이 아니라 몸 가운데를 축으로 turn도만큼 돈다.</summary>
        private void Lean(Vector3 direction, float turn)
        {
            _penguin.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            var center = _penguin.up * _bodyCenter;
            _penguin.Rotate(0, 0, turn);
            _penguin.position += center - _penguin.up * _bodyCenter;
        }

        /// <summary>index까지 오는 동안 지나간 파츠를 작동시킨다.</summary>
        private void TriggerParts(int index)
        {
            while (_passed < _track.Passes.Count && _track.Passes[_passed].Index <= index)
            {
                var pass = _track.Passes[_passed++];
                pass.View.Trigger(pass.Kind);
                if (pass.Kind == PartKind.Spring)
                {
                    _hop.Begin(_hopHeight, 360);
                }
                else if (pass.Kind == PartKind.Cannon)
                {
                    _effects.Cannon(_penguin.position);
                }

                PartPassed?.Invoke(pass.Kind, pass.Effect);
            }
        }

        /// <summary>특별한 구간에 들어섰다. 끊어진 다리는 훌쩍 뛰어 건너고, 낙타등은 꼭대기에서 붕 뜬다. 이미 떠 있으면 다음 봉우리는 그대로 넘어간다.</summary>
        private void EnterSpan(RampSpan span)
        {
            _effects.EnterSpan();
            if (span.Kind == PieceKind.Gap)
            {
                _hop.Begin(_leapHeight, 0);
            }
            else if (span.Kind == PieceKind.Hump && _hop.IsOver)
            {
                _hop.Begin(_humpHeight, 0);
            }
        }

        private void ClearSpan(RampSpan span)
        {
            if (span.Last)
            {
                SpanFinished?.Invoke(span.Kind, true);
            }
        }

        /// <summary>점프대의 point번째 점까지 오는 동안 다 내려온 내리막을 알린다.</summary>
        private void FinishDrops(int point)
        {
            const double Thrilling = 4; // 이만큼 빨라지면 가장 세게 연출한다
            var drops = _track.Run.Ride.Drops;
            while (_dropped < drops.Count && point >= drops[_dropped].Point)
            {
                var drop = drops[_dropped++];
                _effects.Swoop(_penguin.position, Mathf.Clamp01((float)(Math.Log(drop.Gain) / Math.Log(Thrilling))));
                Dropped?.Invoke(drop.Total);
            }
        }
    }
}
