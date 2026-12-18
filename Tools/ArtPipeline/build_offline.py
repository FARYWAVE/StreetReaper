from pathlib import Path
from copy import deepcopy as copy
import hashlib
import json
import math
import re
import yaml
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
ART = 'Assets/Art/Sprites'
ANIM = 'Assets/Animations/Game'
PREFAB = 'Assets/Prefabs/Gameplay'
BACKUP = ROOT/'ArtSource/StreetReaper/OriginalAssets'


class Dumper(yaml.SafeDumper):
    def ignore_aliases(self, data): return True


def dict_repr(dumper, data):
    flow = bool(data) and (set(data) <= {'x','y','z','w'} or set(data) <= {'r','g','b','a'} or 'fileID' in data)
    return dumper.represent_mapping('tag:yaml.org,2002:map', data, flow_style=flow)


Dumper.add_representer(dict, dict_repr)
Dumper.add_representer(type(None), lambda d, _: d.represent_scalar('tag:yaml.org,2002:null', ''))


def dump(data): return yaml.dump(data, Dumper=Dumper, sort_keys=False, allow_unicode=True, width=180)
def uid(text): return int(hashlib.sha256(text.encode()).hexdigest()[:15], 16)+100000
def guid(path):
    meta = ROOT/(str(path)+'.meta')
    if meta.exists(): return yaml.safe_load(meta.read_text(encoding='utf-8-sig'))['guid']
    return hashlib.md5(('StreetReaper/Game/'+str(path)).encode()).hexdigest()
def ref(file_id=0, path=None, kind=3):
    return {'fileID':file_id, **({'guid':guid(path), 'type':kind} if path else {})}
def vec(x=0,y=0,z=None): return {'x':x, 'y':y, **({'z':z} if z is not None else {})}
def quat(): return {'x':0,'y':0,'z':0,'w':1}


def meta(path, importer=None, main=None):
    target = ROOT/(str(path)+'.meta')
    if target.exists(): return
    target.parent.mkdir(parents=True, exist_ok=True)
    data = {'fileFormatVersion':2,'guid':guid(path)}
    if importer:
        data[importer] = {'externalObjects':{}, **({'mainObjectFileID':main} if main else {}),
                          'userData':'','assetBundleName':'','assetBundleVariant':''}
    target.write_text(dump(data), encoding='utf-8')


def read(path):
    text = Path(path).read_text(encoding='utf-8-sig')
    starts = list(re.finditer(r'^--- !u!(\d+) &(-?\d+)( stripped)?\s*$', text, re.M))
    docs=[]
    for index,m in enumerate(starts):
        value = yaml.safe_load(text[m.end():starts[index+1].start() if index+1<len(starts) else len(text)])
        key = next(iter(value))
        docs.append([int(m[1]),int(m[2]),key,value[key],bool(m[3])])
    return docs


def write(path, docs):
    target = ROOT/path
    target.parent.mkdir(parents=True, exist_ok=True)
    text = '%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'
    for cls,ident,key,data,stripped in docs:
        text += f'--- !u!{cls} &{ident}'+(' stripped' if stripped else '')+'\n'+dump({key:data})
    target.write_text(text,encoding='utf-8')
    if path.endswith('.prefab'): meta(path,'PrefabImporter')
    elif path.endswith('.anim'): meta(path,'NativeFormatImporter',7400000)
    elif path.endswith('.controller'): meta(path,'NativeFormatImporter',9100000)
    elif path.endswith('.mat'): meta(path,'NativeFormatImporter',2100000)


def obj(doc): return doc[3]
def common(): return {'m_ObjectHideFlags':0,'m_CorrespondingSourceObject':ref(),'m_PrefabInstance':ref(),'m_PrefabAsset':ref()}
def get(docs, cls): return next(doc for doc in docs if doc[0]==cls)


original_player=read(BACKUP/'Assets/Prefabs/Player.prefab')
original_enemy=read(BACKUP/'Assets/Prefabs/ShooterAI.prefab')
controller_template=read(ROOT/'Assets/Animations/PlayerAnimations.controller')
sprite_template=copy(obj(get(original_enemy,212)))
animator_template=copy(obj(get(original_player,95)))
collider_template=copy(obj(get(original_enemy,61)))
manifest=json.loads((ROOT/ART/'slices.json').read_text())['sheets']
sheet_map={s['name']:s for s in manifest}
sprites={}
clips={}
prefab_roots={}


