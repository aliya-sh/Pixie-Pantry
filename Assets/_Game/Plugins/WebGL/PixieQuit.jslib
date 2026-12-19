// Quit in the browser. A web page cannot close its own tab, so after the game saves and
// stops, this replaces it with a "thanks for playing" card and a Play again button.
mergeInto(LibraryManager.library, {
  PixieShowQuitPage: function () {
    document.body.innerHTML =
      '<div style="position:fixed;inset:0;display:flex;align-items:center;justify-content:center;' +
      'background:#d9cff0;font-family:Segoe UI,Arial,sans-serif;color:#3b2a5e;text-align:center">' +
      '<div style="background:#fff8ec;border-radius:28px;padding:36px 40px;max-width:340px;' +
      'box-shadow:0 10px 30px rgba(60,40,100,.25)">' +
      '<div style="font-size:28px;font-weight:700;margin-bottom:12px">Thanks for playing!</div>' +
      '<div style="font-size:17px;margin-bottom:24px">Your progress is saved.<br>You can close this tab now.</div>' +
      '<button onclick="location.reload()" style="font-size:18px;font-weight:700;color:#fff;' +
      'background:#e8708f;border:0;border-radius:16px;padding:12px 30px;cursor:pointer">Play again</button>' +
      '</div></div>';
    try { window.close(); } catch (e) {} // only works if a script opened this tab
  }
});
