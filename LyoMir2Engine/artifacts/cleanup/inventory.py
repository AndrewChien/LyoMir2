import os,json,csv,hashlib,collections
from pathlib import Path
r=Path.cwd(); rows=[]
for base,dirs,files in os.walk(r/'tests'):
 dirs[:]=[d for d in dirs if d not in {'bin','obj','.vs','TestResults'}]
 for f in files:
  p=Path(base)/f
  rows.append(['A',p.relative_to(r).as_posix(),'file',p.stat().st_size,hashlib.sha256(p.read_bytes()).hexdigest(),'独立测试、黄金向量、性能工具及报告；删除时同步移除解决方案项目引用'])
for base,dirs,files in os.walk(r/'src'):
 dirs[:]=[d for d in dirs if d not in {'bin','obj','.vs'}]
 for f in files:
  if f.endswith('ValidationScenarios.cs') or f in {'DatabaseConfigSelfTest.cs','SmokeTest.cs','CSharpSmokeNpc.cs','CSharpSmokeShop.cs'}:
   p=Path(base)/f
   rows.append(['B',p.relative_to(r).as_posix(),'file',p.stat().st_size,hashlib.sha256(p.read_bytes()).hexdigest(),'嵌入式测试候选；先清理 Program/DBMigrator 验证分支、脚本注册及引用，再删除'])
for name in ['game-test.config.json','.game-test','.vs','BenchmarkDotNet.Artifacts','artifacts','src/LyoMicroServer/LyoMicroServer/.vs']:
 p=r/name
 if p.exists(): rows.append(['C',name,'directory' if p.is_dir() else 'file','','','本地验证配置、缓存或生成产物；artifacts 包含本次证据及可能的发布包'])
with (r/'docs/maintenance/deletion-candidates.csv').open('w',encoding='utf-8-sig',newline='') as f:
 w=csv.writer(f); w.writerow(['Group','Path','Type','Bytes','SHA256','ReviewNote']); w.writerows(sorted(rows))
counts=collections.Counter(x[0] for x in rows); print(dict(counts))
(r/'artifacts/cleanup/candidate-counts.json').write_text(json.dumps(counts))
print('B files:'); print('\n'.join(x[1] for x in rows if x[0]=='B'))
