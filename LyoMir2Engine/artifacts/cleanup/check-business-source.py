import json,subprocess
from pathlib import Path
r=Path.cwd(); plan=json.loads((r/'artifacts/cleanup/relocation.json').read_text()); moves=plan['moves']; pairs=[]
for old in plan['files']:
 if not old.endswith('.cs') or old.startswith(('Performance/','Robot.Core.Tests/','GameSvr.ScriptCompatibilityTests/','GameSvr.Simulation.Tests/')): continue
 new=old
 for a,b in moves.items():
  if old.startswith(a+'/'): new=b+old[len(a):]; break
 pairs.append((old,new))
p=subprocess.Popen(['git','cat-file','--batch'],stdin=subprocess.PIPE,stdout=subprocess.PIPE)
changes=[]
for old,new in pairs:
 p.stdin.write(('HEAD:'+old+'\n').encode()); p.stdin.flush()
 header=p.stdout.readline().decode().strip().split()
 if header[-1]=='missing': continue
 size=int(header[-1]); original=p.stdout.read(size); p.stdout.read(1)
 if original.replace(b'\r\n',b'\n')!=(r/new).read_bytes().replace(b'\r\n',b'\n'): changes.append(new)
p.stdin.close(); p.wait()
print('Production C# content changes (ignoring checkout line endings):',len(changes))
print(changes[:20])
