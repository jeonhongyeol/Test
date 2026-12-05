"""Structural check after a real Unity Android build. Use apksigner and a device too."""
import sys, zipfile
from pathlib import Path
p=Path(sys.argv[1])
with zipfile.ZipFile(p) as z:
 assert z.testzip() is None
 names=set(z.namelist())
 common={'AndroidManifest.xml','classes.dex','lib/arm64-v8a/libunity.so','lib/arm64-v8a/libil2cpp.so'}
 assert common<=names,common-names
 assert any(n.endswith('global-metadata.dat') for n in names),'IL2CPP metadata missing'
 assert any('assets/bin/Data/' in n for n in names),'Unity content files missing'
print(f'Unity Android ARM64 APK 구조 검증 통과: {p.name} ({p.stat().st_size:,} bytes)')
