using System;
using System.Collections.Generic;
using SkyCastle.Domain;
using SkyCastle.UseCases;
using UnityEngine;

namespace SkyCastle.Presentation
{
    /// <summary>착지한 뒤: 영수증을 보여 주고, 돈이 올라가고, 저장하고, 새 칭호를 알린다.</summary>
    public sealed class ResultPresenter
    {
        private const float RecoverSeconds = 1.1f; // 펭귄이 빠져나와 정신을 차릴 때까지
        private const float RecordPitch = 1.2f; // 신기록 소리의 높이. 강화할 때보다 들뜨게
        private const double GoodRamp = 1.1; // 점프대에서 이만큼 빨라졌으면 덕분이라고 적는다

        private readonly IGameView _view;
        private readonly IWalletView _wallet;
        private readonly ISoundPlayer _sounds;
        private readonly GameState _state;
        private readonly RampService _ramp;
        private readonly WorldMap _world;
        private readonly ProgressService _progress;
        private string _title; // 최고 거리로 받은 칭호

        public ResultPresenter(IGameView view, IWalletView wallet, ISoundPlayer sounds, GameState state, RampService ramp, WorldMap world,
            ProgressService progress)
        {
            _view = view;
            _wallet = wallet;
            _sounds = sounds;
            _state = state;
            _ramp = ramp;
            _world = world;
            _progress = progress;
            _title = world.TitleOf(state.Player.Intel);
        }

        /// <summary>착지 결과를 보여 주고 돈이 올라가는 연출까지 마친다. 끝나면 다음 발사를 받을 수 있다.</summary>
        public async Awaitable ShowAsync(FlightResult result)
        {
            _view.ShowMessage("");
            _view.ShowResult(NumberFormat.Distance(result.Report.Distance), NumberFormat.Earned(result.Money), result.IsBest,
                Lines(result), EndsDown() ? "점프대가 땅을 향해 끝나 날아오르지 못했다" : "");
            if (result.Report.Landmark != null)
            {
                _sounds.Play(SoundId.Landmark);
            }

            var after = _state.Player.Money;
            var before = Math.Max(0, after - result.Money);
            await _wallet.CountAsync(before, after, NumberFormat.Best(_state.Player.Intel), NumberFormat.Money);
            if (result.IsBest)
            {
                _sounds.Play(SoundId.Upgrade, RecordPitch); // 착지 직후의 고요를 깨지 않게 돈이 다 올라간 뒤에 낸다
            }

            await Awaitable.WaitForSecondsAsync(RecoverSeconds);
            SaveAsync();
        }

        /// <summary>최고 거리가 늘어 칭호가 바뀌었으면 상장으로 알린다.</summary>
        public void AnnounceTitle()
        {
            var title = _world.TitleOf(_state.Player.Intel);
            if (title != _title)
            {
                _title = title;
                _view.ShowAward(title, $"{NumberFormat.Distance(_state.Player.Intel)}를 날았기에\n이 상장을 줍니다");
                _sounds.Play(SoundId.Landmark);
            }
        }

        /// <summary>영수증에 적을 줄. 더 간 거리의 까닭이 먼저, 더 번 돈의 까닭이 나중이다. 티가 안 나는 것은 적지 않는다.</summary>
        private IEnumerable<(string Reason, string Value)> Lines(FlightResult result)
        {
            var report = result.Report;
            if (!EndsDown() && (report.RampGain >= GoodRamp || report.RampGain <= FlightTexts.Tired))
            {
                yield return (report.RampGain > 1 ? "점프대 덕분에" : "점프대에서 힘 빠짐", $"속력 {NumberFormat.Times(report.RampGain)}");
            }

            foreach (var (name, meters) in new[]
                { ("순풍", report.Boosts.Wind), ("날개", report.Boosts.Wing), ("제트", report.Boosts.Jet), ("구름", report.Boosts.Cloud) })
            {
                if (meters >= 1)
                {
                    yield return (name, $"+{NumberFormat.Distance(meters)}");
                }
            }

            if (report.Landmark != null)
            {
                yield return ($"{report.Landmark}에 꽂힘", NumberFormat.Earned(result.LandingMoney));
            }

            if (result.SkyMoney > 0)
            {
                yield return ("하늘에서 주움", NumberFormat.Earned(result.SkyMoney));
            }

            if (result.TrickMoney > 0)
            {
                yield return (TrickText(report), NumberFormat.Earned(result.TrickMoney));
            }

            if (result.GoldMoney > 0)
            {
                yield return ("복주머니", NumberFormat.Earned(result.GoldMoney));
            }
        }

        private static string TrickText(FlightReport report)
        {
            var tricks = new List<string>();
            if (report.Loops > 0)
            {
                tricks.Add($"루프 {report.Loops}번");
            }

            if (report.Turns > 0)
            {
                tricks.Add(FlightTexts.Spin(report.Turns));
            }

            return tricks.Count > 0 ? string.Join(" + ", tricks) : "묘기";
        }

        private bool EndsDown()
        {
            var steps = _ramp.RampSteps;
            return steps.Count > 0 && steps[steps.Count - 1].Kind == PieceKind.Slope && steps[steps.Count - 1].Angle < 0;
        }

        private async void SaveAsync() => await _progress.SaveAsync();
    }
}
