using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>그림을 차례로 넘긴다. 바탕 동작(Play) 위에 짧은 동작(Shoot)을 한 번 끼워 넣을 수 있다.</summary>
    public sealed class SpriteFrameAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private SpriteClip[] _clips;

        private SpriteClip _current;
        private SpriteClip _shot;
        private float _time;

        /// <summary>바탕 동작을 바꾼다. 이미 그 동작이면 이어서 재생하고, 끼워 넣은 동작이 있으면 끝난 뒤에 보인다.</summary>
        public void Play(string name)
        {
            if (_current != null && _current.Name == name)
            {
                return;
            }

            _current = Find(name) ?? _current;
            if (_shot == null)
            {
                Begin(_current);
            }
        }

        /// <summary>짧은 동작을 한 번 재생하고 바탕 동작으로 돌아간다.</summary>
        public void Shoot(string name)
        {
            _shot = Find(name);
            if (_shot != null)
            {
                Begin(_shot);
            }
        }

        /// <summary>끼워 넣은 동작을 멈추고 곧바로 name을 처음부터 재생한다.</summary>
        public void Cut(string name)
        {
            _shot = null;
            _current = null;
            Play(name);
        }

        private void Update()
        {
            _time += Time.deltaTime;
            if (_shot != null && _time * _shot.Fps >= _shot.Frames.Length)
            {
                _shot = null;
                Begin(_current);
            }

            var clip = _shot ?? _current;
            if (clip != null)
            {
                _renderer.sprite = clip.Frames[(int)(_time * clip.Fps) % clip.Frames.Length];
            }
        }

        private void Begin(SpriteClip clip)
        {
            if (clip == null)
            {
                return;
            }

            _time = 0;
            _renderer.transform.SetLocalPositionAndRotation(clip.Offset, Quaternion.Euler(0, 0, clip.Angle));
            _renderer.sprite = clip.Frames[0];
        }

        private SpriteClip Find(string name)
        {
            foreach (var clip in _clips)
            {
                if (clip.Name == name)
                {
                    return clip;
                }
            }

            return null;
        }
    }
}
