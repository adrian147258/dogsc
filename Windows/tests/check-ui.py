"""Static checks only. Rendering, routed input and DPI require verify-parity.ps1."""
import re
from pathlib import Path
from xml.etree import ElementTree as ET

windows = Path(__file__).resolve().parents[1]
view, theme = [ET.parse(windows / name) for name in ['Editor.xaml', 'EditorTheme.xaml']]
x = '{http://schemas.microsoft.com/winfx/2006/xaml}'
names = [node.get(x + 'Name') for node in view.iter() if node.get(x + 'Name')]
assert len(names) == len(set(names)), 'Duplicate editor control name'
keys = {node.get(x + 'Key') for node in theme.iter() if node.get(x + 'Key')}
code = '\n'.join(path.read_text(encoding='utf-8-sig') for path in windows.glob('*.cs'))
lookups = set(re.findall(r'\b(?:Find<[\w.]+>|Bind)\("([^"]+)"', code))
assert not lookups.difference(names), 'Missing named controls ' + str(lookups.difference(names))
resources = set(re.findall(r'\{(?:Dynamic|Static)Resource (\w+)\}', (windows / 'Editor.xaml').read_text(encoding='utf-8')))
assert not resources.difference(keys), 'Missing theme resources ' + str(resources.difference(keys))
for name in ['PreviewQuality', 'TimelineHost', 'Inspector', 'Play', 'Export', 'NewRecording']:
    assert name in names and name in lookups, name
print(f'PASS static: {len(names)} named elements, {len(lookups)} C# lookups, {len(resources)} theme references')
