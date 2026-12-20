// Yönetici paneli — SignalR ile canlı bildirimler (yeni üye / kiralama talebi / araç durumu)
(function () {
  if (typeof window.signalR === 'undefined') return;

  var list = document.getElementById('notifList');
  var badge = document.getElementById('notifBadge');
  var unread = 0;

  function esc(s) {
    var d = document.createElement('div');
    d.textContent = s == null ? '' : String(s);
    return d.innerHTML;
  }

  function setUnread(n) {
    unread = n || 0;
    if (!badge) return;
    badge.textContent = unread > 99 ? '99+' : String(unread);
    badge.classList.toggle('d-none', unread === 0);
  }

  function render(items) {
    if (!list) return;
    if (!items || !items.length) {
      list.innerHTML = '<p class="text-gray-500 small mb-0 px-1">Henüz bildirim yok.</p>';
      return;
    }
    list.innerHTML = items.map(function (n) {
      var icon = n.kind === 'request' ? 'fa-calendar-plus text-primary'
        : n.kind === 'user' ? 'fa-user-plus text-success'
        : n.kind === 'vehicle' ? 'fa-car text-warning'
        : 'fa-info-circle text-info';
      var inner = '<div class="d-flex align-items-start">' +
        '<i class="fas ' + icon + ' fa-fw mr-2 mt-1"></i>' +
        '<div class="flex-grow-1">' +
        '<div class="small font-weight-bold text-gray-800">' + esc(n.title) + '</div>' +
        '<div class="small text-gray-600">' + esc(n.message) + '</div>' +
        '<div class="text-muted" style="font-size:.7rem">' + esc(n.atText || '') + '</div>' +
        '</div></div>';
      var href = n.url ? esc(n.url) : '#';
      return '<a class="dropdown-item py-2 px-2 border-bottom" href="' + href + '">' + inner + '</a>';
    }).join('');
  }

  function toast(n) {
    var area = document.getElementById('toastArea');
    if (!area) return;
    var el = document.createElement('div');
    el.className = 'alert alert-dark shadow mb-2 py-2 pr-4';
    el.innerHTML = '<strong class="small d-block">' + esc(n.title) + '</strong>' +
      '<span class="small">' + esc(n.message) + '</span>';
    area.appendChild(el);
    setTimeout(function () { el.remove(); }, 6000);
  }

  var conn = new signalR.HubConnectionBuilder()
    .withUrl('/notificationHub')
    .withAutomaticReconnect()
    .build();

  conn.on('init', function (items, count) { render(items); setUnread(count); });

  conn.on('notification', function (n) {
    setUnread(unread + 1);
    toast(n);
    conn.invoke('Recent').then(render).catch(function () {});
  });

  conn.on('read', function () { setUnread(0); });

  conn.start().catch(function (err) {
    console.warn('SignalR bağlantısı kurulamadı:', err);
  });

  var readAll = document.getElementById('notifReadAll');
  if (readAll) {
    readAll.addEventListener('click', function (ev) {
      ev.preventDefault();
      if (conn.state === signalR.HubConnectionState.Connected) conn.invoke('MarkAllRead');
      setUnread(0);
    });
  }
})();
