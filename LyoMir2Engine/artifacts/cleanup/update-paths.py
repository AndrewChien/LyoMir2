import os,re,json
from pathlib import Path
root=Path.cwd(); plan=json.loads((root/'artifacts/cleanup/relocation.json').read_text())
moves=plan['moves']
def mapped(p):
 for a,b in sorted(moves.items(),key=lambda x:-len(x[0])):
  if p==a or p.startswith(a+'/'): return b+p[len(a):]
 return p
changed=[]
for old in plan['files']:
 f=mapped(old); p=root/f
 if p.suffix.lower() not in {'.csproj','.sln','.md','.json','.ps1','.cs','.gitignore','.yml','.yaml'} and p.name!='.gitignore': continue
 if not p.exists(): continue
 data=p.read_bytes(); text=data.decode('latin1'); result=text
 if p.suffix=='.csproj':
  for a,b in plan['references'].get(f,[]): result=result.replace('ProjectReference Include="'+a+'"','ProjectReference Include="'+b+'"')
  result=re.sub(r'<OutputPath>[^<]+</OutputPath>',lambda m:'<OutputPath>bin\\$(Configuration)\\$(TargetFramework)\\</OutputPath>',result)
 elif p.suffix=='.sln':
  result=re.sub(r'(Project\([^\n]+? = "[^"]+", ")([^"]+\.csproj)(")',lambda m:m[1]+mapped(m[2].replace('\\','/')).replace('/','\\')+m[3],result)
 elif p.suffix in {'.md','.json','.ps1'} or p.name=='.gitignore':
  # Only repository-relative path tokens; preserve existing absolute/parent-relative paths.
  names='|'.join(re.escape(a) for a in sorted(moves,key=len,reverse=True))
  result=re.sub(r'(?<![\w./\\-])('+names+r')([/\\])',lambda m:moves[m[1]].replace('/',m[2])+m[2],result)
 if p.suffix=='.cs' and f.startswith('tests/'):
  # Source-inspection tests locate files relative to the solution root.
  result=re.sub(r'(\b(?:Read|ReadSource|ReadRepositoryFile)\(")('+'|'.join(re.escape(a) for a in moves)+r')(")',lambda m:m[1]+moves[m[2]].replace('/','", "')+m[3],result)
  result=re.sub(r'(Path.Combine\((?:FindRepositoryRoot\(\)|FindRepoRoot\(\)|repositoryRoot|repoRoot|root), ")('+'|'.join(re.escape(a) for a in moves)+r')(")',lambda m:m[1]+moves[m[2]].replace('/','", "')+m[3],result)
  # Inventory filenames and explicitly rooted repository path literals.
  result=re.sub(r'"((?:'+ '|'.join(re.escape(a) for a in moves)+r')/[^"\r\n]+)"',lambda m:'"'+mapped(m[1])+'"',result)
 if f.startswith('tests/Performance/') and p.suffix=='.ps1':
  result=result.replace('Join-Path $PSScriptRoot "../.."','Join-Path $PSScriptRoot "../../.."').replace("Join-Path $PSScriptRoot '..\\..'","Join-Path $PSScriptRoot '..\\..\\..'")
 if result!=text:
  p.write_bytes(result.encode('latin1')); changed.append(f)
(root/'artifacts/cleanup/edited-files.json').write_text(json.dumps(changed,indent=2),encoding='utf-8')
print('Updated files:',len(changed))
# Preserve bytes, BOM and newline style in all existing files.
