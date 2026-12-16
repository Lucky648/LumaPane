"""Generate the LumaPane collection from vector primitives and seeded terrain.
Requires Pillow and numpy only when regenerating the artwork."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter, ImageOps
import numpy as np
import random, math
OUT=Path(__file__).resolve().parents[1]/'assets'
titles="""极光来信|Aurora Post|幻想|4|aurora
海上日落|Tangerine Sea|自然|2|ocean
玻璃城|Glass City|城市|3|rain
远行的灯|Lantern Road|国风|3|temple
星港|Orbit Harbor|幻想|4|planet
浅滩|Sandbar|自然|1|ocean
归途|Last Train|旅途|2|bridge
鲸落星河|Whale Song|幻想|4|whale
雾中松林|Misty Pines|自然|0|forest
深夜电台|Night Radio|夜色|4|window
樱色山峦|Spring Ridges|国风|0|temple
海角灯塔|Beacon Point|旅途|3|beacon
蓝调时刻|Blue Hour|城市|3|bridge
赤沙|Saffron Dunes|旅途|1|desert
月落西湖|Lake Silhouette|国风|4|temple
灯火长街|Neon Quay|城市|3|rain
冰川|Ice Sound|自然|0|forest
孤帆|Paper Sails|旅途|1|sail
等待黎明|Daybreak|插画|0|hiker
风的轨迹|Trade Winds|自然|1|wind
雨幕|After Rain|夜色|4|window
流星雨|Perseids|幻想|4|planet
金色海岸|Amber Coast|自然|2|beacon
山河入梦|Ink & Pine|国风|0|forest
星夜旅人|Stargazer|插画|4|hiker
远山晴雪|Quiet Snow|插画|1|wind
星夜领航员|Starlight|经典|4|sail"""
palettes="""081537 166083 74efd2 ffefb2 081731
373559 df6466 ffb471 fff3ae 311938
131933 355076 55b3bd ffa583 0d1c30
342247 9f415b f5ae71 ffe2ab 29172e
0c1232 534999 ec89a0 ffe8af 100f2b
438fb0 99d9d7 ffe9ad fffbde 106381
41467a cd7385 f6bd8d fff0be 23233b
111139 296aa4 82e2dd f4eaff 08152b
475f70 91aca5 f8deb0 fff0c9 183338
111532 463862 cc736f ffd09b 141429
636899 d59aa3 ffd9a9 fff0d2 412239
131c50 435994 ffa591 ffe2be 111731
192b52 345e9a b8bfe2 ffbb7f 101d36
15496a 78a8b4 ffd886 fff4cb 64283b
16243e 326878 f0c99b fff2d2 0a1b28
1b1139 7b4079 ef6383 8cfeff 18102d
2d6e9d 71bdd8 e6f2ea fff0cd 17384b
155476 4bada8 f8e5b7 ffeec8 123a50
453754 c86463 ffa875 ffe2a1 32192e
539bbc 9ed5d9 fff4d7 ffe8ad 204b5a
091928 214257 278085 ffd18e 081724
0d1237 362763 8769ad fdd9af 110f27
573755 dd8457 ffc45f fff8be 442034
597887 9ab4ad f3e5c8 fffff1 15303a
0a1238 353f94 f9897e fff7d1 0e1030
5c7d9e b5cbda fdeae4 fff6e2 284362
071b31 115772 53b9b7 ffd894 08172c"""
W,H=1920,1080
def col(h):return np.array(list(bytes.fromhex(h)),float)
def rgb(x):return tuple(int(c) for c in np.clip(x,0,255))
def mix(p,q,k):return rgb(p*(1-k)+q*k)
Y,X=np.ogrid[:H,:W]
def render(index,line,scheme):
 name,en,tag,phase,kind=line.split('|')
 a,b,c,gold,ink=map(col,scheme.split())
 r=random.Random(20261216+index)
 u=r.uniform
 rng=np.random.default_rng(index+617)
 sun=int(u(730,1460));sy=int(u(304,579));rad=int(u(52,146))
 if kind in ('planet','whale'):rad=225
 if kind=='temple':sun=800
 if kind=='sail':sun=1280
 horizon=710
 base=np.zeros((H,W,3),np.float32)
 for j in range(3):
  base[:,:,j]=np.interp(Y,[0,460,horizon,H],[a[j],b[j],c[j],ink[j]])
  for m,s in [(3,10),(11,5),(40,2)]:
   noise=Image.fromarray(rng.normal(0,s,(m*3,m)).astype('f')).resize((W,H),Image.Resampling.BICUBIC)
   base[:,:,j]+=np.asarray(noise)
 d=((Y-sy)**2+(X-sun)**2)**.5
 base+=np.exp(-d[:,:,None]/(rad*2.5))*gold*.39
 if kind=='aurora':
  for amp,x0 in [(415,300),(255,-300),(150,790)]:
   v=amp+102*np.sin((X+x0)*.004)+42*np.sin(X*.008)
   glow=np.where(Y<v,np.exp((Y-v)/157),np.exp((v-Y)/16))
   base+=glow[:,:,None]*(.62+.28*np.sin(X*.021)+.1*np.sin(X*.25))[:,:,None]*[20,110,66]
 im=Image.fromarray(base.clip(0,255).astype('uint8'))
 draw=ImageDraw.Draw(im)
 def disk(x,y,r,f):draw.ellipse((x-r,y-r,x+r,y+r),f)
 def poly(points,f):draw.polygon(points,f)
 def path(points,f,w):draw.line(points,f,w)
 def tree(x,y,h,f):
  path([(x,y),(x,y-h)],f,max(2,int(h*.028)))
  for i in range(9):
   t=y-h+i*h*.09;wd=h*(.04+i*.019)
   poly([(x,t),(x-wd,t+.24*h),(x,t+.17*h),(x+wd,t+.22*h)],f)
 if phase in '34' or kind=='aurora':
  for j in range(810):
   x=u(0,W);y=u(0,605);k=u(.19,.9)
   disk(x,y,r.choice([.6,1,1,1,2]),mix(a,gold,k))
   if j%90==0:
    path([(x-6,y),(x+6,y)],rgb(gold),1);path([(x,y-6),(x,y+6)],rgb(gold),1)
  if kind in ['aurora','planet','hiker','sail']:
   for j in range(3):
    x=u(0,1700);y=u(30,305)
    for i in range(135):path([(x+i,y-i*.47),(x+i+1,y-(i+1)*.47)],mix(gold,a,i/135),2)
 disk(sun,sy,rad,rgb(gold))
 if kind=='planet':
  disk(sun-34,sy-18,rad-12,mix(a,b,.35))
  for i in range(7):
   pts=[(sun+425*math.cos(t)-35*math.sin(t),sy-118*math.cos(t)+(42+i*2)*math.sin(t)) for t in np.linspace(-.95,4.1,400)]
   path(pts,mix(b,gold,.35+i*.07),2)
 for i in range(35):
  x=u(-250,W);y=u(200,640);w=u(26,400)
  poly([(x,y),(x+w,y-u(1,4)),(x+w*.48,y-u(3,8))],mix(np.array(im.getpixel((max(0,min(1919,int(x))),int(y)))),gold,.15))
 for layer in range(5):
  xs=np.arange(0,W+4,4)
  ys=np.full(xs.shape,520.+52*layer)
  for n,amp in [(6,105),(15,42),(53,16),(241,6)]:
   ys+=np.interp(xs,np.linspace(0,W,n),rng.uniform(-amp,amp,n))
  if kind in ['ocean','beacon','sail','whale','bridge','rain','window']:ys=ys*.35+428
  if kind=='desert':ys=560+layer*83+95*np.sin(xs/(423-layer*37)+layer)
  f=mix(c,ink,.25+layer*.145)
  poly([(0,H)]+list(zip(xs.tolist(),ys.tolist()))+[(W,H)],f)
  if kind in ['forest','aurora','hiker','temple','wind']:
   for i in range(0,len(xs)-1,2):tree(int(xs[i]),int(ys[i]+6),u(10,22+layer*11),f)
 if kind in ('rain','window','bridge'):
  for j in range(3):
   x=-20
   while x<W:
    w=r.randint(23,104);y=horizon-r.randint(32,240+100*(j==0))
    f=mix(b,ink,.5+j*.2)
    draw.rectangle((x,y,x+w,horizon),f)
    if r.random()<.4:
     path([(x+w/2,y),(x+w/2,y-55)],f,3);disk(x+w/2,y-56,2,rgb(gold))
    for k in range(x+5,x+w-4,11):
     for t in range(y+10,horizon-4,16):
      if r.random()<.32:draw.rectangle((k,t,k+4,t+7),mix(ink,gold,u(.21,.95)))
    x+=w+3
 if kind not in ('forest','desert','hiker','wind'):
  ref=np.array(im)[horizon-1:2*horizon-H-1:-1].astype('f')
  for i in range(len(ref)):
   ref[i]=np.roll(ref[i],r.randint(-6,6)*(1+i//55),axis=0)*(.77-.4*i/370)+ink*.37
  im.paste(Image.fromarray(ref.clip(0,255).astype('uint8')),(0,horizon))
  for i in range(2200):
   x=u(0,W);y=int(u(horizon+1,H));w=u(4,88)
   path([(x,y),(x+w,y)],mix(ink,gold if abs(sun-x)<u(20,200) else b,u(.2,.8)),r.randint(1,3))
 f=rgb(ink)
 if kind=='temple':
  x=1340
  for j in range(4):
   y=660-j*78;w=170-j*24
   draw.rectangle((x-w*.5,y-67,x+w*.5,y+22),f)
   for i in range(-3,4):draw.rectangle((x+i*13,y-13,x+i*13+6,y+6),rgb(gold))
   poly([(x-w,y-60),(x-w*.68,y-47),(x,y-105),(x+w*.68,y-47),(x+w,y-60),(x+w*.74,y-27),(x-w*.74,y-27)],f)
  path([(x,350),(x,260)],f,5)
  for j in range(5):disk(x,282+j*13,7-j,f)
 if kind=='beacon':
  x=435
  poly([(x-54,757),(x-27,446),(x+27,446),(x+58,757)],f)
  draw.rectangle((x-29,402,x+29,444),rgb(gold))
  poly([(x-54,402),(x,365),(x+55,402)],f)
  path([(x-47,450),(x+47,450)],f,11)
  poly([(0,714),(361,685),(630,716),(912,799),(0,885)],f)
 if kind=='sail':
  x=914
  poly([(x-115,825),(x+128,821),(x+80,851),(x-79,851)],f)
  path([(x,824),(x,508)],f,6)
  poly([(x-8,526),(x-13,803),(x-128,791)],mix(c,gold,.63))
  poly([(x+9,592),(x+101,797),(x+5,803)],f)
 if kind=='bridge':
  path([(0,730),(W,730)],f,27)
  for x in [386,1510]:
   path([(x,850),(x,282)],f,30)
   for j in range(-5,6):path([(x,303),(x+j*97,720)],f,4)
 if kind=='wind':
  for x,y,size in [(518,692,180),(1360,715,266),(1600,659,115)]:
   z=y-size
   path([(x,z),(x,y)],f,9)
   for a0 in [0,2.094,4.189]:
    poly([(x,z),(x+math.cos(a0)*size*.65,z+math.sin(a0)*size*.65),(x+math.cos(a0+.22)*size*.22,z+math.sin(a0+.22)*size*.22)],f)
 if kind=='whale':
  poly([(565,443),(648,388),(772,366),(1012,392),(1191,360),(1304,292),(1328,210),(1415,185),(1378,289),(1470,316),(1372,341),(1311,320),(1195,437),(930,532),(743,538),(609,492)],f)
  poly([(858,479),(1034,582),(871,553),(806,513)],f);disk(655,438,6,rgb(gold))
 if kind=='hiker':
  x=1320
  disk(x,545,23,f);poly([(x-15,566),(x+24,561),(x+49,685),(x-40,680)],f)
  path([(x-18,655),(x-28,757)],f,20);path([(x+15,655),(x+34,761)],f,19)
  poly([(x,570),(x+60,567),(x+120,532),(x+216,542),(x+126,552),(x+54,592)],rgb(gold))
  poly([(W,689),(1500,729),(1320,738),(1190,750),(1010,838),(0,1051),(0,H),(W,H)],f)
 if kind in ['rain','window']:
  for i in range(760):
   x=u(0,W);y=u(0,H);path([(x,y),(x-4,y+u(6,36))],mix(ink,gold,.36),1)
 if kind=='window':
  for x in [260,342,1520,1602]:path([(x,0),(x,H)],f,35)
  draw.rectangle((0,935,W,H),f);path([(0,928),(W,928)],rgb(gold),6)
  draw.ellipse((558,789,673,899),outline=f,width=23);draw.rounded_rectangle((439,757,609,930),24,f)
 if kind=='forest':
  for j in range(32):
   x=u(0,W);tree(x,1090,u(145,255)+abs(x-940)*.42,f)
 base=np.array(im,dtype='f')
 base+=rng.normal(0,2.6,(H,W,1)).astype('f')
 im=Image.fromarray(base.clip(0,255).astype('uint8'))
 im.save(OUT/'collection'/('%02d.jpg'%index),quality=92,subsampling=0)
 return '%02d|%s|%s'%(index,line,scheme.split()[3])
if __name__=='__main__':
 lines=[render(i+1,s,c) for i,(s,c) in enumerate(zip(titles.splitlines(),palettes.splitlines()))]
 (OUT/'scenes.txt').write_text('\n'.join(lines),encoding='utf8')
 ImageOps.invert(ImageOps.autocontrast(Image.open(OUT/'collection/27.jpg').convert('L').filter(ImageFilter.FIND_EDGES))).save(OUT/'ink.jpg',quality=93)
 im=Image.new('RGBA',(256,256));d=ImageDraw.Draw(im)
 d.rounded_rectangle((2,2,253,253),radius=66,fill='#11233b')
 for i in range(3):
  x=39+i*57;h=[128,164,109][i]; y=214-h
  d.rounded_rectangle((x,y,x+44,214),radius=18,fill=['#548dd6','#79e6d7','#8785ed'][i])
 d.polygon([(196,14),(204,48),(236,57),(204,66),(196,98),(186,66),(155,57),(186,48)],fill='#ffe3ad')
 im.save(OUT/'logo.png');im.save(OUT/'logo.ico',sizes=[(s,s) for s in (16,24,32,48,64,128,256)])
