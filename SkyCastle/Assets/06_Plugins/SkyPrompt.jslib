mergeInto(LibraryManager.library, {
  // 게임 위에 입력창을 띄운다. 확인하거나 취소하면 target 오브젝트의 ReceiveText를 부른다.
  // window.prompt는 다른 사이트에 끼워 넣은 페이지(itch.io)에서 막혀서 쓸 수 없다.
  SkyTextInput: function (target, title, value, maxLength, secret) {
    var name = UTF8ToString(target);
    var before = UTF8ToString(value);
    if (document.getElementById('sky-text-input')) return;
    var full = document.fullscreenElement;
    if (full && full.tagName === 'CANVAS') document.exitFullscreen(); // 캔버스 위에는 아무것도 띄울 수 없다
    var root = full && full.tagName !== 'CANVAS' ? full : document.body;

    var back = document.createElement('form');
    back.id = 'sky-text-input';
    back.style.cssText = 'position:fixed;inset:0;z-index:9999;display:flex;align-items:flex-start;justify-content:center;padding-top:18vh;background:rgba(0,0,0,.6);font-family:sans-serif';
    var box = document.createElement('div');
    box.style.cssText = 'box-sizing:border-box;width:min(88vw,420px);padding:20px;background:#f7e7c1;border:5px solid #000;border-radius:14px';
    var label = document.createElement('label');
    label.textContent = UTF8ToString(title);
    label.style.cssText = 'display:block;margin-bottom:12px;font-size:18px;font-weight:bold;color:#0d0a0a';
    var field = document.createElement('input');
    field.type = secret ? 'password' : 'text';
    field.value = before;
    field.maxLength = maxLength;
    field.autocomplete = 'off';
    field.autocapitalize = 'none';
    field.style.cssText = 'box-sizing:border-box;width:100%;padding:12px;font-size:20px;color:#000;background:#fff;border:3px solid #000;border-radius:8px';
    var row = document.createElement('div');
    row.style.cssText = 'display:flex;gap:10px;margin-top:14px';
    function button(text, type, color, ink) {
      var made = document.createElement('button');
      made.type = type;
      made.textContent = text;
      made.style.cssText = 'flex:1;padding:12px;font-size:18px;font-weight:bold;border:3px solid #000;border-radius:8px;cursor:pointer;background:' + color + ';color:' + ink;
      row.appendChild(made);
      return made;
    }
    var cancel = button('취소', 'button', '#fff', '#0d0a0a');
    button('확인', 'submit', '#c5533a', '#fff');
    label.appendChild(field);
    field.style.marginTop = '10px';
    box.appendChild(label);
    box.appendChild(row);
    back.appendChild(box);

    function close(text) {
      if (!back.parentNode) return;
      back.parentNode.removeChild(back);
      SendMessage(name, 'ReceiveText', text);
    }
    back.addEventListener('submit', function (event) { event.preventDefault(); close(field.value); });
    cancel.addEventListener('click', function () { close(before); });
    // 누르고 치는 것이 뒤의 게임에 닿지 않게 한다
    ['keydown', 'keyup', 'keypress', 'mousedown', 'mouseup', 'touchstart', 'touchend', 'pointerdown', 'pointerup', 'wheel'].forEach(function (type) {
      back.addEventListener(type, function (event) {
        event.stopPropagation();
        if (type === 'keydown' && event.key === 'Escape') close(before);
      });
    });
    root.appendChild(back);
    field.focus();
    field.select();
  }
});
