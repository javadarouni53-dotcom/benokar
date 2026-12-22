"""Run with the disposable guard instances on ports 5083 and 5084."""
import urllib.request, urllib.error, urllib.parse, http.cookiejar, re, html, sqlite3
from pathlib import Path
for port,folder in [(5083,'lab-guard-disabled'),(5084,'lab-guard-production')]:
    base=f'http://localhost:{port}'
    c=urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
    login=c.open(base+'/Account/Login').read().decode()
    token=html.unescape(re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"',login).group(1))
    for route,data in [('/Lab',None),('/Lab/Switch',{'personId':'lab-owner','__RequestVerificationToken':token}),('/Lab/Reset',{'confirmation':'reset-samples','__RequestVerificationToken':token})]:
        try:
            c.open(base+route,None if data is None else urllib.parse.urlencode(data).encode())
            raise AssertionError('Lab route was enabled')
        except urllib.error.HTTPError as e:assert e.code==404,(port,route,e.code)
        print(f'PASS: {port} {route} returns 404 with valid CSRF token')
    with sqlite3.connect(Path('artifacts')/folder/'guard.db') as db:
        assert db.execute("select count(*) from AspNetUsers where Id like 'lab-%'").fetchone()[0]==0
    print(f'PASS: {port} has no seeded lab users')
