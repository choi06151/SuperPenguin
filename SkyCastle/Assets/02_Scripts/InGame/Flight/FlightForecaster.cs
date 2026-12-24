using System;
using System.Collections.Generic;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>발사하지 않고 결과를 계산한다. 실제 발사와 같은 길과 같은 물리를 쓰고, 계산이 끝나면 무대를 되돌려 화면은 바뀌지 않는다.</summary>
    public sealed class FlightForecaster : MonoBehaviour, IFlightForecaster
    {
        [SerializeField] private LaunchTrack _track;
        [SerializeField] private StageScroll _scroll;

        private IStageStats _stats;
        private IRampShape _shape;

        /// <summary>지금 화면에 보이는 무대의 주인.</summary>
        public void SetStage(IStageStats stats, IRampShape shape)
        {
            _stats = stats;
            _shape = shape;
        }

        public FlightForecast Forecast() => Forecast(_stats, _shape.RampSteps);

        public FlightForecast Forecast(IStageStats stats) => Forecast(stats, _shape.RampSteps);

        public FlightForecast Forecast(string pieceId, int at) => Forecast(_stats, _shape.RampStepsWith(pieceId, at));

        private FlightForecast Forecast(IStageStats stats, IReadOnlyList<RampStep> steps)
        {
            var offset = _scroll.Offset;
            _scroll.MoveTo(Vector2.zero);
            _track.Draw(stats, steps);
            _track.Build(stats);
            var flight = _track.CreateFlight(stats);
            flight.Finish();
            var forecast = new FlightForecast(Math.Min(_track.Meters + flight.Path.Range, Player.Limit), Math.Min(flight.Peak, Player.Limit),
                _track.Run.Ride.Total, _track.ExitAngle, _track.Run.FellFrom);
            _track.Draw(_stats, _shape.RampSteps);
            _scroll.MoveTo(offset);
            return forecast;
        }
    }
}
