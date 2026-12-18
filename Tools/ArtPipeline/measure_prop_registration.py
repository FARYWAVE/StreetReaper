from pathlib import Path
import json
import numpy as np
from PIL import Image

ROOT=Path(__file__).resolve().parents[2]
regions={'Terminal':(16,38,57,56),'BurningBarrel':(12,31,54,56),'SteamVent':(5,52,61,56),'LightSign':(5,4,59,56)}
result={}
for name,(left,top,right,bottom) in regions.items():
    arrays=[np.array(Image.open(ROOT/f'Assets/Art/Sprites/Frames/Props/{name}_{i:02}.png').resize((64,64),Image.Resampling.NEAREST)).astype(float) for i in range(4)]
    base=arrays[0]
    offsets=[]
    for current in arrays:
        best=None
        for dy in range(-3,4):
            for dx in range(-8,9):
                shifted=np.zeros_like(current)
                xs,xe=max(0,dx),min(64,64+dx)
                ys,ye=max(0,dy),min(64,64+dy)
                shifted[ys:ye,xs:xe]=current[ys-dy:ye-dy,xs-dx:xe-dx]
                a=base[top:bottom,left:right]
                b=shifted[top:bottom,left:right]
                error=float(np.mean(np.abs(a-b)))+.005*(abs(dx)+abs(dy))
                item=(error,dx,dy)
                if best is None or item<best:best=item
        _,dx,dy=best
        offsets.append([dx*4/96,-dy*4/96])
    result[name]=offsets
    print(name,offsets)
(ROOT/'ArtSource/StreetReaper/prop-registration.json').write_text(json.dumps(result,indent=2))
