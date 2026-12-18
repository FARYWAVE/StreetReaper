from pathlib import Path
import subprocess
import json
import hashlib
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[2]
TEMP = ROOT/'Temp/ScriptCompile'
TEMP.mkdir(parents=True, exist_ok=True)
sources = sorted(list((ROOT/'Assets/Scripts').glob('*.cs')) + list((ROOT/'Assets/Editor').glob('*.cs')))
fingerprint = hashlib.sha256(b''.join(p.read_bytes() for p in sources)).hexdigest()
record = {'fingerprint':fingerprint, 'passed':False, 'assemblies':{}}
record_path = ROOT/'ArtSource/StreetReaper/compilation.json'
record_path.write_text(json.dumps(record, indent=2))
ns = {'m': 'http://schemas.microsoft.com/developer/msbuild/2003'}
tree = ET.parse(ROOT/'Assembly-CSharp.csproj')
refs = [Path(x.text) for x in tree.findall('.//m:Reference/m:HintPath', ns)]
refs = [x for x in refs if x.exists() and x.name != 'Assembly-CSharp.dll']
unity = Path('C:/Program Files/Unity/Hub/Editor/6000.0.39f1/Editor/Data')
compiler = unity/'DotNetSdkRoslyn/csc.dll'
if not compiler.exists():
    compiler = Path('C:/Program Files/dotnet/sdk/9.0.315/Roslyn/bincore/csc.dll')
for name, sources, extra in [
    ('GameRuntime', list((ROOT/'Assets/Scripts').glob('*.cs')), []),
    ('GameEditor', list((ROOT/'Assets/Editor').glob('*.cs')), [TEMP/'GameRuntime.dll'])
]:
    rsp = TEMP/(name+'.rsp')
    lines = ['/nologo', '/target:library', '/langversion:9', '/nostdlib+', '/nowarn:0649,0169', f'/out:"{TEMP/name}.dll"']
    lines += [f'/reference:"{p}"' for p in refs+extra]
    lines += [f'"{p}"' for p in sources]
    rsp.write_text('\n'.join(lines), encoding='utf-8')
    result = subprocess.run(['dotnet', str(compiler), '@'+str(rsp)], cwd=ROOT, capture_output=True, text=True)
    print(name, 'PASS' if result.returncode == 0 else 'FAIL')
    print(result.stdout, result.stderr)
    record['assemblies'][name] = result.returncode == 0
    record_path.write_text(json.dumps(record, indent=2))
    if result.returncode:
        raise SystemExit(result.returncode)
record['passed'] = True
record_path.write_text(json.dumps(record, indent=2))
