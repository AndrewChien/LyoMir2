import os, re, json
from pathlib import Path
root=Path.cwd()
projects=[p.name for p in root.iterdir() if p.is_dir() and (p/(p.name+'.csproj')).exists()]
moves={p:('tests/' if p.endswith('Tests') else 'src/')+p for p in projects}
moves.update({'LyoMicroServer':'src/LyoMicroServer','Performance':'tests/Performance','Doc':'docs','Architecture':'docs/Architecture'})
def mapped(p):
    p=p.replace('\\','/')
    for a,b in sorted(moves.items(),key=lambda x:-len(x[0])):
        if p==a or p.startswith(a+'/'): return b+p[len(a):]
    return p
files=[]
for base,dirs,names in os.walk(root):
    dirs[:]=[d for d in dirs if d not in {'.git','.vs','obj','bin','artifacts','.game-test','BenchmarkDotNet.Artifacts'}]
    for n in names:
        p=Path(base)/n
        files.append(p.relative_to(root).as_posix())
refs={}
for f in files:
    if not f.endswith('.csproj') or 'ReferenceOpenMir2' in f: continue
    data=(root/f).read_bytes().decode('latin1')
    pairs=[]
    for m in re.finditer(r'ProjectReference Include="([^"]+)"',data):
        old=m[1]
        target=os.path.normpath(os.path.join(os.path.dirname(f),old.replace('\\','/'))).replace('\\','/')
        new=os.path.relpath(mapped(target),os.path.dirname(mapped(f))).replace('/','\\')
        pairs.append([old,new])
    refs[mapped(f)]=pairs
(root/'artifacts/cleanup/relocation.json').write_text(json.dumps({'moves':moves,'files':files,'references':refs},indent=2),encoding='utf-8')
print(json.dumps(moves,indent=2))
