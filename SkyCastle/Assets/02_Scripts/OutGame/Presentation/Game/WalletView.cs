using System;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>내 돈과 최고 거리 칸. 번 돈은 동전이 날아들며 띠리리링 올라간다.</summary>
    public sealed class WalletView : MonoBehaviour, IWalletView
    {
        [SerializeField] private Text _money;
        [SerializeField] private Text _best;
        [Tooltip("날아가는 동안과 다른 펭귄에게 놀러 갔을 때 숨기는 칸들")]
        [SerializeField] private GameObject[] _panels;
        [Tooltip("돈 칸(동전이 들어올 때 튄다)과 날아가는 동전")]
        [SerializeField] private UiMotion _moneyMotion;
        [SerializeField] private CoinRainView _coins;
        [Tooltip("돈이 올라가는 소리만 내는 자리")]
        [SerializeField] private AudioSource _audio;
        [SerializeField] private AudioClip _coin;
        [Tooltip("풍덩 소리만 남기고 조용히 쉬었다가 돈이 올라가기 시작할 때까지의 시간(초)")]
        [SerializeField] private float _countDelay = 0.4f;
        [Tooltip("돈이 올라가는 데 걸리는 시간(초)")]
        [SerializeField] private float _countSeconds = 1.4f;
        [Tooltip("띠리리링: 올라가는 동안 소리를 내는 간격(초)")]
        [SerializeField] private float _tickInterval = 0.07f;

        public void Show(string money, string best)
        {
            _money.text = money;
            _best.text = best;
        }

        public void SetVisible(bool isVisible)
        {
            foreach (var panel in _panels)
            {
                panel.SetActive(isVisible);
            }
        }

        /// <summary>잠깐 쉰 뒤 돈이 from에서 to까지 띠리리링 하며 올라간다. 처음엔 빠르고 끝에서 느려진다.</summary>
        public async Awaitable CountAsync(double from, double to, string best, Func<double, string> format)
        {
            Show(format(from), best);
            await Awaitable.WaitForSecondsAsync(_countDelay, destroyCancellationToken);
            _coins.Play();
            var nextTick = 0f;
            var ticks = 0;
            for (var t = 0f; t < 1; t += Time.deltaTime / _countSeconds)
            {
                var eased = 1 - (1 - t) * (1 - t) * (1 - t);
                Show(format(from + Math.Floor((to - from) * eased)), best);
                if (t >= nextTick)
                {
                    nextTick = t + _tickInterval / _countSeconds;
                    PlayCoin(Mathf.Min(2.2f, 0.9f + ticks * 0.06f)); // 소리가 점점 높아진다
                    _moneyMotion.Punch();
                    ticks++;
                }

                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }

            Show(format(to), best);
            PlayCoin(2.4f); // 마지막 '띵'
        }

        private void PlayCoin(float pitch)
        {
            _audio.pitch = pitch;
            _audio.PlayOneShot(_coin);
        }
    }
}