def import_textures():
    template=yaml.safe_load((ROOT/'Assets/Sprites/male_hero_template-idle.png.meta').read_text())
    for sheet in manifest:
        name=sheet['name']; path=f'{ART}/Sheets/{name}.png'
        data=copy(template); data['guid']=guid(path)
        imp=data['TextureImporter']; imp['internalIDToNameTable']=[]
        imp['spriteMode']=2; imp['spriteMeshType']=0; imp['alignment']=9
        imp['spritePixelsToUnits']=192 if name=='Weapons' else 96
        imp['spritePivot']=vec(*sheet['pivot']); imp['spriteGenerateFallbackPhysicsShape']=0
        imp['textureSettings']['filterMode']=0; imp['mipmaps']['enableMipMap']=0
        imp['platformSettings']=imp['platformSettings'][:1]
        imp['platformSettings'][0]['textureCompression']=0
        imported=[]
        for frame in sheet['frames']:
            ident=uid(name+'/'+frame['name'])
            imp['internalIDToNameTable'].append({'first':{213:ident},'second':frame['name']})
            rect={'serializedVersion':2,**{k:frame[k] for k in ('x','y','width','height')}}
            imported.append({'serializedVersion':2,'name':frame['name'],'rect':rect,'alignment':9,
                             'pivot':vec(*sheet['pivot']),'border':{'x':0,'y':0,'z':0,'w':0},'customData':'',
                             'outline':[],'physicsShape':[],'tessellationDetail':0,'bones':[],
                             'spriteID':hashlib.md5((name+'/'+frame['name']).encode()).hexdigest(),
                             'internalID':ident,'vertices':[],'indices':'','edges':[],'weights':[]})
        imp['spriteSheet']['sprites']=imported
        imp['spriteSheet']['spriteID']=guid(path+'/sprites')
        imp['spriteSheet']['nameFileIdTable']={f['name']:f['internalID'] for f in imported}
        (ROOT/(path+'.meta')).write_text(dump(data),encoding='utf-8')
        sprites[name]=[ref(f['internalID'],path) for f in imported]
        for frame in sheet['frames']:
            single=f"{ART}/Frames/{name}/{frame['name']}.png"
            single_data=copy(data); single_data['guid']=guid(single)
            single_imp=single_data['TextureImporter']; single_imp['spriteMode']=1
            single_imp['internalIDToNameTable']=[]
            single_imp['spriteSheet']['sprites']=[];single_imp['spriteSheet']['nameFileIdTable']={}
            single_imp['spriteSheet']['spriteID']=guid(single+'/sprite')
            (ROOT/(single+'.meta')).write_text(dump(single_data),encoding='utf-8')


def animation(name, frames, fps, loop):
    data=copy(obj(get(read(ROOT/'Assets/Animations/IdleAnimation.anim'),74)))
    data['m_Name']=name; data['m_SampleRate']=fps
    keys=[{'time':i/fps,'value':f} for i,f in enumerate(frames)]
    keys.append({'time':len(frames)/fps,'value':frames[0] if loop else frames[-1]})
    data['m_PPtrCurves'][0]['curve']=keys
    data['m_ClipBindingConstant']['pptrCurveMapping']=[key['value'] for key in keys]
    data['m_AnimationClipSettings']['m_StopTime']=len(frames)/fps
    data['m_AnimationClipSettings']['m_LoopTime']=int(loop)
    path=f'{ANIM}/{name}.anim';write(path,[[74,7400000,'AnimationClip',data,False]])
    clips[name]=ref(7400000,path,2)


