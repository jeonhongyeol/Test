import csv, json, wave, struct, math, re
from pathlib import Path
from datetime import date,timedelta
from collections import Counter
from xml.etree import ElementTree as XML
p=Path(__file__).resolve().parents[1]
a=p/'Assets/Resources'
d=json.loads((a/'Data/Archive.json').read_text(encoding='utf-8'))
cards=d['cards']
assert len(cards)==len({x['card_id'] for x in cards})==280
assert Counter(x['kind'] for x in cards)=={'day_pillar':60,'stem_topic':40,'portrait_motif':36,'today_reading':120,'solar_term_card':24}
assert all(len(x['parts'])>=3 and all(y['copy'].strip() for y in x['parts']) and x['voice_script_ko'] for x in cards)
with (p/'voice_scripts.csv').open(encoding='utf-8-sig') as f:
 voice={r['card_id']:r['voice_script_ko'] for r in csv.DictReader(f)}
 assert voice=={x['card_id']:x['voice_script_ko'] for x in cards}
code=(p/'Assets/Scripts/ShrineData.cs').read_text(encoding='utf-8')
anchor=date(*map(int,re.search(r'Anchor=new DateTime\((\d+),(\d+),(\d+)\)',code).groups()))
pillars={c['ganzhi_index']:c['symbolic_ko'] for c in cards if c['kind']=='day_pillar'}
with (p/'Tests/Fixtures/calendar_qa_day.csv').open(encoding='utf-8-sig') as f:
 rows=list(csv.DictReader(f))
 assert len(rows)==31 and all((date.fromisoformat(r['solar_date'])-anchor).days%60==int(r['ganzhi_index']) and pillars[int(r['ganzhi_index'])]==r['day_ganzhi'] for r in rows)
with (p/'Tests/Fixtures/calendar_qa_lunar_month.csv').open(encoding='utf-8-sig') as f:
 rows=list(csv.DictReader(f))
 assert len(d['months'])==len(rows)==25
 for row,fixture in zip(d['months'],rows):
  assert row['start']==fixture['solar_day_one'] and row['days']==int(fixture['lunar_days'])
  assert row['year']==int(fixture['lunar_year']) and row['month']==int(fixture['lunar_month']) and row['leap']==(fixture['is_leap'].lower()=='true')
  assert row['days'] in (29,30)
lookup={(x['year'],x['month'],x['leap']):x for x in d['months']}
assert lookup[2025,6,True]['start']=='2025-07-25'
assert lookup[2025,6,True]['days']==29
assert lookup[2025,6,False]['start']=='2025-06-25'
assert (date.fromisoformat(lookup[2025,6,True]['start'])+timedelta(days=28)).isoformat()=='2025-08-22'
daily=[r for r in cards if r['kind']=='today_reading']
groups=Counter(c['topic_id'] for c in daily)
assert len(groups)==10 and set(groups.values())=={12}
for topic in [None,*groups]:
 c=[r for r in daily if topic is None or topic==r['topic_id']]
 visible={c[(day*3+choice)%len(c)]['card_id'] for day in range(-42,42) for choice in range(3)}
 assert visible=={r['card_id'] for r in c}
for label in ['Tap','Reveal','Seal','Nightfall']:
 with wave.open(str(a/f'Audio/{label}.wav'),'rb') as w:
  assert w.getframerate()==24000 and w.getnframes()>1000 and w.getnchannels()==1
  signal=struct.unpack('<'+'h'*w.getnframes(),w.readframes(w.getnframes()))
  assert 500<max(signal)<31500 and math.sqrt(sum(x*x for x in signal)/len(signal))>100
root=XML.parse(p/'Assets/Plugins/Android/VoiceQuery.androidlib/AndroidManifest.xml').getroot()
assert root.find('queries/intent/action') is not None and root.find('uses-permission') is None
assert all((a/'Art'/f).stat().st_size>5000 for f in ['Haeon.jpg','Reading.jpg','Portrait.jpg','Season.jpg','Night.jpg'])
try:
 from fontTools.ttLib import TTFont
except ImportError:
 print('Optional glyph check skipped: pip install fonttools')
else:
 visible=''.join(x['title_ko']+x['voice_script_ko']+''.join(y['label']+y['copy'] for y in x['parts'])+str(x.get('symbolic_hanja','')) for x in cards)
 visible+=(p/'Assets/Scripts/ShrineGame.cs').read_text(encoding='utf-8')
 critical={ord(c) for c in visible if '\uac00'<=c<='\ud7a3' or c in '◇›‹'}
 for f in ['Regular','Bold']:
  font=TTFont(a/f'Fonts/{f}.ttf')
  if critical-set(font.getBestCmap()):print('Missing glyphs:',f,''.join(chr(x) for x in sorted(critical-set(font.getBestCmap()))))
  assert critical<=set(font.getBestCmap())
print('PASS: 280 readings, 280 scripts, 31 day + 25 lunar fixtures, 120 daily reachable, 4 non-silent PCM cues, 5 illustrations, Android TTS manifest.')
