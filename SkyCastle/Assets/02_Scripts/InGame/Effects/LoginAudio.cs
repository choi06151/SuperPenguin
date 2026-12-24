using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>로그인 화면의 소리: 게임과 같은 배경음악, 펭귄과 해를 눌렀을 때, 펭귄이 바다에 빠질 때.</summary>
    public sealed class LoginAudio : MonoBehaviour
    {
        [Tooltip("계속 도는 배경음악. 게임 화면으로 넘어가면 듣던 자리부터 이어진다")]
        [SerializeField] private AudioSource _music;
        [Tooltip("누를 때마다 나는 소리의 자리")]
        [SerializeField] private AudioSource _voice;
        [Tooltip("바다에 빠지는 소리의 자리. 몇 초마다 나므로 작게 둔다")]
        [SerializeField] private AudioSource _splash;
        [SerializeField] private AudioClip _quack;
        [SerializeField] private AudioClip _yelp;
        [SerializeField] private AudioClip _giggle;

        /// <summary>배경음악이 지금 어디쯤인가(초).</summary>
        public float MusicTime => _music.time;

        /// <summary>눌린 펭귄이 꽥 한다. 어지러우면 낮게 운다.</summary>
        public void Quack(bool dizzy) => Play(_quack, (dizzy ? 0.7f : 1) * Random.Range(0.9f, 1.2f));

        /// <summary>눌린 해가 놀란다. 더 누르면 간지러워한다.</summary>
        public void PokeSun(bool tickled) => Play(tickled ? _giggle : _yelp, tickled ? Random.Range(0.95f, 1.1f) : 0.7f);

        public void Splash()
        {
            _splash.pitch = Random.Range(1.1f, 1.3f);
            _splash.Play();
        }

        private void Play(AudioClip clip, float pitch)
        {
            _voice.clip = clip;
            _voice.pitch = pitch;
            _voice.Play();
        }
    }
}
