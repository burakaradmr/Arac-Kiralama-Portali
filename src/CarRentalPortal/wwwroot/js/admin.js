// Arac Kiralama - panel yardimcilari (AJAX + dogrulama)
(function () {
  function token() {
    var el = document.querySelector('input[name="__RequestVerificationToken"]');
    return el ? el.value : '';
  }

  // AJAX: arac durumunu degistir (sayfa yenilenmez)
  window.toggleVehicleStatus = async function (el, id) {
    el.disabled = true;
    try {
      const res = await fetch('/Vehicles/ToggleStatus/' + id, {
        method: 'POST',
        headers: { 'RequestVerificationToken': token(), 'X-Requested-With': 'XMLHttpRequest' }
      });
      const data = await res.json();
      if (!data.ok) {
        // Sunucu reddettiyse (or. kirada olan arac) anahtarın görünümünü eski haline döndür.
        el.checked = !el.checked;
        alert(data.message || 'Islem basarisiz');
        el.disabled = false;
        return;
      }
      const cell = document.getElementById('status-' + id);
      if (cell) {
        cell.textContent = data.statusText;
        cell.className = 'badge ' + (data.status === 0 ? 'badge-success' : data.status === 1 ? 'badge-warning' : 'badge-danger');
      }
      const sw = document.getElementById('switch-' + id);
      if (sw) sw.checked = data.status === 0;
    } catch (e) {
      el.checked = !el.checked;
      alert('Sunucuya ulasilamadi: ' + e.message);
    } finally {
      el.disabled = false;
    }
  };

  // AJAX: secilen arac + tarih araligi icin musaitlik ve fiyat
  window.checkRentalAvailability = async function () {
    const v = document.getElementById('VehicleId');
    const s = document.getElementById('StartDate');
    const e = document.getElementById('EndDate');
    const box = document.getElementById('availabilityBox');
    if (!v || !s || !e || !box) return;
    if (!v.value || !s.value || !e.value) { box.className = 'alert alert-secondary py-2'; box.textContent = 'Araç ve tarihleri seçin.'; return; }

    const rid = document.getElementById('RentalId');
    const url = '/Rentals/CheckAvailability?vehicleId=' + v.value + '&start=' + s.value + '&end=' + e.value +
                (rid && rid.value ? '&rentalId=' + rid.value : '');
    const res = await fetch(url, { headers: { 'X-Requested-With': 'XMLHttpRequest' } });
    const d = await res.json();
    const total = document.getElementById('totalPrice');
    if (total) total.value = d.totalPrice ? d.totalPrice.toFixed(2) : '';
    box.className = 'alert py-2 ' + (d.available ? 'alert-success' : 'alert-warning');
    box.textContent = d.message + (d.available && d.days ? ' (' + d.days + ' gün)' : '');
  };

  // silme onayi
  document.addEventListener('submit', function (ev) {
    const f = ev.target;
    if (f.matches('[data-confirm]')) {
      if (!confirm(f.getAttribute('data-confirm'))) ev.preventDefault();
    }
  });

  document.addEventListener('DOMContentLoaded', function () {
    ['VehicleId', 'StartDate', 'EndDate'].forEach(function (id) {
      const el = document.getElementById(id);
      if (el) { el.addEventListener('change', checkRentalAvailability); }
    });
    if (document.getElementById('availabilityBox')) checkRentalAvailability();
  });
})();
