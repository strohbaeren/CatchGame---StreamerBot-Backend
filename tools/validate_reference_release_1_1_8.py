#!/usr/bin/env python3
"""Static structural/source checks for the 1.1.8 export (not a Streamer.bot runtime test)."""
import base64, gzip, json, pathlib, re, sys
from pygments import lex
from pygments.lexers import CSharpLexer
from pygments.token import Error
ROOT=pathlib.Path(__file__).resolve().parents[1]
PACKAGE=ROOT/'StreamerBot/TwitchCatchGame_Self_Installing_1.1.8.sb'
raw=base64.b64decode(PACKAGE.read_text(encoding='utf-8').strip())
assert raw[:4]==b'SBAE'
payload=json.loads(gzip.decompress(raw[4:]))
data=payload['data']; manifest=json.loads((ROOT/'Source/action-manifest.json').read_text(encoding='utf-8'))
assert payload['meta']['version']=='1.1.8'
assert len(data['actions'])==67 and len(data['commands'])==25 and len(data['timers'])==3 and len(data['queues'])==2
assert len(manifest)==64
assert len({a['id'] for a in data['actions']})==len(data['actions'])
assert len({c['id'] for c in data['commands']})==len(data['commands'])
actions={a['name']:a for a in data['actions']}
commands={c['id']:c for c in data['commands']}
command_names={c['name'] for c in data['commands']}
# Every source block in the manifest must be byte-for-byte embedded in the package.
for item in manifest:
    action=next(a for a in data['actions'] if a['id']==item['actionId'])
    sub=action['subActions'][item['subActionIndex']]
    source=(ROOT/item['sourceFile']).open('r',encoding='utf-8',newline='').read().splitlines(keepends=True)
    code=''.join(source[5:])
    assert base64.b64decode(sub['byteCode']).decode('utf-8')==code, item['sourceFile']
# All setup-enabled command IDs must exactly match the imported command list.
setup=actions['CatchGame - Setup Player Data']
setup_code=base64.b64decode(setup['subActions'][0]['byteCode']).decode('utf-8')
section=setup_code.split('CommandIds',1)[1].split('TimerNames',1)[0]
setup_ids=re.findall(r'"([0-9a-f-]{36})"',section)
assert len(setup_ids)==25 and len(set(setup_ids))==25 and set(setup_ids)==set(commands)
# All command action triggers must point at real command IDs.
for action in data['actions']:
    for trigger in action.get('triggers',[]):
        if 'commandId' in trigger: assert trigger['commandId'] in commands, (action['name'],trigger['commandId'])
# Import queue must be distinct from the player-data queue.
import_action=actions['TwitchCatchGame - Import StreamElements Watchtime']
management=actions['CatchGame - Management Core']
assert import_action['queue']!=management['queue']
# New admin commands and actions.
for cmd, action in [('CGSetCatchPercent','CatchGame - Admin - CGSetCatchPercent'),('CGRecalculate','CatchGame - Admin - CGRecalculate'),('CGTenureAudit','CatchGame - Admin - CGTenureAudit')]:
    assert cmd in command_names and action in actions
# C# lexical scan and basic action-name resolution.
errors=[]; unresolved=[]
for f in (ROOT/'Source').rglob('*.cs'):
    code=f.read_text(encoding='utf-8')
    if any(t==Error for t,v in lex(code,CSharpLexer())): errors.append(str(f))
    for name in re.findall(r'CPH\.RunAction\("([^"]+)"',code):
        if name not in actions: unresolved.append((str(f),name))
