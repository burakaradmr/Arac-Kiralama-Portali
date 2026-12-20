#!/usr/bin/env python3
"""Araç Kiralama Portalı — HTTP duman testi (yalnız stdlib).

Çalışan bir sunucuya karşı temel akışları doğrular:
  anonim vitrin, kayıt, rol engeli, kiralama talebi, çakışma reddi,
  kullanıcının kendi iptali, admin girişi ve admin sayfaları.

Kullanım:
  ASPNETCORE_ENVIRONMENT=Development UseInMemory=true ASPNETCORE_URLS=http://127.0.0.1:5411 \
      dotnet run --project src/CarRentalPortal --no-launch-profile
  python3 scripts/verify-http.py http://127.0.0.1:5411

Not: Yalnız test/demo (InMemory) sunucusuna karşı kullanın; kullanıcı adları ve
şifreler her çalıştırmada rastgele üretilir.
"""
import datetime as dt
import http.cookiejar
import json
import os
import random
import re
import sys
import time
import urllib.error
import urllib.parse
import urllib.request

BASE = (sys.argv[1] if len(sys.argv) > 1 else os.environ.get("BASE_URL", "http://127.0.0.1:5411")).rstrip("/")
ADMIN_USER = os.environ.get("CRP_ADMIN_USER", "admin")
ADMIN_PASS = os.environ.get("CRP_ADMIN_PASS", "admin")

passed, failed = 0, 0


def check(name, cond, detail=""):
    global passed, failed
    if cond:
        passed += 1
        print(f"  PASS  {name}")
    else:
        failed += 1
        print(f"  FAIL  {name}  {detail}")


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None


class Client:
    def __init__(self, follow=True):
        self.jar = http.cookiejar.CookieJar()
        handlers = [urllib.request.HTTPCookieProcessor(self.jar)]
        if not follow:
            handlers.append(NoRedirect())
        self.opener = urllib.request.build_opener(*handlers)

    def req(self, method, path, data=None, headers=None, follow=True):
        url = path if path.startswith("http") else BASE + path
        body = urllib.parse.urlencode(data).encode() if data is not None else None
        h = {"User-Agent": "verify-http/1.0"}
        if data is not None:
            h["Content-Type"] = "application/x-www-form-urlencoded"
        if headers:
            h.update(headers)
        r = urllib.request.Request(url, data=body, headers=h, method=method)
        opener = self.opener
        if not follow:
            opener = urllib.request.build_opener(
                urllib.request.HTTPCookieProcessor(self.jar), NoRedirect())
        try:
            resp = opener.open(r, timeout=20)
            return resp.status, resp.geturl(), resp.read().decode("utf-8", "replace"), dict(resp.headers)
        except urllib.error.HTTPError as e:
            return e.code, url, e.read().decode("utf-8", "replace"), dict(e.headers)

    def get(self, path, **kw):
        return self.req("GET", path, **kw)

    def post(self, path, data, **kw):
        return self.req("POST", path, data=data, **kw)

    def token(self, path):
        st, _, html, _ = self.get(path)
        m = re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', html)
        return m.group(1) if m else None


def post_with_retry(c, path, data, tries=3):
    # Hız sınırı: login/register POST'ları IP başına 5/dk. Aynı dakikada art arda koşulursa
    # 429 dönmesi beklenen (ve doğru) davranıştır; betik pencereyi bekleyip tekrar dener.
    st = 0
    url = ""
    html = ""
    for _ in range(tries):
        tok_url = path
        st, url, html, _ = c.post(path, data)
        if st != 429:
            return st, url, html
        print("  (429: giriş hız sınırı — 61 sn beklenip tekrar denenecek)")
        time.sleep(61)
    return st, url, html


def register(username, password):
    c = Client()
    tok = c.token("/Account/Register")
    st, url, html = post_with_retry(c, "/Account/Register", {
        "__RequestVerificationToken": tok or "",
        "Username": username, "FullName": "Test " + username,
        "Email": f"{username}@example.test",
        "Password": password, "ConfirmPassword": password,
    })
    return c, st, url, html


def login_admin():
    c = Client()
    tok = c.token("/Account/Login")
    st, url, html = post_with_retry(c, "/Account/Login", {
        "__RequestVerificationToken": tok or "",
        "Username": ADMIN_USER, "Password": ADMIN_PASS,
    })
    return c, st, url, html


