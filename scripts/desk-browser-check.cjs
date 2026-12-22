const {chromium}=require('C:/Users/j.arouni/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/playwright');
(async()=>{
 const browser=await chromium.launch({headless:true,executablePath:'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'});
 const context=await browser.newContext({viewport:{width:1280,height:900}});const page=await context.newPage();const errors=[];page.on('pageerror',e=>errors.push(e.message));
 await page.goto('http://localhost:5084/Account/Login');await page.locator('[name=Username]').fill('admin');await page.locator('[name=Password]').fill('DeskTest!2026');await page.locator('button.primary').click();await page.waitForURL(url=>!url.pathname.includes('/Account/Login'));
 await page.goto('http://localhost:5084/Desk');await page.waitForFunction(()=>document.getElementById('desk-sync').textContent==='ذخیره شد ✓');
 for(const type of ['task','event','follow','instruction','resolution','note','special']){
  await page.locator('#addMain').click();await page.locator('#addMenu [data-new="'+type+'"]').click();await page.locator('#aTitle').fill('Desk '+type);await page.locator('#activityForm button[type=submit], #activityForm .save').last().click();await page.waitForFunction(()=>document.getElementById('desk-sync').textContent==='ذخیره شد ✓');
 }
 await page.reload();await page.waitForSelector('#dashboardView');const stored=await page.evaluate(()=>JSON.parse(deskStorage.getItem('workDeskV6')));
 if(stored.items.length!==7)throw new Error('Saved activities missing: '+stored.items.length);console.log('PASS: all seven activity types save and survive reload');
 const token=await page.evaluate(()=>deskStorage.token);const save=await context.request.post('http://localhost:5084/Desk/Save',{headers:{RequestVerificationToken:token},data:{version:0,values:{workDeskV6:'{}'}}});if(save.status()!==409)throw new Error('Stale overwrite accepted');console.log('PASS: stale document overwrite rejected');
 const upload=await context.request.post('http://localhost:5084/Desk/Upload',{headers:{RequestVerificationToken:token},multipart:{file:{name:'test.txt',mimeType:'text/plain',buffer:Buffer.from('Private desk file')}}});if(!upload.ok())throw new Error('Upload failed');const file=await upload.json();const download=await context.request.get('http://localhost:5084/Desk/File?id='+file.id);if((await download.text())!=='Private desk file')throw new Error('Download mismatch');console.log('PASS: private attachment upload and download');
 await page.screenshot({path:'artifacts/desk-preview.png',fullPage:true});
 await page.setViewportSize({width:390,height:844});await page.screenshot({path:'artifacts/desk-mobile.png',fullPage:true});
 if(errors.length)throw new Error(errors.join('\n'));console.log('PASS: no JavaScript runtime errors, desktop and mobile screenshots captured');
 const anon=await browser.newContext();const response=await anon.request.get('http://localhost:5084/Desk',{maxRedirects:0});if(response.status()!==302)throw new Error('Anonymous access permitted');console.log('PASS: anonymous desk access redirects to login');
 await browser.close();
})().catch(e=>{console.error(e);process.exit(1)});
