using System;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.Presentation
{
    /// <summary>점프대를 타고 날아가는 동안 일어나는 일을 글씨와 소리로 알린다.</summary>
    public sealed class FlightPresenter
    {
        private const int HintFlaps = 3; // 이만큼 날갯짓하면 안내를 치운다
        private const float SkyNoticeSeconds = 1f;
        private const float BoostNoticeSeconds = 1.4f;
        private const double HugeDrop = 2;
        private const float ZoneSoundGap = 0.5f; // 구간을 연달아 넘으면 이만큼(초)에 한 번만 소리를 낸다

        private readonly IFlightView _view;
        private readonly INoticeView _notices;
        private readonly ISoundPlayer _sounds;
        private readonly GameState _state;
        private readonly WorldMap _world;
        private readonly RampService _ramp;
        private string _flapHint;
        private string _skyNotice;
        private float _skyNoticeUntil;
        private bool _spinning;
        private int _zone;
        private float _nextZoneSound;
        private int _bestTier; // 접속한 뒤로 도달한 가장 높은 속도 단계

        public FlightPresenter(IFlightView view, INoticeView notices, ISoundPlayer sounds, GameState state, WorldMap world, RampService ramp)
        {
            _view = view;
            _notices = notices;
            _sounds = sounds;
            _state = state;
            _world = world;
            _ramp = ramp;
        }

        /// <summary>새로 발사한다. 지난 비행에서 적던 것을 잊는다.</summary>
        public void Begin()
        {
            _spinning = false;
            _zone = 0;
            _flapHint = "화면을 마구 눌러 날갯짓!";
        }

        /// <summary>비행 중 지금까지의 거리와 그 지역. 높이는 숫자 대신 하늘 배경과 구간을 넘는 알림으로 느끼게 한다. 회전 문을 지났으면 바퀴 수도 보여 준다.</summary>
        public void ShowProgress(double distance, double height, double turns, int flaps)
        {
            _notices.ShowMessage("");
            var region = _world.DistanceZoneIndex(distance);
            var zone = _world.HeightZoneIndex(height);
            if (zone > _zone)
            {
                _zone = zone;
                _notices.ShowBanner($"{_world.Heights.NameOf(zone)} 돌파!");
                PlayZoneSound();
            }

            var places = _world.Distances;
            _view.ShowGauge(places.PositionOf(distance), places.PositionOf(_state.Player.Intel), places.ArtOf,
                $"다음 {places.NameOf(region + 1)} {NumberFormat.Distance(places.StartOf(region + 1))}");

            var notice = Time.time < _skyNoticeUntil ? _skyNotice
                : flaps < HintFlaps ? _flapHint
                : _spinning ? $"{FlightTexts.Spin(turns)}!" : "";
            _view.ShowDistance(NumberFormat.Distance(distance), places.NameOf(region), notice);
        }

        private void PlayZoneSound()
        {
            if (Time.time >= _nextZoneSound)
            {
                _nextZoneSound = Time.time + ZoneSoundGap;
                _sounds.Play(SoundId.Speed, 1.3f);
            }
        }

        /// <summary>날갯짓했다. 소리 높이를 조금씩 바꿔 연달아 눌러도 지루하지 않게 한다.</summary>
        public void ShowFlap() => _sounds.Play(SoundId.Flap, UnityEngine.Random.Range(0.9f, 1.25f));

        /// <summary>한 단계 빨라졌다. 처음 도달한 단계만 글씨로 알리고, 그 뒤로는 소리와 고리 연출로 충분하다.</summary>
        public void ShowSpeedTier(int tier, string name)
        {
            _sounds.Play(SoundId.Boom, 0.8f + 0.15f * tier);
            if (tier > _bestTier)
            {
                _bestTier = tier;
                _notices.ShowBanner($"{name}!");
            }
        }

        /// <summary>강화나 구름이 거리를 늘려 주는 순간. meters는 덕분에 더 가는 거리.</summary>
        public void ShowBoost(BoostKind kind, double meters)
        {
            if (meters < 1)
            {
                return;
            }

            var (cry, sound, pitch) = BoostNote(kind);
            ShowNotice($"<color=#F2C14E>{cry}! +{NumberFormat.Distance(meters)}</color>", BoostNoticeSeconds);
            _sounds.Play(sound, pitch);
        }

        /// <summary>하늘에서 무언가에 부딪혔다.</summary>
        public void ShowSkyHit(SkyObject sky)
        {
            var (effect, sound) = SkyNote(sky);
            ShowNotice($"{sky.Name}{effect}", SkyNoticeSeconds);
            _sounds.Play(sound);
        }

        /// <summary>루프·끊어진 다리를 지났거나, 속력이 모자라 떨어졌다.</summary>
        public void ShowSpan(PieceKind kind, bool isCleared)
        {
            if (!isCleared)
            {
                _flapHint = $"{FlightTexts.FallPlace(kind)}에서 떨어졌다! 날갯짓!";
                _notices.ShowMessage("<size=90>속력이 모자라...</size>");
                _sounds.Play(SoundId.Fail);
                return;
            }

            var (name, pitch) = FlightTexts.BonusOf(kind);
            ShowBonus(name, $"돈 {NumberFormat.Percent(_ramp.MoneyGainOf(kind))}", BonusPaper.Money);
            _sounds.Play(SoundId.Loop, pitch);
        }

        /// <summary>점프대의 긴 내리막을 다 내려왔거나 느려진 채로 끝났다. 많이 빨라질수록 크게 알린다.</summary>
        public void ShowDropped(double gain)
        {
            var speed = $"속력 {NumberFormat.Times(gain)}";
            if (gain < 1)
            {
                ShowBonus("힘이 빠졌다...", speed, BonusPaper.Miss);
                _sounds.Play(SoundId.Fail, 1.2f);
                return;
            }

            var isHuge = gain >= HugeDrop;
            ShowBonus(isHuge ? "<size=64>낙하 가속!!</size>" : "낙하 가속!", speed, BonusPaper.Speed);
            _sounds.Play(isHuge ? SoundId.Boom : SoundId.Speed, isHuge ? 1.2f : 0.9f);
        }

        /// <summary>펭귄이 파츠를 지나갔다. effect는 그 자리에서 실제로 얻은 세기.</summary>
        public void ShowPartPassed(PartKind kind, double effect)
        {
            if (kind == PartKind.None)
            {
                return;
            }

            var note = PartNotes.Of(kind);
            effect = Math.Round(effect, 2); // 잠깐 보이는 글씨라 정수 %로 짧게
            if (note.IsMiss(effect))
            {
                ShowBonus(note.Miss, note.MissReason, BonusPaper.Miss);
                _sounds.Play(SoundId.Deny);
                return;
            }

            _spinning |= kind == PartKind.Spin;
            ShowBonus(note.Bonus, note.BonusText(effect), note.Paper);
            _sounds.Play(note.Sound);
        }

        private void ShowBonus(string name, string effect, Color paper) => _view.ShowBonus($"{name}\n<size=38>{effect}</size>", paper);

        /// <summary>표지판 아래 한 줄에 잠깐 적는다.</summary>
        private void ShowNotice(string text, float seconds)
        {
            _skyNotice = text;
            _skyNoticeUntil = Time.time + seconds;
        }

        private static (string Cry, SoundId Sound, float Pitch) BoostNote(BoostKind kind)
        {
            switch (kind)
            {
                case BoostKind.Wind:
                    return ("순풍 돌풍", SoundId.Speed, 1);
                case BoostKind.Wing:
                    return ("날개 활공", SoundId.Speed, 0.8f);
                case BoostKind.Jet:
                    return ("제트 분사", SoundId.Jet, 1);
                default:
                    return ("구름 점프", SoundId.Cloud, 1);
            }
        }

        private static (string Effect, SoundId Sound) SkyNote(SkyObject sky)
        {
            switch (sky.Kind)
            {
                case SkyKind.Up:
                    return ("! 위로 붕!", SoundId.Spring);
                case SkyKind.Forward:
                    return ("! 앞으로 쌩!", SoundId.Speed);
                case SkyKind.Money:
                    return ($"! 돈 {NumberFormat.Percent(sky.Power)}", SoundId.Money);
                default:
                    return ("... 느려졌다", SoundId.Fail);
            }
        }
    }
}
