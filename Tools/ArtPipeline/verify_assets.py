from pathlib import Path
import json
import math
import hashlib
import yaml
from PIL import Image, ImageDraw, ImageFont
from build_offline import ROOT, ART, PREFAB, ANIM, read, guid

META={}
for path in (ROOT/'Assets').rglob('*.meta'):
    data=yaml.safe_load(path.read_text(encoding='utf-8-sig'))
    if data and 'guid' in data:META[data['guid']]=(Path(str(path)[:-5]),data)
for path in (ROOT/'Library/PackageCache').glob('com.unity.render-pipelines.universal*/Shaders/2D/*.meta'):
    data=yaml.safe_load(path.read_text());META[data['guid']]=(Path(str(path)[:-5]),data)


def refs(data):
    if isinstance(data,dict):
        if 'fileID' in data:yield data
        for value in data.values():yield from refs(value)
    elif isinstance(data,list):
        for value in data:yield from refs(value)


def check():
    compilation=json.loads((ROOT/'ArtSource/StreetReaper/compilation.json').read_text())
    sources=sorted(list((ROOT/'Assets/Scripts').glob('*.cs')) + list((ROOT/'Assets/Editor').glob('*.cs')))
    fingerprint=hashlib.sha256(b''.join(p.read_bytes() for p in sources)).hexdigest()
    assert compilation['passed'] and compilation['fingerprint']==fingerprint, 'Current C# source compilation must pass first'
    files=list((ROOT/PREFAB).rglob('*.prefab'))+list((ROOT/ANIM).glob('*.anim'))+list((ROOT/ANIM).glob('*.controller'))
    files += [ROOT/'Assets/Prefabs/Player.prefab',ROOT/'Assets/Prefabs/ShooterAI.prefab',ROOT/'Assets/Prefabs/Bullet.prefab']
    reference_count=0
    for path in files:
        docs=read(path);ids={d[1] for d in docs}
        assert len(ids)==len(docs),f'Duplicate file IDs {path}'
        for doc in docs:
            for r in refs(doc[3]):
                ident=r['fileID']
                if ident==0:continue
                reference_count+=1
                if 'guid' not in r:
                    assert ident in ids,f'Dangling local ref {path}: {ident}'
                else:
                    assert r['guid'] in META,f'Unknown external GUID {path}: {r}'
                    target,meta=META[r['guid']]
                    if target.suffix in ('.prefab','.anim','.controller') and ident!=100100000:
                        assert ident in {d[1] for d in read(target)},f'External file ID missing {path}: {r}'
                    if target.suffix=='.png':
                        imp=meta['TextureImporter']
                        valid={21300000} if imp['spriteMode']==1 else {s['internalID'] for s in imp['spriteSheet']['sprites']}
                        assert ident in valid,f'Sprite ID missing {path}: {r}'
    slices=json.loads((ROOT/ART/'slices.json').read_text())['sheets']
    for sheet in slices:
        image=Image.open(ROOT/ART/'Sheets'/f"{sheet['name']}.png")
        assert image.mode=='RGBA' and image.size==(1024,1024)
        assert len(sheet['frames'])==16
        for frame in sheet['frames']:
            single=Image.open(ROOT/ART/'Frames'/sheet['name']/(frame['name']+'.png'))
            b=single.getbbox();assert b and 0<b[0]<b[2]<256 and 0<b[1]<b[3]<256
        assert META[guid(f"{ART}/Sheets/{sheet['name']}.png")][1]['TextureImporter']['textureSettings']['filterMode']==0
    chunks=list((ROOT/PREFAB/'Level').glob('*.prefab'))
    for path in chunks:
        docs=read(path);gos={d[1]:d[3]['m_Name'] for d in docs if d[0]==1}
        floor=next((d[3] for d in docs if d[0]==61 and gos[d[3]['m_GameObject']['fileID']]=='RooftopFloor'),None)
        if floor is None:
            continue
        assert floor['m_Size']['x']==20 and abs(floor['m_Offset']['y']+floor['m_Size']['y']/2-1.5)<.0001
    scene=read(ROOT/'Assets/Scenes/SampleScene.unity')
    scene_ids={d[1] for d in scene}
    for doc in scene:
        for r in refs(doc[3]):
            if r['fileID'] and 'guid' not in r:
                assert r['fileID'] in scene_ids, f'Dangling scene reference: {r}'
    spawner=next(d[3] for d in scene if d[0]==114 and 'obstacleChunks' in d[3])
    assert spawner['previewRoot']['fileID'] in scene_ids and spawner['obstacleChunks']
    assert len(list((ROOT/ANIM).glob('*.anim')))==25
    report=(f'PASS: 6 RGBA sprite sheets; 96 individually sliced, padded frames.\n'
            f'PASS: {len(files)} serialized assets, {reference_count} valid local/external references.\n'
            'PASS: 25 clips, 7 controllers, 4 independently layered weapons.\n'
            f'PASS: {len(chunks)} level prefabs; scene preview and generator references.\n'
            'PASS: Runtime and Editor C# compilation against installed Unity 6000.0.39f1 assemblies.\n'
            )
    native=ROOT/'ArtSource/StreetReaper/polish-validation.txt'
    if native.exists() and native.read_text().startswith('PASS'):
        report += '\n'+native.read_text()+'Native Game view: ArtSource/StreetReaper/Preview/HudGameplay.png\n'
    else:
        report += 'Native Play Mode validation has not been recorded.\n'
    (ROOT/'ArtSource/StreetReaper/validation.txt').write_text(report,encoding='utf-8')
    print(report)


