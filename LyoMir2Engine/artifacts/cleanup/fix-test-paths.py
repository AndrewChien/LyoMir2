import re,json,os
from pathlib import Path
r=Path.cwd(); moves=json.loads((r/'artifacts/cleanup/relocation.json').read_text())['moves']; names='|'.join(re.escape(a) for a in moves)
count=0
for base,dirs,files in os.walk(r/'tests'):
 dirs[:]=[x for x in dirs if x not in {'obj','bin'}]
 for f in files:
  if not f.endswith('.cs'): continue
  p=Path(base)/f; t=p.read_bytes().decode('latin1')
  n=re.sub(r'(\b(?:Read|ReadSource|ReadRepositoryFile)\(\s*")('+names+r')(")',lambda m:m[1]+moves[m[2]].replace('/','", "')+m[3],t)
  n=re.sub(r'(Path.Combine\(\s*(?:FindRepositoryRoot\(\)|FindRepoRoot\(\)|repositoryRoot|repoRoot|root),\s*")('+names+r')(")',lambda m:m[1]+moves[m[2]].replace('/','", "')+m[3],n)
  if n!=t: p.write_bytes(n.encode('latin1')); count+=1
print('Multiline path fixes:',count)
