"""Generate matching task captions and offline speech with kokoro-onnx 0.6.1.
Run with a directory holding kokoro-v1.0.int8.onnx and voices-v1.0.bin.
"""
import hashlib, json, re, sys, uuid, wave
from pathlib import Path
import numpy as np
from kokoro_onnx import Kokoro

root = Path(__file__).resolve().parents[1] / 'Assets' / 'Resources'
out = root / 'TaskVoice'
out.mkdir(exist_ok=True)
models = Path(sys.argv[1])
voice = Kokoro(str(models / 'kokoro-v1.0.int8.onnx'), str(models / 'voices-v1.0.bin'))
lines = {
    'coach-welcome': 'Welcome to your first shift. Point at Start mission 1. Squeeze and release the trigger under your index finger.',
    'coach-move': 'Point at clear floor a short distance ahead. Push the right stick forward, then let go to teleport.',
    'coach-walk': 'Gently push the left stick forward to walk a short distance. Release it to stop.',
    'coach-turn': 'Push the right stick sideways once, then let go to turn.',
    'coach-look': 'Turn your head slightly to look left or right.',
    'coach-ready': 'Well done. Press A on the right controller or X on the left to begin. Use it again for your task.',
    'coach-help': 'Press A or X to see and hear your task. Press again to resume.',
    'coach-left': 'Look to your left for the gold arrow. Use the right stick to turn, or turn your head.',
    'coach-right': 'Look to your right for the gold arrow. Use the right stick to turn, or turn your head.',
    'coach-near': 'Move closer to the station. When the pointer turns gold, squeeze and release the trigger.',
    'coach-aim': 'Point at a station button. When the pointer turns gold, squeeze and release the trigger.',
    'coach-done': 'Well done. You inspected, picked, packed and dispatched your first order. Next, meet the deliveries at bay 03.',
    'coach-intact': 'The carton is intact. Select Accept to send it to stock.',
    'coach-split': 'The seam is split. Select Hold to set the carton aside.',
    'unload': 'Go to bay 03 beside Packing. Match the ID on the lorry doors, then go to Goods In.',
    'pick': 'Scan each bin, or grip a pack and release it over the cart.',
    'pick-team': 'Scan the blue bin once for each unit.',
    'basket': 'Choose up to five packs. Move them from the bins to the cart, then select Weigh.',
    'weigh': 'Go to Pack and Weigh. Select Weigh to check the order.',
    'pack': 'Check the scale. Choose Small for up to 1000 g, or Large for anything heavier.',
    'print': 'Grip the label and release it on the carton, or select Print label.',
    'print-team': 'Select Print label on the printer.',
    'load': 'Select Send, or grip the parcel and release it on Send.',
    'load-team': 'Select Send on the conveyor.',
    'transit': 'Follow the conveyor to the far end. Wait for the parcel to arrive.',
    'collect': 'Select Collect at the end of the conveyor. Check the door on the label.',
    'palletize': 'Read the parcel label. Grip the parcel and release it on the matching pallet, or select that pallet.',
    'palletize-team': 'Select the pallet shown on the parcel label.',
    'release': 'Check the loaded parcel and select Dispatch load.',
    'wait': 'Wait for your station to take over.',
    'report': 'Select the walkway you are reporting.',
}
for code in ['A-12','A-21','C-04','C-40','D-08']:
    lines['receive-'+code]=f'Inspect {code} at Goods In. Select Hold for a split seam, or Accept for an intact carton.'
    lines['put-'+code]=f'Store {code} at Stock Control. Scan the matching bin or grip the carton and release it on the bin.'
    lines['put-team-'+code]=f'Store {code} at Stock Control. Scan the matching bin.'
    lines['count-'+code]=f'Count the packs in bin {code} at Stock Control. Select the quantity you see.'
    for n in range(1,6):
        lines[f'pick-{code}-{n}']=f'Pick {n} from {code}.'
for door in ['01','02']:
    lines['door-'+door]=f'Take the parcel to Dispatch and select Hand over at Door {door}.'
    lines['detour-'+door]=f'Return along the belt to Packing. Pass Goods In and turn down the walkway to Door {door}.'
incidents=(root.parent/'Runtime/ShiftIncidents.cs').read_text().split('public string ResponseLabel')[0]
for key,message in re.findall(r'"(\w+)"=>"([^"]+)"', incidents):
    lines['incident-'+key]=message+' Choose a radio response.'
def spoken(value):
    value=re.sub(r'([ACD])-(\d)(\d)',r'\1 \2 \3',value)
    value=value.replace('1000 g','one thousand grams').replace('ID','I D')
    for digit,word in enumerate('zero one two three four five six seven eight nine'.split()):
        value=value.replace(str(digit),' '+word+' ')
    return ' '.join(value.split())
for key,caption in lines.items():
    if '--coach-only' in sys.argv and not key.startswith('coach-'): continue
    samples,rate=voice.create(spoken(caption),voice='bf_emma',lang='en-gb',speed=1.0)
    assert rate==24000 and np.max(abs(samples))>.01
    data=(samples*(27000/np.max(abs(samples)))).astype('<i2')
    with wave.open(str(out/(key+'.wav')),'wb') as f:
        f.setparams((1,2,rate,len(data),'NONE','not compressed'))
        f.writeframes(data.tobytes())
    print(key,len(data)/rate,flush=True)
(out/'lines.json').write_text(json.dumps({'lines':[dict(id=k,text=v) for k,v in lines.items()]},indent=2)+'\n')
for p in [out,*out.glob('*.wav'),out/'lines.json']:
    meta=Path(str(p)+'.meta')
    if meta.exists(): continue
    base=(root/'Radio'/('reader.wav.meta' if p.suffix=='.wav' else 'lines.json.meta')) if p!=out else root/'Radio.meta'
    meta.write_text(re.sub('guid: [a-f0-9]{32}', 'guid: '+uuid.uuid4().hex,base.read_text(),count=1))
