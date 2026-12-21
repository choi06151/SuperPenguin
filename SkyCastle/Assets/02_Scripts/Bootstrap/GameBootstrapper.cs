using SkyCastle.Domain;
using SkyCastle.InGame;
using SkyCastle.Presentation;
using SkyCastle.Shared;
using SkyCastle.UseCases;
using UnityEngine;
using Random = System.Random;

namespace SkyCastle.Bootstrap
{
    /// <summary>게임 씬의 조립 지점.</summary>
    public sealed class GameBootstrapper : MonoBehaviour
    {
        public const string SceneName = "Game";

        [SerializeField] private Stage _stage;
        [SerializeField] private GamePresenter _presenter;
        [SerializeField] private SynthSoundPlayer _sound;

        private async void Start()
        {
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            var backend = SessionContext.Backend;
            var state = SessionContext.State;
            if (state == null)
            {
                // 에디터에서 Game 씬을 바로 실행하면 저장 없는 둘러보기로 시작한다.
                backend = BackendFactory.Offline();
                state = await new SessionService(backend).StartAsync(null, null, null, false);
            }

            var rules = new GameRules(state, new Random());
            _stage.Initialize(rules, rules, _sound);
            _presenter.Initialize(state, rules, new ProgressService(backend, state),
                new ExamService(backend.Catalog, state), _sound, _stage.Mom);
            _stage.Mom.Say("화면을 눌러\n나무를 쳐!", MomFace.Happy, 5);
        }
    }
}
