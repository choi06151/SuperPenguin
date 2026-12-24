using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>결과 영수증의 한 줄. 왼쪽에 까닭, 오른쪽에 값.</summary>
    public sealed class ResultRowView : MonoBehaviour
    {
        [SerializeField] private Text _reason;
        [SerializeField] private Text _value;

        public void Show(string reason, string value)
        {
            _reason.text = reason;
            _value.text = value;
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