def main():
    today = dt.date.today()
    start, end = today + dt.timedelta(days=1), today + dt.timedelta(days=4)
    slug = f"{random.randint(1000, 9999)}{random.randint(100, 999)}"

    print(f"BASE = {BASE}")

    print("1) Anonim vitrin / kayıt / yetki")
    anon = Client()
    st, _, html, _ = anon.get("/")
    check("GET / açılıyor", st == 200 and len(html) > 500, f"HTTP {st}")
    st, _, html, _ = anon.get("/Catalog")
    check("GET /Catalog açılıyor", st == 200 and "/Catalog/Details/" in html, f"HTTP {st}")
    st, _, _, hdr = anon.get("/Vehicles", follow=False)
    loc = hdr.get("Location") or hdr.get("location") or ""
    check("Anonim /Vehicles -> logine yönlenir", st in (301, 302) and "/Account/Login" in loc, f"HTTP {st} {loc}")

    ids = sorted({int(x) for x in re.findall(r"/Catalog/Details/(\d+)", html)})
    vid, data = (ids[0] if ids else 1), {}
    for cand in ids:
        _, _, js, _ = anon.get(f"/Catalog/CheckAvailability?id={cand}&start={start}&end={end}")
        try:
            data = json.loads(js)
        except ValueError:
            data = {}
        if data.get("available") is True:
            vid = cand
            break
    check("Vitrin müsaitlik AJAX JSON", data.get("available") is True and float(data.get("totalPrice", 0)) > 0, str(data)[:120])

    username1 = f"t{slug}"
    password1 = f"Pw!{slug}x{random.randint(10, 99)}"
    user1, st, url, html = register(username1, password1)
    check("Kayıt olup ana sayfaya düşüyor", st == 200 and url.rstrip("/") == BASE, f"HTTP {st} {url}")
    st, _, _, hdr = user1.get("/Vehicles", follow=False)
    loc = hdr.get("Location") or hdr.get("location") or ""
    check("User /Vehicles -> AccessDenied/kayıt yok", st in (301, 302, 403) and ("AccessDenied" in loc or st == 403), f"HTTP {st} {loc}")

    print("2) Kiralama talebi + çakışma reddi")
    form_path = f"/Reservations/Create?vehicleId={vid}"
    st, _, html, _ = user1.get(form_path)
    check("Talep formu açılıyor", st == 200, f"HTTP {st}")
    tok = (re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', html) or [None, None])[1]
    payload = {
        "__RequestVerificationToken": tok or "",
        "Form.VehicleId": str(vid), "Form.StartDate": start.isoformat(), "Form.EndDate": end.isoformat(),
        "Form.Phone": "05551112233", "Form.LicenseNo": "B123456", "Form.Notes": "verify-http",
    }
    st, url, html, _ = user1.post(form_path, payload)
    check("Talep oluşturuldu -> /Reservations", st == 200 and url.endswith("/Reservations"), f"HTTP {st} {url}")
    check("Rezervasyon listede 'Rezerve'", "Rezerve" in html, "Rezerve bulunamadı")

    username2 = f"u{slug}"
    password2 = f"Pw!{slug}y{random.randint(10, 99)}"
    user2, _, _, _ = register(username2, password2)
    st, _, html, _ = user2.get(form_path)
    tok2 = (re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', html) or [None, None])[1]
    payload2 = dict(payload, __RequestVerificationToken=tok2 or "")
    st, url, html, _ = user2.post(form_path, payload2)
    check("Aynı araç+tarih ikinci talebe kapalı", st == 200 and "dolu" in html.lower(), f"HTTP {st} {url}")

    print("3) Kullanıcı kendi rezervasyonunu iptal eder")
    st, _, html1, _ = user1.get("/Reservations")
    block = re.search(r'<form[^>]*action="/Reservations/Cancel"[^>]*>[\s\S]*?</form>', html1)
    if block:
        form = block.group(0)
        rid = (re.search(r'name="id"[^>]*value="(\d+)"', form) or [None, None])[1]
        tok3 = (re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', form) or [None, None])[1]
        st, url, html, _ = user1.post("/Reservations/Cancel", {"__RequestVerificationToken": tok3 or "", "id": rid or ""})
        check("Kendi rezervasyonunu iptal etti", st == 200 and url.endswith("/Reservations"), f"HTTP {st} {url}")
    else:
        check("Kendi rezervasyonunu iptal etti", False, "Cancel formu bulunamadı")

    print("4) Admin girişi + panel sayfaları")
    admin, st, url, html = login_admin()
    check("Admin girişi -> /Dashboard", st == 200 and url.endswith("/Dashboard"), f"HTTP {st} {url}")
    for path in ("/Users", "/Rentals", "/Vehicles", "/Database"):
        st, _, html, _ = admin.get(path)
        check(f"Admin {path} açılıyor", st == 200, f"HTTP {st}")
    st, _, html, _ = admin.get("/Users")
    check("Admin /Users sayfası rol yönetimi içeriyor", 'action="/Users/ToggleRole"' in html, "rol içeriği yok")

    print(f"\nSonuç: {passed} geçti, {failed} kaldı")
    return 0 if failed == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
