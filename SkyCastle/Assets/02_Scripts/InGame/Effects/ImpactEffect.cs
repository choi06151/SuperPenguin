using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.InGame
{
    public sealed class ImpactEffect : MonoBehaviour
    {
        [SerializeField] private Image _image;

        private float _timer;

        public void Show(Vector3 worldPosition)
        {
            transform.position = worldPosition;
            _image.enabled = true;
            _timer = 0.12f;
        }

        private void Awake() => _image.enabled = false;

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer <= 0)
            {
                _image.enabled = false;
            }
        }
    }
}
