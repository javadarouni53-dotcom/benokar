(() => {
 const token=deskStorage.token;
 const fileCache=new Map();
 saveFile=async function(file){
  if(file.size>10000000)throw new Error('حداکثر حجم پیوست ۱۰ مگابایت است.');
  const data=new FormData();data.append('file',file);
  const response=await fetch('/Desk/Upload',{method:'POST',headers:{RequestVerificationToken:token},body:data});
  if(!response.ok||response.redirected)throw new Error('بارگذاری پیوست انجام نشد. حجم فایل یا ورود به حساب را بررسی کنید.');
  const saved=await response.json();fileCache.set(saved.id,saved);return saved.id;
 };
 getFile=async function(id){if(fileCache.has(id))return fileCache.get(id);const response=await fetch('/Desk/Files');if(!response.ok||response.redirected)throw new Error('دریافت پیوست‌ها ممکن نشد.');for(const f of await response.json())fileCache.set(f.id,f);return fileCache.get(id);};
 loadFileList=async function(ids,box){box.replaceChildren();for(const id of ids){const f=await getFile(id);if(!f){const missing=document.createElement('div');missing.className='meta';missing.textContent='پیوست قدیمی موجود نیست؛ فایل اصلی را دوباره بارگذاری کنید.';box.appendChild(missing);continue;}const row=document.createElement('div');row.className='attach';const name=document.createElement('span');name.className='attach-name';name.textContent=f.name;const a=document.createElement('a');a.className='secondary';a.textContent='دریافت';a.href='/Desk/File?id='+encodeURIComponent(id);a.target='_blank';a.rel='noopener';row.append(name,a);box.append(row);}};
 docsBtn.onclick=async()=>{docsModal.classList.add('show');docsList.textContent='در حال بارگذاری…';try{const response=await fetch('/Desk/Files');if(!response.ok||response.redirected)throw new Error();const files=await response.json();for(const f of files)fileCache.set(f.id,f);await loadFileList(files.map(f=>f.id),docsList);if(!files.length)docsList.textContent='سندی ذخیره نشده است.';}catch{docsList.textContent='دریافت اسناد انجام نشد؛ ورود و اتصال را بررسی کنید.';}};
 const submit=activityForm.onsubmit;activityForm.onsubmit=async event=>{try{await submit(event);}catch(error){alert(error.message||'ثبت فعالیت انجام نشد؛ دوباره تلاش کنید.');}};
 const originalIso=isoFromJ;isoFromJ=function(value){value=String(value||'').replace(/[۰-۹]/g,c=>String(c.charCodeAt(0)-1776)).replace(/[٠-٩]/g,c=>String(c.charCodeAt(0)-1632));const result=originalIso(value);if(!result)return '';const parts=value.split('/').map(Number),roundTrip=jFromISO(result).split('/').map(Number);return parts.every((v,i)=>v===roundTrip[i])?result:'';};
})();
