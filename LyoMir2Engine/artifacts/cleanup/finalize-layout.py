import json,re,os
from pathlib import Path
r=Path.cwd(); plan=json.loads((r/'artifacts/cleanup/relocation.json').read_text()); edited=json.loads((r/'artifacts/cleanup/edited-files.json').read_text())
errors=[]
for f in edited:
 p=r/f
 if p.suffix=='.json':
  try: json.loads(p.read_text(encoding='utf-8-sig'))
  except Exception as e: errors.append((f,str(e)))
print('JSON errors:',errors)
# Add physical directory categories as solution folders, retaining existing GUIDs/configurations.
p=r/'LyoMir2.sln'; t=p.read_bytes().decode('latin1'); nl='\r\n' if '\r\n' in t else '\n'
src='{2ED4D8F0-69AB-4531-9F11-A82D6AB6DFB0}'; tests='{8B821AF3-FD70-4F6A-9452-5D738936E032}'
foldertype='{2150E333-8FDC-42A3-9474-1A3956D46DE8}'
blocks=''.join(f'Project("{foldertype}") = "{name}", "{name}", "{guid}"{nl}EndProject{nl}' for name,guid in [('src',src),('tests',tests)])
t=t.replace(nl+'Global'+nl,nl+blocks+'Global'+nl,1)
parents=[]
for m in re.finditer(r'Project\("[^"]+"\) = "([^"]+)", "([^"]+)", "([^"]+)"',t):
 name,path,guid=m.groups()
 if path.startswith('src\\') and not path.startswith('src\\LyoMicroServer\\'): parents.append((guid,src))
 if path.startswith('tests\\') and not path.startswith('tests\\Performance\\'): parents.append((guid,tests))
 if name=='LyoMicroServer': parents.append((guid,src))
 if name=='Performance': parents.append((guid,tests))
t=t.replace('GlobalSection(NestedProjects) = preSolution'+nl,'GlobalSection(NestedProjects) = preSolution'+nl+''.join(f'\t\t{a} = {b}{nl}' for a,b in parents))
p.write_bytes(t.encode('latin1'))
# Separate normal configuration defaults from the deployed runtime directory.
p=r/'src/AdminWeb/appsettings.json'; t=p.read_bytes().decode('latin1')
t=t.replace('"ProjectRoot": ".."','"ProjectRoot": "../.."').replace('"BuildRoot": ".."','"BuildRoot": "G:\\\\DotnetGames\\\\LyoMir2\\\\Build"').replace('"BackupRoot": "..\\\\..\\\\Build\\\\AdminBackups"','"BackupRoot": "G:\\\\DotnetGames\\\\LyoMir2\\\\Build\\\\AdminBackups"')
p.write_bytes(t.encode('latin1')); json.loads(p.read_text(encoding='utf-8-sig'))
# Test harness must use the explicitly documented runtime directory, not an H: sibling.
p=r/'game-test.config.json'; t=p.read_bytes().decode('latin1').replace('${RepoRoot}\\\\..\\\\Build','G:\\\\DotnetGames\\\\LyoMir2\\\\Build'); p.write_bytes(t.encode('latin1')); json.loads(p.read_text(encoding='utf-8-sig'))
