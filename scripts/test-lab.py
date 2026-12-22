"""Integration tests for the dedicated local acceptance lab at localhost:5082.
Resets only the three generated sample activities before and after the checks.
"""
import http.cookiejar, urllib.request, urllib.error, urllib.parse, re, html, json
BASE='http://localhost:5082'
c=urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
passed=0
def get(path): return c.open(BASE+path).read().decode()
def token(page): return html.unescape(re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"',page).group(1))
def post(path,data,page='/Lab'):
    data={**data,'__RequestVerificationToken':token(get(page))}
    return c.open(BASE+path,urllib.parse.urlencode(data).encode()).read().decode()
def switch(who): return post('/Lab/Switch',{'personId':'lab-'+who})
def state(): return json.loads(get('/Activities/State'))
def check(value,name):
    global passed
    assert value,name
    passed+=1;print('PASS:',name)
def expect(code,path,data=None,csrf=True):
    headers={}
    if data is not None:
        if csrf:data['__RequestVerificationToken']=token(get('/Lab'))
        data=urllib.parse.urlencode(data).encode()
    try:c.open(urllib.request.Request(BASE+path,data,headers));raise AssertionError('Expected '+str(code))
    except urllib.error.HTTPError as e:check(e.code==code,path+' rejects with '+str(code))
def reset():post('/Lab/Reset',{'confirmation':'reset-samples'})
reset()
page=get('/Lab');check('lab.owner' not in page and 'lab-person' not in page,'landing page loads without password and offers direct role buttons')
expect(400,'/Lab/Switch',{'personId':'lab-owner'},False)
expect(400,'/Lab/Switch',{'personId':'admin'})
switch('owner');s=state();samples={x['sourceKey']:x['id'] for x in s['items'] if x['sourceKey'].startswith('lab:')};chain=samples['lab:chain'];private=samples['lab:private']
check(s['uid']=='lab-owner' and s['admin'],'switch signs in real admin role')
check(any(x.name=='DaftarMan.AcceptanceLab' for x in c.handlers[0].cookiejar) if hasattr(c.handlers[0],'cookiejar') else 'مدیر اصلی' in html.unescape(get('/Lab')),'active role is shown')
switch('other');s=state();check(s['uid']=='lab-other' and not s['admin'],'switch drops admin privileges')
check(all(x['id'] not in [chain,private] for x in s['items']),'second employee cannot see chain or private sample')
expect(404,f'/Work/Details/{private}')
switch('manager');s=state();check(any(x['id']==chain for x in s['items']),'manager sees assigned sample')
check(all(x['id']!=private for x in s['items']),'manager cannot see owner private sample')
def act(who,action,note='',target=''):
    switch(who);s=state();w=next(x for x in s['items'] if x['id']==chain)
    post(f'/Work/Act/{chain}',{'version':w['version'],'operation':action,'note':note,'target':target,'quality':5},f'/Work/Details/{chain}')
act('manager','delegate','بررسی کنید','lab-expert');act('expert','submit','نتیجهٔ اولیه')
act('manager','return','نیاز به اصلاح دارد');act('expert','submit','نتیجه اصلاح شد')
act('manager','approve','تأیید مدیر');act('owner','approve','تأیید نهایی')
s=state();work=next(x for x in s['items'] if x['id']==chain)
check(work['workflowStatus']==3 and work['quality']==5,'full workflow with correction and final score completes')
page=html.unescape(get('/Lab'));check(page.count('✓ انجام‌شده')==6,'guide shows six actual completed steps')
# Create one independent lab activity and verify reset preserves it.
request=urllib.request.Request(BASE+'/Activities/Save',json.dumps({'title':'Lab test preserve custom activity','type':'task','date':s['today'],'status':'active','priority':'normal','isPrivate':True}).encode(),{'Content-Type':'application/json','RequestVerificationToken':token(get('/Activities'))})
c.open(request).read();custom=next(x['id'] for x in state()['items'] if x['title']=='Lab test preserve custom activity')
reset();s=state();check(any(x['id']==custom for x in s['items']),'reset preserves independent lab activity')
check(not any(x['id']==chain for x in s['items']),'reset replaces old sample')
page=html.unescape(get('/Lab'));check(page.count('✓ انجام‌شده')==0,'reset restores uncompleted scenario')
# Remove our own custom test activity using the normal recoverable trash operation.
w=next(x for x in s['items'] if x['id']==custom)
r=urllib.request.Request(BASE+'/Activities/Trash',json.dumps({'id':custom,'version':w['version']}).encode(),{'Content-Type':'application/json','RequestVerificationToken':token(get('/Activities'))});c.open(r).read()
print(f'{passed} lab integration checks passed.')
