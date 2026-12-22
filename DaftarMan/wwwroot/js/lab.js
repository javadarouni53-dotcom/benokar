(() => {
const root=document.getElementById('lab-checklist');if(!root)return;
const key='daftarman-acceptance-lab-v1', reviewer=document.getElementById('lab-reviewer'),notes=document.getElementById('lab-notes'),status=document.getElementById('lab-save-status'),checks=[...root.querySelectorAll('[data-check]')];
try{const saved=JSON.parse(localStorage.getItem(key)||'{}');reviewer.value=saved.reviewer||'';notes.value=saved.notes||'';checks.forEach(c=>c.checked=!!saved.checks?.[c.dataset.check]);}catch{status.textContent='ذخیرهٔ محلی در این مرورگر در دسترس نیست؛ گزارش را دانلود کنید.';}
function result(){return {reviewer:reviewer.value,notes:notes.value,checks:Object.fromEntries(checks.map(c=>[c.dataset.check,c.checked])),at:new Date().toLocaleString('fa-IR',{timeZone:'Asia/Tehran'})};}
root.addEventListener('input',()=>{try{localStorage.setItem(key,JSON.stringify(result()));status.textContent='نتیجه در همین مرورگر ذخیره شد.';}catch{status.textContent='ذخیره نشد؛ از دکمهٔ دریافت گزارش استفاده کنید.';}});
document.getElementById('lab-download').onclick=()=>{const r=result();const text=['گزارش آزمایش پذیرش دفتر من — محیط محلی','بررسی‌کننده: '+(r.reviewer||'ثبت نشده'),'زمان تهران: '+r.at,'',...checks.map(c=>(c.checked?'[تأیید دستی] ':'[بررسی نشده] ')+c.parentElement.textContent.trim()),'','توضیحات:',r.notes||'—','','این گزارش ثبت ارزیابی دستی است و جای تأیید رسمی IT را نمی‌گیرد.'].join('\r\n');const url=URL.createObjectURL(new Blob(['\ufeff'+text],{type:'text/plain;charset=utf-8'}));const a=document.createElement('a');a.href=url;a.download='DaftarMan-acceptance-report.txt';a.click();setTimeout(()=>URL.revokeObjectURL(url),1000);};
document.getElementById('lab-print').onclick=()=>window.print();
document.querySelector('[data-lab-reset]').addEventListener('submit',e=>{if(!confirm('سه کار نمونه و تاریخچهٔ آن‌ها از نو ساخته شوند؟'))e.preventDefault();});
})();
