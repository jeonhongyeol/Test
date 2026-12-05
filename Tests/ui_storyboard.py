"""Design preview, not a capture from the Unity runtime."""
from pathlib import Path
import json
from PIL import Image,ImageDraw,ImageFont,ImageOps
P=Path(__file__).resolve().parents[1]; R=P/'Assets/Resources'
W,H=1536,1050
I=Image.new('RGB',(W,H),'#0c141d')
D=ImageDraw.Draw(I)
bg,slate,jade,plum,gold,ivory,muted='#0c141d','#172b36','#244c43','#3d2c39','#f4cb86','#fff1d6','#b4c5c3'
def font(size,b=False):return ImageFont.truetype(str(R/'Fonts'/('Bold.ttf' if b else 'Regular.ttf')),size)
def t(x,y,s,z,c=ivory,b=False,anchor=None):D.text((x,y),s,font=font(z,b),fill=c,anchor=anchor)
def box(x,y,w,h,c,rad=15,out=None):D.rounded_rectangle((x,y,x+w,y+h),rad,fill=c,outline=out,width=1)
def art(x,y,w,h,file):
 im=Image.open(R/'Art'/file)
 fit=ImageOps.fit(im,(w,h),centering=(.5,.23))
 m=Image.new('L',(w,h)); ImageDraw.Draw(m).rounded_rectangle((0,0,w-1,h-1),18,fill=255)
 I.paste(fit,(x,y),m)
def btn(x,y,w,h,s,bright=True):box(x,y,w,h,gold if bright else slate,10);t(x+w/2,y+h/2,s,18,bg if bright else ivory,True,'mm')
def wrap(x,y,s,z,c=muted,width=340):
 f=font(z); line=''
 for ch in s:
  if f.getlength(line+ch)>width:
   t(x,y,line.strip(),z,c);y+=int(z*1.45);line=ch
  else:line+=ch
 if line:t(x,y,line.strip(),z,c)
def phone(x,active):
 box(x,175,420,785,'#284048',27,'#674e38')
 box(x+6,181,408,773,bg,23)
 t(x+24,202,'첫신당   /   달빛 신당',18,gold,True)
 t(x+395,203,'소리·설정',15,muted,False,'ra')
 D.line((x+6,234,x+412,234),fill='#253640')
 box(x+7,891,406,59,'#13222b',15)
 for i,v in enumerate(['신당','오늘','사주','관상','수첩']):t(x+43+i*83,921,v,17,gold if i==active else muted,True,'mm')
t(62,36,'첫신당  /  달빛 신당',52,ivory,True)
t(66,115,'UNITY 게임형 개편  ·  화면 시안  /  실제 실행 캡처 아님',20,gold)
x=57; phone(x,0);left=x+22;w=376
art(left,252,w,285,'Haeon.jpg')
box(left+1,465,w-2,72,'#10212b',13)
t(left+13,472,'CHAPTER 01  /  첫신당',13,gold,True)
t(left+13,491,'달빛 신당',31,ivory,True)
box(left,549,w,149,jade)
t(left+13,559,'오늘의 퀘스트  ·  한국 시간 기준',14,gold,True)
t(left+13,589,'오늘의 운 한 장을 열어요',23,ivory,True)
btn(left+14,641,w-28,42,'오늘의 운 패 고르기  ›')
for j,(a,b,c) in enumerate([('사','사주 풀이','나의 일주 찾기'),('관','관상 이야기','가상 초상 읽기')]):
 u=left+j*190;box(u,712,184,126,slate if j==0 else plum)
 t(u+13,725,a,23,gold,True);t(u+13,756,b,20,ivory,True);t(u+13,794,c,15,muted)
t(x+210,990,'01  ·  첫 화면',20,gold,True,'mm')
x=557;phone(x,1);left=x+22; w=376
t(left,255,'PICK A CARD  /  세 장의 패',15,gold,True)
t(left,292,'오늘의 운 패 뽑기',34,ivory,True)
wrap(left,348,'세 장 중 마음이 끌리는 패를 골라요.',17)
for j,(a,b,c) in enumerate([('01','달',slate),('02','등불',jade),('03','연꽃',plum)]):
 u=left+j*128;box(u,417,120,247,c,16,'#775e43')
 t(u+60,445,a,15,gold,True,'mm');t(u+60,515,'◇',54,gold,False,'mm')
 t(u+60,567,b,24,ivory,True,'mm');btn(u+11,611,98,36,'열기')
t(left,706,'선택 → 카드 공개 → 풀이 → 등불 기록',17,gold,True)
wrap(left,754,'오늘의 패가 열리면 상세 풀이와 오늘 해볼 일이 이어집니다.',17)
t(x+210,990,'02  ·  오늘의 패 고르기',20,gold,True,'mm')
x=1057;phone(x,2);left=x+22;w=376
r=json.loads((R/'Data/Archive.json').read_text())['cards'][0]
t(left,255,'THE READING  /  사주 일주',15,gold,True)
wrap(left,287,r['title_ko'],27,ivory)
art(left,343,w,222,'Reading.jpg')
t(left+14,528,'해온  /  가상 인물',16,gold,True)
btn(left,580,243,44,'해온 낭독');btn(left+251,580,125,44,'정지',False)
box(left,642,w,91,slate)
t(left+12,650,r['parts'][0]['label'],16,gold,True)
wrap(left+12,680,r['parts'][0]['copy'],18,ivory,w-24)
box(left,747,w,115,slate)
t(left+12,754,r['parts'][1]['label'],16,gold,True)
wrap(left+12,784,r['parts'][1]['copy'],16,ivory,w-24)
t(x+210,990,'03  ·  사주 일주 풀이',20,gold,True,'mm')
I.save(P.parent/'FirstShrine-Unity-Design-Preview.jpg',quality=89,optimize=True)