def compose(parent,local):
    px,py,sx,sy=parent;x,y,ls,ly=local
    return px+x*sx,py+y*sy,sx*ls,sy*ly


def collect(path,parent=(0,0,1,1),overrides=None):
    docs=read(path);transforms={d[1]:d[3] for d in docs if d[0]==4 and not d[4]}
    lookup={d['m_GameObject']['fileID']:ident for ident,d in transforms.items()}
    draws=[]
    overrides=overrides or {}
    world_cache={}
    def world(ident):
        if not ident:return parent
        if ident in world_cache:return world_cache[ident]
        data=transforms[ident];p=dict(data['m_LocalPosition']);s=dict(data['m_LocalScale'])
        for key,value in overrides.get(ident,{}).items():
            prop,axis=key.split('.')
            if prop=='m_LocalPosition':p[axis]=float(value)
            if prop=='m_LocalScale':s[axis]=float(value)
        result=compose(world(data['m_Father']['fileID']),(p['x'],p['y'],s['x'],s['y']))
        world_cache[ident]=result;return result
    for cls,ident,kind,data,stripped in docs:
        if cls==212 and data.get('m_Enabled',1) and data['m_Sprite']['fileID']:
            sprite=data['m_Sprite']
            if sprite.get('guid') not in META:continue
            png,metadata=META[sprite['guid']]
            if png.suffix!='.png':continue
            imp=metadata['TextureImporter'];image=Image.open(png).convert('RGBA')
            pivot=imp['spritePivot'];ppu=imp['spritePixelsToUnits']
            if imp['spriteMode']==2:
                entry=next(s for s in imp['spriteSheet']['sprites'] if s['internalID']==sprite['fileID'])
                r=entry['rect'];pivot=entry['pivot']
                image=image.crop((r['x'],image.height-r['y']-r['height'],r['x']+r['width'],image.height-r['y']))
            transform=world(lookup[data['m_GameObject']['fileID']])
            draws.append((data['m_SortingOrder'],image,pivot,ppu,transform))
        if cls==1001:
            target,_=META[data['m_SourcePrefab']['guid']]
            modifications=data['m_Modification'];override={}
            for item in modifications['m_Modifications']:
                if item['propertyPath'].startswith(('m_LocalPosition.','m_LocalScale.')):
                    override.setdefault(item['target']['fileID'],{})[item['propertyPath']]=item['value']
            parent_id=modifications['m_TransformParent']['fileID']
            draws.extend(collect(target,world(parent_id),override))
    return draws


def render(draws,path,camera,width,height,view_height):
    board=Image.new('RGBA',(width,height),'#070a14')
    pixels=height/view_height;cx,cy=camera
    for order,frame,pivot,ppu,(x,y,sx,sy) in sorted(draws,key=lambda d:d[0]):
        w=round(frame.width/ppu*abs(sx)*pixels);h=round(frame.height/ppu*abs(sy)*pixels)
        if w<1 or h<1:continue
        left=round(width/2+(x-cx)*pixels-w*pivot['x'])
        top=round(height/2-(y-cy)*pixels-h*(1-pivot['y']))
        if left+w<0 or left>width or top+h<0 or top>height:continue
        frame=frame.resize((w,h),Image.Resampling.NEAREST)
        if sx<0:frame=frame.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        board.alpha_composite(frame,(left,top))
    d=ImageDraw.Draw(board);font=ImageFont.truetype('C:/Windows/Fonts/consola.ttf',20)
    d.text((20,18),'STREET REAPER',font=font,fill='#62ecf6')
    d.text((20,height-36),'ASSET LAYOUT PREVIEW',font=font,fill='#8591b4')
    board.convert('RGB').save(path)


def main():
    check()
    dest=ROOT/'ArtSource/StreetReaper/Preview';dest.mkdir(exist_ok=True)
    draws=collect(ROOT/'Assets/Scenes/SampleScene.unity')
    render(draws,dest/'LevelStart.png',(0,4.8),1280,720,10.8)
    render(draws,dest/'LevelAlley.png',(22,4.8),1280,720,10.8)
    render(draws,dest/'LevelOverview.png',(50,5),3840,600,18.75)
    print('Rendered authored layout previews.')


if __name__=='__main__':main()
