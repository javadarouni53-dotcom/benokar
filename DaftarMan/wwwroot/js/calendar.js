(() => {
 const dialog=document.getElementById('event-dialog'), form=document.getElementById('event-form'), deletion=document.getElementById('delete-event');
 const events=JSON.parse(document.getElementById('calendar-events').textContent);
 function allDay(){for(const key of ['StartTime','EndTime'])form.elements[key].disabled=form.elements.AllDay.checked||form.dataset.readonly==='true';}
 function open(event,date){
  form.reset();form.dataset.readonly=String(event && !event.CanEdit || false);
  for(const element of form.elements)if(element.name!=='__RequestVerificationToken')element.disabled=!!event&&!event.CanEdit;
  form.elements.Id.value=event?.Id||0;form.elements.Version.value=event?.Version||0;
  form.elements.StartDate.value=date;form.elements.EndDate.value=date;
  if(event)for(const key of ['Title','Description','Location','Color','AllDay','IsPrivate','Completed','StartDate','EndDate','StartTime','EndTime']){
   const el=form.elements[key];if(el.type==='checkbox')el.checked=event[key];else el.value=event[key];
  }
  document.getElementById('event-heading').textContent=event?'جزئیات رویداد':'رویداد جدید';
  document.getElementById('event-owner').textContent=event?'ثبت‌شده توسط '+event.Owner+(!event.CanEdit?' · فقط مشاهده':''):'';
  document.getElementById('save-event').hidden=!!event&&!event.CanEdit;
  deletion.hidden=!event||!event.CanEdit;deletion.elements.id.value=event?.Id||0;deletion.elements.version.value=event?.Version||0;
  allDay();dialog.showModal();
 }
 document.querySelectorAll('[data-new-date]').forEach(b=>b.addEventListener('click',()=>open(null,b.dataset.newDate)));
 document.querySelectorAll('[data-event-id]').forEach(b=>b.addEventListener('click',()=>open(events.find(e=>e.Id===Number(b.dataset.eventId)),'')));
 document.getElementById('close-event').addEventListener('click',()=>dialog.close());
 dialog.addEventListener('click',e=>{if(e.target===dialog){const r=dialog.getBoundingClientRect();if(e.clientX<r.left||e.clientX>r.right||e.clientY<r.top||e.clientY>r.bottom)dialog.close();}});
 form.elements.AllDay.addEventListener('change',allDay);
 form.elements.StartDate.addEventListener('change',()=>{if(!form.elements.Id.value||form.elements.Id.value==='0')form.elements.EndDate.value=form.elements.StartDate.value;});
 deletion.addEventListener('submit',e=>{if(!confirm('این رویداد حذف شود؟')){e.preventDefault();setTimeout(()=>deletion.querySelector('button').disabled=false,1);}});
 document.getElementById('calendar-print').addEventListener('click',()=>window.print());
})();
