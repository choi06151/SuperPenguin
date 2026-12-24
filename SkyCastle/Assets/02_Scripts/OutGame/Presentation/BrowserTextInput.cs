using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace SkyCastle.Presentation
{
    /// <summary>
    /// 웹에서 입력칸을 누르면 게임 위에 브라우저의 입력창을 띄운다. 유니티 입력칸은 웹에서 한글 조합과 휴대폰 자판이 제대로 안 된다.
    /// 브라우저의 prompt 창은 itch.io처럼 다른 사이트에 끼워 넣은 페이지에서 막히므로 쓰지 않는다.
    /// 에디터에서는 아무것도 하지 않는다.
    /// </summary>
    [RequireComponent(typeof(InputField))]
    public sealed class BrowserTextInput : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private string _title;
        [SerializeField] private int _maxLength = 40;
        [Tooltip("한글을 쓰는 칸. 끄면 휴대폰에서만 입력창을 띄운다")]
        [SerializeField] private bool _korean;

#if UNITY_WEBGL && !UNITY_EDITOR
        private InputField _field;

        [DllImport("__Internal")]
        private static extern void SkyTextInput(string target, string title, string value, int maxLength, bool secret);

        private void Awake()
        {
            _field = GetComponent<InputField>();
            _field.readOnly = UsesBrowser;
        }

        private bool UsesBrowser => _korean || Application.isMobilePlatform;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!UsesBrowser || !_field.interactable)
            {
                return;
            }

            WebGLInput.captureAllKeyboardInput = false; // 자판 입력을 브라우저에 넘긴다
            SkyTextInput(name, _title, _field.text, _maxLength, _field.contentType == InputField.ContentType.Password);
        }

        /// <summary>브라우저 입력창이 닫혔다. 취소했으면 원래 글자가 온다. SkyPrompt.jslib가 이름으로 부른다.</summary>
        public void ReceiveText(string text)
        {
            WebGLInput.captureAllKeyboardInput = true;
            _field.text = text;
        }
#else
        public void OnPointerClick(PointerEventData eventData)
        {
        }
#endif
    }
}
