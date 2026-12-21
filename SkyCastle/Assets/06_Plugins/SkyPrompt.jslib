mergeInto(LibraryManager.library, {
  SkyPrompt: function (title, value) {
    var result = window.prompt(UTF8ToString(title), UTF8ToString(value));
    if (result === null) result = UTF8ToString(value);
    var size = lengthBytesUTF8(result) + 1;
    var buffer = _malloc(size);
    stringToUTF8(result, buffer, size);
    return buffer;
  }
});
