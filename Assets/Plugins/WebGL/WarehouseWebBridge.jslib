mergeInto(LibraryManager.library, {
  WarehouseBridge_SendMoveSelection: function (payloadPointer) {
    var payloadJson = UTF8ToString(payloadPointer);

    window.dispatchEvent(
      new CustomEvent(
        "unityMoveSelectionCompleted",
        {
          detail: payloadJson
        }
      )
    );

    if (
      typeof window.onUnityMoveSelectionCompleted === "function"
    ) {
      window.onUnityMoveSelectionCompleted(payloadJson);
    }
  }
});