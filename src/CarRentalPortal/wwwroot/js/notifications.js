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
    // DOM API ile kur: title/message textContent (XSS yok), href yalnız uygulama içi göreli yol.
    list.innerHTML = '';
    items.forEach(function (n) {
      var icon = n.kind === 'request' ? 'fa-calendar-plus text-primary'
        : n.kind === 'user' ? 'fa-user-plus text-success'
        : n.kind === 'vehicle' ? 'fa-car text-warning'
        : 'fa-info-circle text-info';

      var a = document.createElement('a');
      a.className = 'dropdown-item py-2 px-2 border-bottom';
      a.href = (typeof n.url === 'string' && n.url.charAt(0) === '/' && n.url.charAt(1) !== '/') ? n.url : '#';

      var row = document.createElement('div'); row.className = 'd-flex align-items-start';
      var ic = document.createElement('i'); ic.className = 'fas ' + icon + ' fa-fw mr-2 mt-1';
      var box = document.createElement('div'); box.className = 'flex-grow-1';
      var t = document.createElement('div'); t.className = 'small font-weight-bold text-gray-800'; t.textContent = n.title || '';
      var m = document.createElement('div'); m.className = 'small text-gray-600'; m.textContent = n.message || '';
      var at = document.createElement('div'); at.className = 'text-muted'; at.style.fontSize = '.7rem'; at.textContent = n.atText || '';

      box.append(t, m, at); row.append(ic, box); a.append(row); list.append(a);
    });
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
