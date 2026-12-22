import json,sqlite3,pathlib,datetime,shutil
root=pathlib.Path(__file__).resolve().parent.parent
source=pathlib.Path(r'C:/Users/j.arouni/Downloads/daftar-man-backup-v10-2026-10-12.json')
payload=json.loads(source.read_text(encoding='utf-8-sig'))
if payload.get('schemaVersion')!=10 or not isinstance(payload.get('data'),dict):raise RuntimeError('Not a version 10 backup')
original=payload['data']
for key in ['people','projects','items','organs','specials']:
 if not isinstance(original.get(key),list):raise RuntimeError('Invalid '+key)
 for entity in original[key]:
  if not isinstance(entity,dict) or not isinstance(entity.get('id'),str):raise RuntimeError('Invalid entity in '+key)
 ids=[x['id'] for x in original[key]]
 if len(ids)!=len(set(ids)):raise RuntimeError('Duplicate IDs in '+key)
package_db=root/'artifacts/release/App_Data/daftar.db'
dbpath=package_db if package_db.exists() else root/'DaftarMan/App_Data/daftar.db'
conn=sqlite3.connect(dbpath.as_uri()+'?mode=rw',uri=True,timeout=15)
owner=conn.execute("SELECT Id FROM AspNetUsers WHERE NormalizedUserName='ADMIN'").fetchone()
if not owner:raise RuntimeError('admin not found')
if not conn.execute("SELECT 1 FROM sqlite_master WHERE name='DeskDocuments'").fetchone():raise RuntimeError('Desk schema not installed')
stamp=datetime.datetime.now().strftime('%Y%m%d-%H%M%S')
archive=dbpath.parent/'backups'/('before-v10-import-'+stamp)
archive.mkdir(parents=True)
with sqlite3.connect(archive/'daftar.db') as snapshot:conn.backup(snapshot)
shutil.copy2(source,archive/source.name)
conn.execute('BEGIN IMMEDIATE')
try:
 row=conn.execute('SELECT Json,Version FROM DeskDocuments WHERE OwnerId=?',owner).fetchone()
 values=json.loads(row[0]) if row else {}
 current=json.loads(values.get('workDeskV6','{}'))
 merged=json.loads(json.dumps(original))
 preserved=0
 for key in ['people','projects','items','organs','specials']:
  existing={x['id']:x for x in current.get(key,[]) if isinstance(x,dict) and x.get('id')}
  incoming={x['id']:x for x in merged[key]}
  for entity_id,entity in existing.items():
   if entity_id in incoming and incoming[entity_id]!=entity:preserved+=1
   incoming[entity_id]=entity
  merged[key]=list(incoming.values())
 for key in ['deleted','deletedLog']:
  combined=list(merged.get(key,[]))
  for entry in current.get(key,[]):
   if entry not in combined:combined.append(entry)
  merged[key]=combined
 if current.get('settings'):
  for key,value in current['settings'].items():
   if isinstance(value,list):
    incoming={x.get('id'):x for x in merged.setdefault('settings',{}).get(key,[]) if isinstance(x,dict)}
    for item in value:
     if isinstance(item,dict):incoming[item.get('id')]=item
    merged['settings'][key]=list(incoming.values())
   else:merged.setdefault('settings',{})[key]=value
 values['workDeskV6']=json.dumps(merged,ensure_ascii=False,separators=(',',':'))
 stored=json.dumps(values,ensure_ascii=False,separators=(',',':'))
 if len(stored.encode())>4000000:raise RuntimeError('Document exceeds size limit')
 now=datetime.datetime.now(datetime.timezone.utc).replace(tzinfo=None).isoformat()
 conn.execute('INSERT INTO DeskDocuments(OwnerId,Json,Version,UpdatedAt) VALUES(?,?,?,?) ON CONFLICT(OwnerId) DO UPDATE SET Json=excluded.Json,Version=excluded.Version,UpdatedAt=excluded.UpdatedAt',(owner[0],stored,(row[1] if row else 0)+1,now))
 conn.commit()
 restored=json.loads(json.loads(conn.execute('SELECT Json FROM DeskDocuments WHERE OwnerId=?',owner).fetchone()[0])['workDeskV6'])
 for key in ['people','projects','items','organs','specials']:
  if not {x['id'] for x in original[key]} <= {x['id'] for x in restored[key]}:raise RuntimeError('Verification failed: '+key)
 report={'source':source.name,'database':str(dbpath),'counts':{k:len(restored[k]) for k in ['people','projects','items','organs','specials']},'existing_conflicts_preserved':preserved,'attachment_references':sum(len(x.get('attachments',[])) for x in restored['items'])}
 (archive/'import-report.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
 print(json.dumps(report,ensure_ascii=True))
 print('Snapshot and source preserved at: '+ascii(str(archive)))
except:
 conn.rollback();raise
finally:conn.close()
