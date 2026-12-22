const deskStorage = (() => {
 const boot=JSON.parse(document.getElementById('desk-bootstrap').textContent);
 let values={...boot.values},version=boot.version,changed=false,inflight=false,blocked=false,timer;
 const status=document.getElementById('desk-sync');
 function message(text,error=false){status.textContent=text;status.style.color=error?'#ffd3a0':'white';}
 function rescue(){const state=JSON.parse(values.workDeskV6||'{}');const data={schemaVersion:10,app:'دفتر من',exportedAt:new Date().toISOString(),data:state};const url=URL.createObjectURL(new Blob([JSON.stringify(data,null,2)],{type:'application/json'}));const a=document.createElement('a');a.href=url;a.download='daftar-rescue-'+Date.now()+'.json';a.click();setTimeout(()=>URL.revokeObjectURL(url),1000);}
 async function flush(){
  if(inflight||blocked||!changed)return;
  inflight=true;changed=false;message('در حال ذخیره…');
  try{
   const response=await fetch('/Desk/Save',{method:'POST',headers:{'Content-Type':'application/json','RequestVerificationToken':boot.token},body:JSON.stringify({version,values:{...values}})});
   if(response.redirected||response.status===401||response.status===403){blocked=true;throw new Error('نشست ورود پایان یافته؛ نسخهٔ نجات بگیرید و دوباره وارد شوید.');}
   if(!response.ok){if(response.status===409)blocked=true;throw new Error(await response.text());}
   version=(await response.json()).version;message(changed?'تغییرات جدید در انتظار ذخیره':'ذخیره شد ✓');
  }catch(error){changed=true;message('ذخیره نشد: '+error.message,true);}
  finally{inflight=false;if(changed&&!blocked&&status.textContent==='تغییرات جدید در انتظار ذخیره')queue();}
 }
 function queue(){clearTimeout(timer);timer=setTimeout(flush,250);}
 window.addEventListener('beforeunload',event=>{if(changed||inflight){event.preventDefault();event.returnValue='';}});
 document.getElementById('desk-retry').addEventListener('click',()=>{if(blocked){alert('نسخهٔ نجات بگیرید، صفحه را تازه کنید و اطلاعات را بررسی کنید.');return;}flush();});
 document.getElementById('desk-rescue').addEventListener('click',rescue);
 message('دفتر شما آماده است');
 return {getItem:key=>Object.hasOwn(values,key)?values[key]:null,setItem(key,value){value=String(value);if(values[key]===value)return;values[key]=value;changed=true;message('در انتظار ذخیره…');queue();},removeItem(key){if(!Object.hasOwn(values,key))return;delete values[key];changed=true;queue();},token:boot.token,flush};
})();
