using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>로그인 화면 뒤의 무대. 제목 위의 펭귄과 해는 누르면 반응하고, 얼음 위의 구경꾼은 누가 물에 빠질 때마다 폴짝 뛴다.</summary>
    public sealed class LoginStage : MonoBehaviour
    {
        [SerializeField] private PenguinIdle _penguin;
        [SerializeField] private PenguinIdle _watcher;
        [SerializeField] private DivingPenguin _diver;
        [SerializeField] private SunFace _sun;
        [SerializeField] private LoginAudio _audio;

        /// <summary>제목 위의 펭귄을 눌렀다. 씬의 투명한 버튼이 부른다.</summary>
        public void PokePenguin() => _audio.Quack(_penguin.Poke());

        /// <summary>해를 눌렀다. 씬의 투명한 버튼이 부른다.</summary>
        public void PokeSun() => _audio.PokeSun(_sun.Poke());

        private void Start()
        {
            Settle(_penguin);
            Settle(_watcher);
            _diver.Splashed += _watcher.Cheer;
            _diver.Splashed += _audio.Splash;
        }

        private static void Settle(PenguinIdle penguin)
        {
            penguin.GetComponent<SpriteFrameAnimator>().Play("idle");
            penguin.Begin(penguin.transform.position);
        }
    }
}
