import csv, math, json, struct, random, wave
from pathlib import Path
from PIL import Image,ImageDraw,ImageOps
P=Path(__file__).resolve().parents[1]
W=P.parent
R=P/'Assets/Resources'
data=[json.loads(l) for l in (W/'shrine-data/content_cards.jsonl').read_text().splitlines()]
for row in data:
 row['parts']=[{'label':k,'copy':v} for k,v in row['parts_ko'].items() if k!='화면 자료 제안']
months=[]
with open(P/'Tests/Fixtures/calendar_qa_lunar_month.csv',encoding='utf-8-sig') as f:
 for x in csv.DictReader(f):
  months.append(dict(year=int(x['lunar_year']),month=int(x['lunar_month']),leap=x['is_leap'].lower()=='true',start=x['solar_day_one'],days=int(x['lunar_days'])))
(R/'Data/Archive.json').write_text(json.dumps({'cards':data,'months':months},ensure_ascii=False,separators=(',',':')))
art=R/'Art'
for filename, source, size, center, amount in [
 ('Haeon','hero-phone.jpg',(850,640),(.50,.29),.86),
 ('Reading','still-3.jpg',(800,460),(.50,.36),.66),
 ('Portrait','still-1.jpg',(800,460),(.50,.31),.64),
 ('Season','still-6.jpg',(800,460),(.50,.33),.64)
]:
 im=ImageOps.fit(Image.open(W/'first-shrine-v2'/source).convert('RGB'),size,centering=center)
 grad=Image.new('RGBA',im.size)
 for y in range(im.height):
  a=int(245*amount*max(0,(y/im.height-.33)/.67)**1.55)
  ImageDraw.Draw(grad).line((0,y,im.width,y),fill=(11,20,26,a))
 Image.alpha_composite(im.convert('RGBA'),grad).convert('RGB').save(art/(filename+'.jpg'),quality=89,optimize=True)
im=Image.new('RGB',(512,896)); rng=random.Random(77)
pix=im.load()
for y in range(im.height):
 for x in range(im.width):
  v=math.exp(-((x-256)/265)**2-((y-240)/380)**2)
  n=rng.uniform(-2,2)
  pix[x,y]=(int(10+16*v+n),int(17+25*v+n),int(25+29*v+n))
d=ImageDraw.Draw(im)
for i in range(125):
 x,y=rng.randrange(12,500),rng.randrange(12,884)
 b=rng.randrange(8,31)
 d.point((x,y),fill=(42+b,48+b,51+b))
im.save(art/'Night.jpg',quality=88)
s=4
out=Image.new('RGBA',(64*s,64*s))
ImageDraw.Draw(out).rounded_rectangle((0,0,64*s-1,64*s-1),radius=15*s,fill='white')
out.resize((64,64),Image.Resampling.LANCZOS).save(art/'Round.png')
for label,notes,duration in [('Tap',[540,810],.17),('Reveal',[392,523.25,659.25,783.99],1.28),('Seal',[440,587.33,880],.85),('Nightfall',[146.83,196,293.66],10)]:
 rate=24000
 def clip(t):
  value=0
  for idx,freq in enumerate(notes):
   if label=='Nightfall':
    envelope=math.sin(math.pi*t/duration)**2
    value+=.044*envelope*math.sin(2*math.pi*freq*t)*(.8+.2*math.sin(2*math.pi*(idx+.3)*t/duration))
   else:
    a=t-idx*.065
    if a>=0:
     envelope=min(1,a*120)*math.exp(-a*(6 if label!='Tap' else 27))*min(1,(duration-t)*12)
     value+=.23*envelope*(math.sin(2*math.pi*freq*a)+.18*math.sin(2*math.pi*freq*2.51*a))
  return int(28000*max(-1,min(1,value)))
 with wave.open(str(R/'Audio'/(label+'.wav')),'wb') as f:
  f.setparams((1,2,rate,0,'NONE','not compressed'))
  f.writeframes(b''.join(struct.pack('<h',clip(i/rate)) for i in range(int(duration*rate))))
