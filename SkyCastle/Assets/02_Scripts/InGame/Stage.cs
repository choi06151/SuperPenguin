using SkyCastle.Domain;
using SkyCastle.Shared;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>씬에 놓인 컴포넌트를 서로 연결한다. 게임 규칙은 여기 두지 않는다.</summary>
    public sealed class Stage : MonoBehaviour
    {
        [SerializeField] private PunchInput _input;
        [SerializeField] private Puncher _puncher;
        [SerializeField] private AutoPuncher _autoPuncher;
        [SerializeField] private FistView _fist;
        [SerializeField] private TreeView _tree;
        [SerializeField] private StudentHead _head;
        [SerializeField] private HeadStrike _strike;
        [SerializeField] private ComboCounter _combo;
        [SerializeField] private DropSpawner _spawner;
        [SerializeField] private RewardResolver _resolver;
        [SerializeField] private FloatingTextSpawner _texts;
        [SerializeField] private MomSpeaker _mom;
        [SerializeField] private SquirrelHelper _squirrel;
        [SerializeField] private MonkHelper _monk;
        [SerializeField] private MomHelper _momHelper;

        public IMomVoice Mom => _mom;

        public void Initialize(IStageStats stats, IRewardReceiver rewards, ISoundPlayer sound)
        {
            _head.Initialize(stats, _combo);
            _strike.Initialize(sound);
            _spawner.Initialize(stats, _head);
            _resolver.Initialize(rewards, sound);
            _spawner.Landed += _resolver.Resolve;
            _fist.Initialize(stats);
            _tree.Initialize(stats);
            _puncher.Initialize(stats);
            _puncher.Punched += () =>
            {
                _fist.Swing();
                _tree.Shake();
                sound.Play(SoundId.Punch);
                _spawner.Spawn(stats.DropsPerPunch, true);
            };
            _input.Pressed += _puncher.TryPunch;
            _autoPuncher.Initialize(stats, _puncher);
            _squirrel.Initialize(stats, _spawner);
            _monk.Initialize(stats, rewards, _strike, _texts);
            _momHelper.Initialize(stats, rewards, _strike, _mom);
        }
    }
}
