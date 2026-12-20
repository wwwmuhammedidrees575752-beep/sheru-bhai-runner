// Live relative times, "new stories" banner, and client-side search. No tracking.
(function () {
  var base = document.body.getAttribute('data-base') || '/';
  var build = document.body.getAttribute('data-build');

  function ago(iso) {
    var m = Math.max(0, Math.round((Date.now() - new Date(iso)) / 60000));
    if (m < 1) return 'just now';
    if (m < 60) return m + ' min ago';
    var h = Math.round(m / 60);
    if (h < 24) return h + 'h ago';
    return Math.round(h / 24) + 'd ago';
  }
  function tick() {
    var ts = document.querySelectorAll('time[datetime]:not([data-abs])');
    for (var i = 0; i < ts.length; i++) ts[i].textContent = ago(ts[i].getAttribute('datetime'));
  }
  tick();
  setInterval(tick, 60000);

  // Poll for a newer build and offer a refresh (the site rebuilds itself every hour).
  function check() {
    if (document.hidden) return;
    fetch(base + 'api/meta.json?t=' + Date.now(), { cache: 'no-store' })
      .then(function (r) { return r.ok ? r.json() : null; })
      .then(function (m) { if (m && build && m.generated !== build) document.getElementById('fresh').hidden = false; })
      .catch(function () {});
  }
  setInterval(check, 5 * 60000);
  document.addEventListener('visibilitychange', check);

  // Search page
  var q = document.getElementById('q');
  if (!q) return;
  var results = document.getElementById('results');
  var none = document.getElementById('noresults');
  var data = null;
  function esc(s) { return String(s || '').replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; }); }
  function render() {
    var term = q.value.trim().toLowerCase();
    if (history.replaceState) history.replaceState(null, '', term ? '?q=' + encodeURIComponent(q.value.trim()) : location.pathname);
    if (!data || term.length < 2) { results.innerHTML = ''; none.hidden = true; return; }
    var words = term.split(/\s+/);
    var hits = data.filter(function (s) {
      var t = (s.title + ' ' + s.excerpt + ' ' + s.source).toLowerCase();
      return words.every(function (w) { return t.indexOf(w) !== -1; });
    }).sort(function (a, b) { return new Date(b.published) - new Date(a.published); }).slice(0, 60);
    none.hidden = hits.length > 0;
    results.innerHTML = hits.map(function (s) {
      return '<article class="card"><div class="body"><div class="meta"><span class="src">' + esc(s.source) + '</span><time datetime="' + esc(s.published) + '">' + ago(s.published) + '</time></div><h3><a href="' + esc(s.link) + '" target="_blank" rel="noopener">' + esc(s.title) + '</a></h3>' + (s.excerpt ? '<p>' + esc(s.excerpt) + '</p>' : '') + '</div></article>';
    }).join('');
  }
  fetch(base + 'api/stories.json').then(function (r) { return r.json(); }).then(function (d) { data = d.stories; render(); });
  var params = new URLSearchParams(location.search);
  if (params.get('q')) q.value = params.get('q');
  q.addEventListener('input', render);
})();
