using UnityEngine;

namespace SkyCastle.InGame
{
    public sealed class SpriteFrameAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private SpriteClip[] _clips;

        private SpriteClip _current;
        private float _time;

        public void Play(string name)
        {
            foreach (var clip in _clips)
            {
                if (clip.Name == name)
                {
                    _current = clip;
                    _time = 0;
                    _renderer.transform.localPosition = clip.Offset;
                    _renderer.sprite = clip.Frames[0];
                    return;
                }
            }
        }

        private void Update()
        {
            if (_current == null)
            {
                return;
            }

            _time += Time.deltaTime;
            _renderer.sprite = _current.Frames[(int)(_time * _current.Fps) % _current.Frames.Length];
        }
    }
}
