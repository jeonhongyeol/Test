"""Regenerate the readymade TTF assets from OFL Noto Sans CJK KR releases if desired."""
from pathlib import Path
from fontTools.ttLib import TTFont
from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.pens.cu2quPen import Cu2QuPen
p=Path(__file__).resolve().parents[1]
r=p/'Assets/Resources'
text=(r/'Data/Archive.json').read_text()
text+=''.join(x.read_text() for x in (p/'Assets/Scripts').glob('*.cs'))
chars=set(map(ord,text+"◇›‹→·—“”‘’"))|set(range(0xAC00,0xD7A4))|set(range(32,127))
for style in ['Regular','Bold']:
 f=TTFont('/usr/share/fonts/opentype/noto/NotoSansCJK-'+style+'.ttc',fontNumber=1)
 original=f.getBestCmap();cmap={k:original[k] for k in chars if k in original}
 gl=['.notdef']+sorted(set(cmap.values())-{'.notdef'})
 fb=FontBuilder(f['head'].unitsPerEm,isTTF=True);fb.setupGlyphOrder(gl);fb.setupCharacterMap(cmap)
 gs=f.getGlyphSet();glyfs={}
 for n in gl:
  q=TTGlyphPen(None);gs[n].draw(Cu2QuPen(q,1.1,reverse_direction=True));glyfs[n]=q.glyph()
 fb.setupGlyf(glyfs);fb.setupHorizontalMetrics({n:f['hmtx'][n] for n in gl});hh=f['hhea']
 fb.setupHorizontalHeader(ascent=hh.ascent,descent=hh.descent)
 fb.setupNameTable({'familyName':'FirstShrine','styleName':style,'psName':'FirstShrine-'+style,'uniqueFontIdentifier':'FirstShrine '+style,'fullName':'FirstShrine '+style})
 fb.setupOS2(sTypoAscender=880,sTypoDescender=-120,usWinAscent=1160,usWinDescent=288);fb.setupPost()
 fb.save(r/'Fonts'/f'{style}.ttf')
