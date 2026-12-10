import json,re,os,xml.etree.ElementTree as E
from pathlib import Path
r=Path.cwd(); plan=json.loads((r/'artifacts/cleanup/relocation.json').read_text()); moves=plan['moves']
def mapped(p):
 for a,b in sorted(moves.items(),key=lambda x:-len(x[0])):
  if p==a or p.startswith(a+'/'): return b+p[len(a):]
 return p
missing=[p for p in plan['files'] if not (r/mapped(p)).exists()]
refs=[]
for f in plan['references']:
 p=r/f
 for e in E.parse(p).iter('ProjectReference'):
  target=p.parent/e.attrib['Include'].replace('\\','/')
  if not target.exists(): refs.append(str(target))
print('Missing original files:',missing)
print('Missing project references:',refs)
assert not missing and not refs
p=r/'docs/operations/start-stop.md'; b=p.read_bytes(); p.write_bytes(b.replace('確認'.encode(),'确认'.encode()))
print('Original files accounted for:',len(plan['files']))