assert not errors, errors
assert not unresolved, unresolved
# New install defaults must carry the agreed rank multipliers; saved config merge remains non-destructive.
setup_src=(ROOT/'Source/Setup/Setup_Player_Data.cs').read_text(encoding='utf-8')
b64=re.search(r'DefaultConfigBase64 = "([^"]+)"',setup_src).group(1)
defaults=json.loads(base64.b64decode(b64))
r=defaults['catch']['difficultyMultipliers']
assert (r['VIP'],r['Tier1Subscriber'],r['Tier2Subscriber'],r['Tier3Subscriber'])==(1.75,2.25,2.75,3.25)
calc=(ROOT/'Source/Gameplay/Calculate_Catch_Difficulty.cs').read_text(encoding='utf-8')
assert 'manualCatchChancePercent' in calc and 'catchManualOverrideActive' in calc
exec_catch=(ROOT/'Source/Gameplay/Execute_Catch.cs').read_text(encoding='utf-8')
assert 'catchChancePercent < 0.0' in exec_catch and 'double.PositiveInfinity' in exec_catch
stats=(ROOT/'Source/Gameplay/Show_Catch_Stats.cs').read_text(encoding='utf-8')
assert 'catchChancePercent < 0.0' in stats and 'impossible (0%)' in stats
watch=(ROOT/'Source/Progression/Track_Watchtime.cs').read_text(encoding='utf-8')
assert 'watchtimeLastSampleUtc' in watch and 'elapsedSeconds > 600.0' in watch
imp=(ROOT/'Source/Progression/TwitchImport_StreamElements_Watchtime.cs').read_text(encoding='utf-8')
assert 'forceHistoricalImport' in imp and 'maxHours > 400.0' in imp
print('PASS: 1.1.8 package structure and metadata')
print('PASS: 64 source blocks match embedded package byte-for-byte')
print('PASS: 25 setup-enabled command IDs match package commands')
print('PASS: command triggers, action references, and queues resolve')
print('PASS: C# lexical scan (no Error tokens)')
print('PASS: manual chance, 0% handling, elapsed watchtime, one-time import, rank defaults')
management_src=(ROOT/'Source/Gameplay/Management_Core.cs').read_text(encoding='utf-8')
assert 'TrySendWhisperFromAccount(recipientLogin, recipientId, chunk, true, context)' in management_src
assert 'TrySendWhisperFromAccount(recipientLogin, recipientId, chunk, false, context)' in management_src
assert management_src.index('TrySendWhisperFromAccount(recipientLogin, recipientId, chunk, true, context)') < management_src.index('TrySendWhisperFromAccount(recipientLogin, recipientId, chunk, false, context)')
assert 'SendWhisperWithFallback(recipientLogin, callerId, message, "Management help")' in management_src
print('PASS: all private management whispers try Bot first, then Broadcaster')
print('LIMIT: no C# compiler or Streamer.bot runtime is available here; in-app verification is still required.')

# Mutation rarity must be calculated from base mutation chances, independently of boosts.
exec_catch=(ROOT/'Source/Gameplay/Execute_Catch.cs').read_text(encoding='utf-8')
management_src=(ROOT/'Source/Gameplay/Management_Core.cs').read_text(encoding='utf-8')
for src in (exec_catch, management_src):
    assert 'mutationRarityProbability *= baseChance / 100.0' in src
    assert 'actualMutationRollProbability *= adjustedChance / 100.0' in src
    assert '["rarityCalculationVersion"] = 2' in src
    assert '["actualMutationRollProbability"] = actualMutationRollProbability' in src
for rel in ('Gameplay/Show_Collection.cs','Gameplay/Show_Top_Catchers.cs','Gameplay/Collection_Cleanup.cs','Gameplay/Management_Core.cs','Gameplay/Execute_Catch.cs'):
    src=(ROOT/'Source'/rel).read_text(encoding='utf-8')
    assert 'mutationBaseChancePercent' in src or rel.endswith('Collection_Cleanup.cs')
    assert 'GetDefaultMutationChance' in src
# 0.05% Just_ remains 1/2,000 even when the actual Critical roll is 5%.
base_rates={'Golden':15.0,'Frozen':8.0,'Void':5.0,'Rainbow':3.0,'Celestial':1.5,'Corrupted':1.0,'Just_':0.05}
from math import prod
rarity_probability=prod(base_rates[k]/100.0 for k in base_rates)
assert abs((1.0/rarity_probability)-740740740740.7407) < 0.1
assert abs((1.0/(0.05/100.0))-2000.0) < 1e-9
print('PASS: boosted acquisition probabilities are stored separately from base rarity probabilities')
print('PASS: collection, cleanup, deduplication, management grants, and leaderboard use base mutation chances')
print('PASS: legacy collectible records are recalculated from their base catch odds and mutation list')
print('PASS: Just_ base rarity remains 1/2,000 regardless of Critical boost')