def controller(name, states, player=False, enemy=False):
    path=f'{ANIM}/{name}.controller'
    ctl=copy(obj(get(controller_template,91)))
    machine=copy(obj(get(controller_template,1107)))
    ctl['m_Name']=name; ctl['m_AnimatorParameters']=[]
    params=([('IsMoving',4),('IsJumping',4),('IsSliding',4)] if player else
            [('IsMoving',4),('Hit',9),('IsDead',4)] if enemy else [])
    for param,typ in params:
        ctl['m_AnimatorParameters'].append({'m_Name':param,'m_Type':typ,'m_DefaultFloat':0,'m_DefaultInt':0,'m_DefaultBool':0,'m_Controller':ref(9100000)})
    machine_id=uid(name+'/machine');ctl['m_AnimatorLayers'][0]['m_StateMachine']=ref(machine_id)
    ctl['m_AnimatorLayers'][0]['m_DefaultWeight']=1
    machine['m_ChildStates']=[];machine['m_AnyStateTransitions']=[];machine['m_EntryTransitions']=[]
    machine['m_StateMachineTransitions']={};machine['m_StateMachineBehaviours']=[]
    docs=[[91,9100000,'AnimatorController',ctl,False],[1107,machine_id,'AnimatorStateMachine',machine,False]]
    stateids={state:uid(name+'/'+state) for state in states}
    statedata={}
    for index,(state,clip) in enumerate(states.items()):
        sd=copy(obj(get(controller_template,1102)))
        sd.update(m_Name=state,m_Speed=1,m_Transitions=[],m_Motion=clips[clip],m_WriteDefaultValues=0)
        statedata[state]=sd
        docs.append([1102,stateids[state],'AnimatorState',sd,False])
        machine['m_ChildStates'].append({'serializedVersion':1,'m_State':ref(stateids[state]),'m_Position':vec(250+(index%2)*250,100+(index//2)*150,0)})
    machine['m_DefaultState']=ref(next(iter(stateids.values())))
    serial=[0]
    def transition(target,conditions,source=None,exit_time=False):
        serial[0]+=1;ident=uid(name+'/transition/'+str(serial[0]))
        td=copy(obj(get(controller_template,1101)))
        td.update(m_Conditions=[{'m_ConditionMode':1 if value else 2,'m_ConditionEvent':param,'m_EventTreshold':0} for param,value in conditions],
                  m_DstState=ref(stateids[target]),m_TransitionDuration=0,m_HasExitTime=int(exit_time),m_ExitTime=1 if exit_time else 0,m_CanTransitionToSelf=0)
        docs.append([1101,ident,'AnimatorStateTransition',td,False])
        (machine['m_AnyStateTransitions'] if source is None else statedata[source]['m_Transitions']).append(ref(ident))
    if player:
        transition('Slide',[('IsSliding',True)])
        transition('Jump',[('IsJumping',True),('IsSliding',False)])
        transition('Run',[('IsMoving',True),('IsJumping',False),('IsSliding',False)])
        transition('Idle',[('IsMoving',False),('IsJumping',False),('IsSliding',False)])
    if enemy:
        transition('Death',[('IsDead',True)])
        transition('Hit',[('IsDead',False),('Hit',True)])
        transition('Walk',[('IsMoving',True)],'Idle')
        transition('Idle',[('IsMoving',False)],'Walk')
        transition('Idle',[],'Hit',True)
    write(path,docs)


def create_animations():
    for name in ('Player','Gunner','Brute'):
        player=name=='Player'; rows=['Idle','Run' if player else 'Walk','JumpFull' if player else 'Hit','Slide' if player else 'Death']
        for row,action in enumerate(rows):
            animation(name+'_'+action,sprites[name][row*4:row*4+4],(6,10 if player else 7,10,9)[row],row in (0,1) or (player and row==3))
        states={'Idle':name+'_Idle', 'Run' if player else 'Walk':name+'_'+rows[1]}
        if player:
            animation('Player_Jump',sprites[name][9:11],9,False)
            states.update(Jump='Player_Jump',Slide='Player_Slide')
        else: states.update(Hit=name+'_Hit',Death=name+'_Death')
        controller(name,states,player,not player)
    for row,name in enumerate(('Terminal','BurningBarrel','SteamVent','LightSign')):
        animation(name,sprites['Props'][row*4:row*4+4],5 if row==0 else 8,True)
        controller(name,{name:name})
    for row,name in enumerate(('Pistol','Rifle','Cannon','Shotgun')):
        animation(name+'_Ready',[sprites['Weapons'][row*4]],1,True)
        animation(name+'_Shoot',sprites['Weapons'][row*4:row*4+4],20,False)


MAT=f'{ART}/Materials/SpriteUnlit.mat'


class Graph:
    def __init__(self,key,docs=None): self.key=key;self.docs=docs or [];self.count=0
    def ident(self,label): self.count+=1;return uid(self.key+'/'+label+'/'+str(self.count))
    def add(self,cls,kind,data,ident=None,stripped=False):
        ident=ident or self.ident(kind);self.docs.append([cls,ident,kind,data,stripped]);return ident
    def at(self,ident): return next(d[3] for d in self.docs if d[1]==ident)
    def go(self,name,parent=0,position=(0,0,0),layer=0,tag='Untagged'):
        gid=self.ident(name);tid=self.ident(name+'/Transform')
        gd={**common(),'serializedVersion':6,'m_Component':[{'component':ref(tid)}],'m_Layer':layer,'m_Name':name,'m_TagString':tag,
            'm_Icon':ref(),'m_NavMeshLayer':0,'m_StaticEditorFlags':0,'m_IsActive':1}
        td={**common(),'m_GameObject':ref(gid),'serializedVersion':2,'m_LocalRotation':quat(),'m_LocalPosition':vec(*position),
            'm_LocalScale':vec(1,1,1),'m_ConstrainProportionsScale':0,'m_Children':[],'m_Father':ref(parent),'m_LocalEulerAnglesHint':vec(0,0,0)}
        self.add(1,'GameObject',gd,gid);self.add(4,'Transform',td,tid)
        if parent:self.at(parent)['m_Children'].append(ref(tid))
        return gid,tid
    def component(self,gid,cls,kind,data):
        data=copy(data);data.update(m_GameObject=ref(gid),m_CorrespondingSourceObject=ref(),m_PrefabInstance=ref(),m_PrefabAsset=ref())
        ident=self.add(cls,kind,data);self.at(gid)['m_Component'].append({'component':ref(ident)});return ident
    def renderer(self,gid,sprite,order):
        data=copy(sprite_template);data.update(m_Sprite=sprite,m_Materials=[ref(2100000,MAT,2)],m_SortingOrder=order,m_Color={'r':1,'g':1,'b':1,'a':1})
        return self.component(gid,212,'SpriteRenderer',data)
    def animator(self,gid,name):
        data=copy(animator_template);data.update(m_Controller=ref(9100000,f'{ANIM}/{name}.controller',2),m_CullingMode=0)
        return self.component(gid,95,'Animator',data)
    def mono(self,gid,script,fields):
        data={**common(),'m_GameObject':ref(gid),'m_Enabled':1,'m_EditorHideFlags':0,'m_Script':ref(11500000,'Assets/Scripts/'+script+'.cs'),
              'm_Name':'','m_EditorClassIdentifier':'',**fields}
        return self.component(gid,114,'MonoBehaviour',data)
    def instance(self,path,parent,position=(0,0,0),name=None):
        source=read(ROOT/path)
        root=next(d for d in source if d[0]==4 and not d[4] and d[3]['m_Father']['fileID']==0)
        tid=self.ident(path+'/instanceTransform');iid=self.ident(path+'/instance')
        modifications=[]
        for axis,value in zip('xyz',position):
            modifications.append({'target':ref(root[1],path),'propertyPath':'m_LocalPosition.'+axis,'value':str(value),'objectReference':ref()})
        if name:
            modifications.append({'target':ref(root[3]['m_GameObject']['fileID'],path),'propertyPath':'m_Name','value':name,'objectReference':ref()})
        data={'m_ObjectHideFlags':0,'serializedVersion':2,'m_Modification':{'serializedVersion':3,'m_TransformParent':ref(parent),
              'm_Modifications':modifications,'m_RemovedComponents':[],'m_RemovedGameObjects':[],'m_AddedGameObjects':[],'m_AddedComponents':[]},
              'm_SourcePrefab':ref(100100000,path)}
        self.add(1001,'PrefabInstance',data,iid)
        self.add(4,'Transform',{'m_CorrespondingSourceObject':ref(root[1],path),'m_PrefabInstance':ref(iid),'m_PrefabAsset':ref()},tid,True)
        if parent:self.at(parent)['m_Children'].append(ref(tid))
        return tid
    def save(self,path):
        write(path,self.docs)
        root=next(d for d in self.docs if d[0]==4 and not d[4] and d[3]['m_Father']['fileID']==0)
        prefab_roots[path]=(root[3]['m_GameObject']['fileID'],root[1])


def create_props_weapons():
    for row,name in enumerate(('Terminal','BurningBarrel','SteamVent','LightSign')):
        g=Graph('Prop/'+name);gid,tid=g.go(name)
        g.renderer(gid,sprites['Props'][row*4],1);g.animator(gid,name)
        g.save(f'{PREFAB}/Props/{name}.prefab')
    for i,frame in enumerate(sheet_map['Tiles']['frames']):
        name=frame['name'];g=Graph('Tile/'+name);gid,tid=g.go(name);g.renderer(gid,sprites['Tiles'][i],-5)
        g.save(f'{PREFAB}/Props/{name}.prefab')
    for row,name in enumerate(('Pistol','Rifle','Cannon','Shotgun')):
        g=Graph('Weapon/'+name);gid,tid=g.go(name);g.renderer(gid,sprites['Weapons'][row*4],11)
        mouth=sheet_map['Weapons']['frames'][row*4]['muzzle']
        g.go('Muzzle',tid,((mouth[0]-32)/192,(128-mouth[1])/192,0));g.save(f'{PREFAB}/Weapons/{name}.prefab')


def actor(path,sheet,row,enemy):
    g=Graph(path,copy(original_enemy if enemy else original_player))
    root=next(d for d in g.docs if d[0]==4 and d[3]['m_Father']['fileID']==0)
    tid=root[1];gid=root[3]['m_GameObject']['fileID']
    g.at(tid).update(m_LocalPosition=vec(0,0,0),m_LocalScale=vec(1,1,1))
    if sheet=='Brute':g.at(gid)['m_Name']='Brute'
    body=next(d for d in g.docs if d[0]==212);bodyid=body[1];bodygid=body[3]['m_GameObject']['fileID']
    bodytid=next(d[1] for d in g.docs if d[0]==4 and d[3]['m_GameObject']['fileID']==bodygid)
    g.at(bodytid).update(m_LocalPosition=vec(0,-1,0),m_LocalScale=vec(1,1,1))
    body[3].update(m_Sprite=sprites[sheet][0],m_Materials=[ref(2100000,MAT,2)],m_SortingOrder=10)
    oldanim=next((d for d in g.docs if d[0]==95),None)
    if oldanim:
        animatorid=oldanim[1];oldanim[3]['m_Controller']=ref(9100000,f'{ANIM}/{sheet}.controller',2)
    else:animatorid=g.animator(bodygid,sheet)
    remove=set()
    for d in g.docs:
        if d[0]==1 and d[3]['m_Name']=='FirePoint':remove.add(d[1])
    for d in g.docs:
        if d[3].get('m_GameObject',{}).get('fileID') in remove:remove.add(d[1])
    if enemy:
        remove.update(d[1] for d in g.docs if d[0]==114 and d[3]['m_Script'].get('guid')==guid('Assets/Scripts/EnemyDeath.cs'))
    g.docs=[d for d in g.docs if d[1] not in remove]
    for d in g.docs:
        if d[0]==1:d[3]['m_Component']=[x for x in d[3]['m_Component'] if x['component']['fileID'] not in remove]
        if d[0]==4:d[3]['m_Children']=[x for x in d[3]['m_Children'] if x['fileID'] not in remove]
    weapongid,weapontid=g.go('WeaponPivot',tid,(.02,.4,-.02));weaponview=g.renderer(weapongid,sprites['Weapons'][row*4],11)
    mouth=sheet_map['Weapons']['frames'][row*4]['muzzle']
    _,muzzletid=g.go('Muzzle',weapontid,((mouth[0]-32)/192,(128-mouth[1])/192,0))
    weapon=next(d[3] for d in g.docs if d[0]==114 and d[3]['m_Script'].get('guid')==guid('Assets/Scripts/ProjectileWeapon.cs'))
    weapon['firePoint']=ref(muzzletid)
    g.mono(gid,'WeaponAim',{'followCursor':int(not enemy),'weaponPivot':ref(weapontid),'weaponSprite':ref(weaponview),
                              'bodySprite':ref(bodyid),'shotFrames':sprites['Weapons'][row*4:row*4+4],
                              'shoulderOffset':vec(.02,.4),'shotFps':20})
    g.mono(gid,'ActorAnimation',{'bodyAnimator':ref(animatorid),'enemy':int(enemy),'deathLifetime':1.2})
    for d in g.docs:
        if d[0]==50:d[3].update(m_GravityScale=3,m_CollisionDetection=1,m_Interpolate=1)
        if d[0] in (61,70):d[3]['m_Size']=vec(.9 if enemy else .65,2)
        if d[0]==114 and not enemy and d[3]['m_Script'].get('guid')==guid('Assets/Scripts/PlayerController.cs'):
            d[3].update(visualTransform=ref(bodytid),animator=ref(animatorid),playerSprite=ref(bodyid))
        if d[0]==114 and sheet=='Brute' and d[3]['m_Script'].get('guid')==guid('Assets/Scripts/HealthComponent.cs'):d[3]['maxHealth']=8
    if sheet=='Brute':weapon['fireRate']=1.5
    if enemy:
        brute = sheet == 'Brute'
        shooter = next(d[3] for d in g.docs if d[0] == 114 and d[3]['m_Script'].get('guid') == guid('Assets/Scripts/ShooterAI.cs'))
        shooter['moveSpeed'] = 1.2 if brute else 2.3
        shard = f'{PREFAB}/SoulShard.prefab'
        shard_script = guid('Assets/Scripts/SoulShard.cs')
        shard_component = next(d[1] for d in read(ROOT/shard) if d[0] == 114 and d[3]['m_Script'].get('guid') == shard_script)
        g.mono(gid, 'EnemyScaler', {})
        g.mono(gid, 'SoulDropper', {'shardPrefab': ref(shard_component, shard), 'shardCount': 3 if brute else 2})
    g.save(path)


def tile(g,parent,index,center,size,order=-5):
    gid,tid=g.go(sheet_map['Tiles']['frames'][index]['name'],parent)
    g.renderer(gid,sprites['Tiles'][index],order)
    b=sheet_map['Tiles']['frames'][index]['bounds'];sx=size[0]*96/(b[2]-b[0]);sy=size[1]*96/(b[3]-b[1])
    cx=((b[0]+b[2])/2-128)/96;cy=(224-(b[1]+b[3])/2)/96
    g.at(tid).update(m_LocalScale=vec(sx,sy,1),m_LocalPosition=vec(center[0]-cx*sx,center[1]-cy*sy,0))


def platform(g,parent,x,top,width,main=False):
    gid,tid=g.go('RooftopFloor' if main else 'JumpPlatform',parent,layer=9,tag='Ground')
    depth=1.5 if main else .45
    data=copy(collider_template);data.update(m_IsTrigger=0,m_Size=vec(width,depth),m_Offset=vec(x,top-depth/2))
    g.component(gid,61,'BoxCollider2D',data)
    for i in range(math.ceil(width/2.5)):
        count=math.ceil(width/2.5)
        tile(g,tid,1 if main else 3,(x-width/2+(i+.5)*width/count,top-depth/2),(width/count+.015,depth),0)


def chunks():
    names=('StartRoom','Alley','Rooftops','Factory','Ambush','ExitRoom')
    for typ,name in enumerate(names):
        g=Graph(name);gid,tid=g.go(name);platform(g,tid,0,1.5,20,True)
        tile(g,tid,12,(-5,6),(10,8),-30);tile(g,tid,13,(5,6),(10,10),-29)
        for x in range(-8,9,4):
            tile(g,tid,4,(x,3.5),(4.03,4),-15);tile(g,tid,8,(x,4.5),(2.2,1.35),-14)
        for i,c,s,o in [(5,(-6,2.9),(1.6,2.8),-12),(9,(7,5.8),(1.6,1.25),-12),
                        (10,(-9,3.4),(1.2,3.8),-11),(11,(2,2.4),(3,1.8),-10),
                        (14,(8,8),(1.7,4),-25),(7,(7,1.95),(2,.9),2),(6,(-3,2.05),(1.1,1.1),2),
                        (0,(-7.5,6.8),(5,.85),-13),(2,(7.5,6.8),(5,.85),-13)]:tile(g,tid,i,c,s,o)
        for prop,xy,scale in [('Terminal',(-8,1.5),.85),('BurningBarrel',(8.7,1.5),.65),('SteamVent',(-.8,1.5),.7),('LightSign',(-5,5.2),.7)]:
            pt=g.instance(f'{PREFAB}/Props/{prop}.prefab',tid,(*xy,0))
            instance=g.at(g.at(pt)['m_PrefabInstance']['fileID'])
            path=f'{PREFAB}/Props/{prop}.prefab';source=prefab_roots[path][1]
            for axis in 'xyz':instance['m_Modification']['m_Modifications'].append({'target':ref(source,path),'propertyPath':'m_LocalScale.'+axis,'value':str(scale),'objectReference':ref()})
        def enemy(brute,x,top):
            marker, _ = g.go('EnemySpawnPoint', tid, (x, top+1.05, 0))
            pool = ['Assets/Prefabs/ShooterAI.prefab']
            if brute: pool.append(f'{PREFAB}/Brute.prefab')
            g.mono(marker, 'EnemySpawnPoint', {'enemyPool': [ref(prefab_roots[path][0], path) for path in pool], 'spawnChance': .75})
        if typ==0:g.instance(f'{PREFAB}/Weapons/Shotgun.prefab',tid,(-7.8,3.8,0),'ShotgunDisplay')
        if typ in (1,4):
            platform(g,tid,-2,3.2,3.5);platform(g,tid,4,4.5,3.5);enemy(False,4,4.5)
            if typ==4:enemy(True,8,1.5)
        if typ==2:
            for x,top in [(-5,3),(0,4.5),(5,3)]:platform(g,tid,x,top,3.5)
            enemy(False,5,3)
        if typ==3:
            platform(g,tid,-3,3.2,4);platform(g,tid,3,3.2,4);enemy(True,6,1.5);enemy(False,-3,3.2)
        if typ==5:tile(g,tid,15,(5,3),(2.7,3),3)
        g.save(f'{PREFAB}/Level/{name}.prefab')
    return names


def scene(names):
    path='Assets/Scenes/SampleScene.unity';g=Graph('StreetScene',read(BACKUP/path))
    next(d[3] for d in g.docs if d[0]==29)['m_SceneGUID']='00000000000000000000000000000000'
    spawner=next(d[3] for d in g.docs if d[0]==114 and d[3]['m_Script'].get('guid')==guid('Assets/Scripts/EndlessChunkSpawner.cs'))
    spawner_gid=spawner['m_GameObject']['fileID']
    leveltid=next(d[1] for d in g.docs if d[0]==4 and not d[4] and d[3]['m_GameObject']['fileID']==spawner_gid)
    g.at(leveltid)['m_LocalPosition']=vec(0,0,0)
    previewgid,previewtid=g.go('LevelPreview')
    for i,name in enumerate(names):g.instance(f'{PREFAB}/Level/{name}.prefab',previewtid,(i*20,0,0))
    first=f'{PREFAB}/Level/{names[0]}.prefab'
    terminal=f'{PREFAB}/Level/TerminalRoom.prefab'
    terminal_root=next(d[3]['m_GameObject']['fileID'] for d in read(ROOT/terminal) if d[0]==4 and not d[4] and d[3]['m_Father']['fileID']==0)
    spawner.pop('levelLength', None)
    spawner.pop('finishChunk', None)
    spawner.update(chunkWidth=20,viewDistanceAhead=40,removeDistanceBehind=30,chunksBetweenTerminals=15,
                   startChunk=ref(prefab_roots[first][0],first),terminalChunk=ref(terminal_root,terminal),
                   previewRoot=ref(previewgid),obstacleChunks=[ref(prefab_roots[f'{PREFAB}/Level/{n}.prefab'][0],f'{PREFAB}/Level/{n}.prefab') for n in names[1:-1]])
    removed=set()
    for d in g.docs:
        if d[0]==1001:
            source=d[3]['m_SourcePrefab'].get('guid')
            if source==guid('Assets/Prefabs/ShooterAI.prefab'):removed.add(d[1])
            if source==guid('Assets/Prefabs/Player.prefab'):
                for mod in d[3]['m_Modification']['m_Modifications']:
                    if mod['propertyPath']=='m_LocalPosition.y':mod['value']='2.55'
                    if mod['propertyPath']=='m_LocalPosition.z':mod['value']='0'
        if d[0]==4 and not d[4] and d[3]['m_GameObject']['fileID']==519420028:d[3]['m_LocalPosition']=vec(0,4.8,-10)
        if d[0]==20:
            d[3]['m_ClearFlags']=2;d[3]['m_BackGroundColor']={'r':.025,'g':.035,'b':.08,'a':1};d[3]['orthographic size']=5.4
    for d in g.docs:
        if d[4] and d[3].get('m_PrefabInstance',{}).get('fileID') in removed:removed.add(d[1])
    g.docs=[d for d in g.docs if d[1] not in removed]
    roots=next(d[3] for d in g.docs if d[0]==1660057539)
    roots['m_Roots']=[r for r in roots['m_Roots'] if r['fileID'] not in removed]+[ref(previewtid)]
    for d in g.docs:
        if d[0]==212:d[3]['m_Enabled']=0
    write(path,g.docs)
    hazard=read(ROOT/'Assets/Prefabs/Level/DeathZone.prefab')
    for d in hazard:
        if d[0]==212:d[3]['m_Enabled']=0
    if not (BACKUP/'Assets/Prefabs/Level/DeathZone.prefab').exists():
        (BACKUP/'Assets/Prefabs/Level').mkdir(parents=True,exist_ok=True)
        (BACKUP/'Assets/Prefabs/Level/DeathZone.prefab').write_bytes((ROOT/'Assets/Prefabs/Level/DeathZone.prefab').read_bytes())
    write('Assets/Prefabs/Level/DeathZone.prefab',hazard)


def bullet():
    frame=Image.open(ROOT/ART/'Frames/Weapons/Pistol_01.png')
    frame.crop((208,64,248,164)).resize((48,16),Image.Resampling.NEAREST).save(ROOT/ART/'BulletTrail.png')
    template=yaml.safe_load((ROOT/ART/'Frames/Weapons/Pistol_00.png.meta').read_text())
    template['guid']=guid(f'{ART}/BulletTrail.png');imp=template['TextureImporter'];imp['spritePixelsToUnits']=96;imp['spritePivot']=vec(.5,.5)
    (ROOT/ART/'BulletTrail.png.meta').write_text(dump(template),encoding='utf-8')
    data=read(BACKUP/'Assets/Prefabs/Bullet.prefab')
    for d in data:
        if d[0]==212:d[3].update(m_Sprite=ref(21300000,f'{ART}/BulletTrail.png'),m_Materials=[ref(2100000,MAT,2)])
        if d[0]==4:d[3]['m_LocalScale']=vec(1,1,1)
        if d[0]==58:d[3]['m_Radius']=.055
        if d[0]==50:d[3]['m_CollisionDetection']=1
    write('Assets/Prefabs/Bullet.prefab',data)


def finish_metas():
    for path in (ROOT/'Assets').rglob('*'):
        rel=path.relative_to(ROOT).as_posix()
        if path.is_dir() and not Path(str(path)+'.meta').exists():
            data={'fileFormatVersion':2,'guid':guid(rel),'folderAsset':True,'DefaultImporter':{'externalObjects':{},'userData':'','assetBundleName':'','assetBundleVariant':''}}
            Path(str(path)+'.meta').write_text(dump(data),encoding='utf-8')
        elif path.suffix=='.cs' and not Path(str(path)+'.meta').exists():meta(rel)
    meta(f'{ART}/slices.json','TextScriptImporter')


def main():
    for required in (f'{PREFAB}/SoulShard.prefab', f'{PREFAB}/Level/TerminalRoom.prefab'):
        if not (ROOT/required).is_file(): raise SystemExit(f'Missing required prefab: {required}')
    material_path=next((ROOT/'Library/PackageCache').glob('com.unity.render-pipelines.universal*/Runtime/Materials/Sprite-Unlit-Default.mat'))
    mat=read(material_path);get(mat,21)[3]['m_Name']='SpriteUnlit';write(MAT,mat)
    import_textures();create_animations();create_props_weapons()
    actor('Assets/Prefabs/Player.prefab','Player',0,False)
    actor('Assets/Prefabs/ShooterAI.prefab','Gunner',1,True)
    actor(f'{PREFAB}/Brute.prefab','Brute',2,True)
    names=chunks();scene(names);bullet();finish_metas()
    print('Authored 6 sliced atlases, 25 animation clips, 7 controllers, 20 prop prefabs, 4 weapon prefabs, 6 chunks.')
    print('Applied player/gunner/bullet prefabs and SampleScene. Editor validation pending license activation.')


if __name__=='__main__':main()
