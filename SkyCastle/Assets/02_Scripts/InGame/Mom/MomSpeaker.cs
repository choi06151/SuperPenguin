using SkyCastle.Shared;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.InGame
{
    /// <summary>학부모의 표정과 말풍선.</summary>
    public sealed class MomSpeaker : MonoBehaviour, IMomVoice
    {
        [SerializeField] private Image _mom;
        [SerializeField] private GameObject _bubble;
        [SerializeField] private Text _speech;
        [SerializeField] private Sprite _normal;
        [SerializeField] private Sprite _angry;
        [SerializeField] private Sprite _happy;
        [SerializeField] private float _nagInterval = 14;
        [SerializeField, TextArea] private string[] _nags;

        private float _nagTimer;
        private float _speechTimer;

        public void Say(string text, MomFace face = MomFace.Normal, float seconds = 3)
        {
            _mom.sprite = face == MomFace.Angry ? _angry : face == MomFace.Happy ? _happy : _normal;
            _speech.text = text;
            _bubble.SetActive(true);
            _speechTimer = seconds;
        }

        private void Awake() => _bubble.SetActive(false);

        private void Update()
        {
            _nagTimer += Time.deltaTime;
            if (_nagTimer > _nagInterval && _nags.Length > 0)
            {
                _nagTimer = 0;
                Say(_nags[Random.Range(0, _nags.Length)]);
            }

            if (_speechTimer <= 0)
            {
                return;
            }

            _speechTimer -= Time.deltaTime;
            if (_speechTimer <= 0)
            {
                _bubble.SetActive(false);
                _mom.sprite = _normal;
            }
        }
    }
}
