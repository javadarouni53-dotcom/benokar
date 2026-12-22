"""Run against the disposable database populated by smoke.ps1, never production."""
import http.cookiejar, urllib.request, urllib.parse, urllib.error, re, html, io
import openpyxl
BASE='http://localhost:5081'
def client():
    return urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
def get(c,path): return c.open(BASE+path).read()
def token(page): return html.unescape(re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"',page.decode()).group(1))
def login(name):
    c=client(); t=token(get(c,'/Account/Login'))
    c.open(BASE+'/Account/Login',urllib.parse.urlencode({'Username':name,'Password':'SmokeTest!2026','__RequestVerificationToken':t}).encode()).read()
    return c
admin=login('admin'); other=login('smoke-other')
listing=get(admin,'/Work').decode()
task=re.search(r'href="/Work/Details/(\d+)"[^>]*>Smoke private secret',listing).group(1)
boundary='----DaftarSmokeBoundary'
t=token(get(admin,'/Work/Details/'+task))
body=(f'--{boundary}\r\nContent-Disposition: form-data; name="__RequestVerificationToken"\r\n\r\n{t}\r\n'
      f'--{boundary}\r\nContent-Disposition: form-data; name="file"; filename="test.txt"\r\nContent-Type: text/plain\r\n\r\nPrivate attachment test\r\n--{boundary}--\r\n').encode()
request=urllib.request.Request(BASE+'/Work/Upload/'+task,body,headers={'Content-Type':'multipart/form-data; boundary='+boundary})
page=admin.open(request).read().decode()
url=html.unescape(re.search(r'href="([^"]*Download[^\"]+)"',page).group(1))
assert get(admin,url)==b'Private attachment test'
print('PASS: private attachment uploads and downloads with correct bytes')
try: get(other,url); raise AssertionError('private attachment leaked')
except urllib.error.HTTPError as error: assert error.code==404
print('PASS: direct private attachment URL rejected for unrelated user')
response=admin.open(BASE+'/Work/ExportXlsx')
assert response.headers['Content-Type'].startswith('application/vnd.openxmlformats-officedocument.spreadsheetml.sheet')
book=openpyxl.load_workbook(io.BytesIO(response.read())); sheet=book.active
assert sheet.sheet_view.rightToLeft
assert any(row[1]=='Smoke shared task' for row in sheet.iter_rows(min_row=2,values_only=True))
print('PASS: HTTP Excel download opens and contains authorized tasks')
response=other.open(BASE+'/Work/ExportXlsx')
book=openpyxl.load_workbook(io.BytesIO(response.read()))
assert book.active.max_row==1
print('PASS: Excel export excludes all unauthorized tasks')
