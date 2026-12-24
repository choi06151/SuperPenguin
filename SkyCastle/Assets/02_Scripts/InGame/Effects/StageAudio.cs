using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>무대의 소리: 펀치·발사·착지, 빠를수록 커지는 바람, 배경음악. 발사하면 음악이 끊기고, 펀치에 맞은 뒤부터 착지까지 비행 음악이 나온다.</summary>
    public sealed class StageAudio : MonoBehaviour
    {
        [Tooltip("효과음 자리들. 울리던 소리의 높이가 다음 소리 때문에 바뀌지 않게 돌아가며 쓴다")]
        [SerializeField] private AudioSource[] _voices;
        [Tooltip("계속 도는 바람 소리와 배경음악")]
        [SerializeField] private AudioSource _wind;
        [SerializeField] private AudioSource _music;
        [Tooltip("펀치에 맞은 뒤부터 착지까지의 음악. 비워 두면 그동안 음악이 없다")]
        [SerializeField] private AudioSource _flightMusic;
        [SerializeField] private AudioClip _punch;
        [SerializeField] private AudioClip _launch;
        [SerializeField] private AudioClip _land;
        [Tooltip("내리막 가속·돌풍에 바람을 가르는 소리")]
        [SerializeField] private AudioClip _whoosh;
        [Tooltip("대기 중 장난: 펭귄이 꽥 / 화들짝 / 해가 간지러움 / 펀치 기계가 힘을 모음 / 푸슉 빠짐")]
        [SerializeField] private AudioClip _quack;
        [SerializeField] private AudioClip _yelp;
        [SerializeField] private AudioClip _giggle;
        [SerializeField] private AudioClip _charge;
        [SerializeField] private AudioClip _fizzle;
        [Tooltip("가장 빠를 때 바람 소리의 크기와 높이(느릴 때~빠를 때)")]
        [SerializeField] private float _windVolume = 0.55f;
        [SerializeField] private Vector2 _windPitch = new Vector2(0.7f, 1.7f);
        [Tooltip("배경음악과 비행 음악의 크기")]
        [SerializeField] private float _musicVolume = 0.26f;
        [SerializeField] private float _flightVolume = 0.3f;
        [Tooltip("발사 버튼을 누른 뒤 배경음악이 사라지는 시간, 출발대로 돌아온 뒤 다시 커지는 시간(초)")]
        [SerializeField] private float _fadeOut = 0.15f;
        [SerializeField] private float _fadeIn = 0.4f;
        [Tooltip("펀치에 맞고 비행 음악이 시작될 때까지의 무음(초)")]
        [SerializeField] private float _punchSilence = 0.35f;
        [Tooltip("바람 소리가 속력을 따라가는 빠르기(1초에)")]
        [SerializeField] private float _follow = 2f;

        private int _nextVoice;
        private float _speed;
        private float _target;
        private bool _resting = true; // 출발대에 있어 배경음악이 나온다
        private float _flightDelay; // 비행 음악이 시작될 때까지 남은 시간

        /// <summary>지금 화면에서 얼마나 빠른가(0~1).</summary>
        public void SetSpeed(float speed) => _target = speed;

        /// <summary>배경음악을 그 자리(초)부터 잇는다.</summary>
        public void ContinueMusic(float time) => _music.time = time;

        /// <summary>발사 버튼을 눌렀다. 펀치 소리만 들리도록 배경음악을 멈춘다.</summary>
        public void Hush()
        {
            _resting = false;
            foreach (var voice in _voices)
            {
                voice.Stop(); // 장난치던 소리가 남아 있지 않게
            }
        }

        /// <summary>펀치에 맞아 출발했다. 잠깐 조용한 뒤 비행 음악이 처음부터 나온다.</summary>
        public void StartFlight() => _flightDelay = _punchSilence;

        /// <summary>내려앉았다. 음악과 바람이 한순간에 끊긴다.</summary>
        public void StopFlight()
        {
            _flightDelay = 0;
            _flightMusic.Stop();
            _speed = _target = 0;
            _wind.volume = 0;
        }

        /// <summary>출발대로 돌아왔다. 멈췄던 배경음악이 이어서 나온다.</summary>
        public void Rest()
        {
            StopFlight();
            _resting = true;
            _music.UnPause();
        }

        /// <summary>펀치에 맞았다. power 0~1. 셀수록 크고 낮게 울린다.</summary>
        public void Punch(float power) => Play(_punch, Mathf.Lerp(1.2f, 0.8f, power), Mathf.Lerp(0.7f, 1, power));

        public void Launch(float speed) => Play(_launch, Mathf.Lerp(0.85f, 1.3f, speed), 0.8f);

        /// <summary>바람을 가르며 빨라졌다. power 0~1.</summary>
        public void Whoosh(float power) => Play(_whoosh, Mathf.Lerp(1.2f, 0.85f, power), Mathf.Lerp(0.6f, 1, power));

        /// <summary>눌린 펭귄이 꽥 한다. 누를 때마다 높이가 조금씩 다르다.</summary>
        public void Quack(float pitch = 1) => Play(_quack, pitch * Random.Range(0.9f, 1.2f), 1);

        /// <summary>화들짝 놀란다.</summary>
        public void Yelp(float pitch = 1) => Play(_yelp, pitch, 1);

        public void Giggle() => Play(_giggle, Random.Range(0.95f, 1.1f), 1);

        /// <summary>펀치 기계가 힘을 모은다.</summary>
        public void Charge() => Play(_charge, 1, 1);

        /// <summary>펀치 기계의 힘이 푸슉 빠진다.</summary>
        public void Fizzle() => Play(_fizzle, 1, 1);

        /// <summary>얼음에 꽂혔다. speed는 떨어지던 빠르기(0~1).</summary>
        public void Land(float speed) => Play(_land, Mathf.Lerp(1.15f, 0.8f, speed), Mathf.Lerp(0.7f, 1, speed));

        private void Awake()
        {
            _wind.volume = 0;
            _flightMusic.volume = _flightVolume;
            _music.volume = _musicVolume;
        }

        private void Update()
        {
            _speed = Mathf.MoveTowards(_speed, _target, _follow * Time.deltaTime);
            _wind.volume = _windVolume * _speed;
            _wind.pitch = Mathf.Lerp(_windPitch.x, _windPitch.y, _speed);
            FadeMusic();
            CountDownFlight();
        }

        /// <summary>배경음악을 켜거나 끈다. 다 꺼지면 그 자리에서 멈춰 둔다.</summary>
        private void FadeMusic()
        {
            _music.volume = Mathf.MoveTowards(_music.volume, _resting ? _musicVolume : 0,
                _musicVolume * Time.deltaTime / (_resting ? _fadeIn : _fadeOut));
            if (_music.volume <= 0 && _music.isPlaying)
            {
                _music.Pause();
            }
        }

        private void CountDownFlight()
        {
            if (_flightDelay <= 0)
            {
                return;
            }

            _flightDelay -= Time.deltaTime;
            if (_flightDelay <= 0 && _flightMusic.clip != null)
            {
                _flightMusic.Play();
            }
        }

        private void Play(AudioClip clip, float pitch, float volume)
        {
            var voice = _voices[_nextVoice];
            _nextVoice = (_nextVoice + 1) % _voices.Length;
            voice.clip = clip;
            voice.pitch = pitch;
            voice.volume = volume;
            voice.Play();
        }
    }
}
