// Genel (müşteri) arayüz: silme onayı + AJAX müsaitlik/tutar kontrolü
(function () {
  document.addEventListener('submit', function (ev) {
    var f = ev.target;
    if (f.matches && f.matches('[data-confirm]')) {
      if (!confirm(f.getAttribute('data-confirm'))) ev.preventDefault();
    }
  });

  var form = document.getElementById('rentalForm');
  if (!form) return;

  var vehicleId = form.getAttribute('data-vehicle-id');
  var s = document.getElementById('StartDate');
  var e = document.getElementById('EndDate');
  var box = document.getElementById('availabilityBox');
  var total = document.getElementById('totalPrice');
  if (!vehicleId || !s || !e || !box) return;

  var today = new Date().toISOString().slice(0, 10);
  s.setAttribute('min', today);
  e.setAttribute('min', today);

  function money(n) {
    return new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY', maximumFractionDigits: 2 }).format(n || 0);
  }
  function msg(text, cls) {
    box.className = 'alert py-2 small ' + cls;
    box.textContent = text;
  }

  function setAvailability(avail) {
    var submit = form.querySelector('button[type=submit]');
    if (submit) submit.disabled = !avail;
    var book = document.getElementById('ctaBook');
    var no = document.getElementById('ctaUnavailable');
    if (book && no) {
      book.classList.toggle('d-none', !avail);
      no.classList.toggle('d-none', avail);
    }
  }

  var seq = 0;
  async function check() {
    if (!s.value || !e.value) { msg('Tarih seçin; müsaitlik kontrol edilsin.', 'alert-secondary'); return; }
    var mine = ++seq;
    try {
      var res = await fetch('/Catalog/CheckAvailability?id=' + encodeURIComponent(vehicleId) +
        '&start=' + encodeURIComponent(s.value) + '&end=' + encodeURIComponent(e.value),
        { headers: { 'X-Requested-With': 'XMLHttpRequest' } });
      var d = await res.json();
      if (mine !== seq) return;
      if (d.available) msg(d.message + (d.days ? ' (' + d.days + ' gün)' : ''), 'alert-success');
      else msg(d.message, 'alert-warning');
      if (total) total.textContent = d.totalPrice ? money(d.totalPrice) : '—';
      setAvailability(d.available);
    } catch (err) {
      if (mine !== seq) return;
      msg('Sunucuya ulaşılamadı; tekrar deneyin.', 'alert-danger');
    }
  }

  s.addEventListener('change', check);
  e.addEventListener('change', function () {
    if (e.value && s.value && e.value <= s.value) {
      var d = new Date(s.value + 'T00:00:00');
      d.setDate(d.getDate() + 1);
      e.value = d.toISOString().slice(0, 10);
    }
    check();
  });

  check();
})();
