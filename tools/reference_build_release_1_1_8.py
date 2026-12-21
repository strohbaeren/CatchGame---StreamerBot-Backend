#!/usr/bin/env python3
"""Build the 1.1.8 Streamer.bot export from the preserved 1.1.5 package + readable sources."""
import argparse, base64, gzip, json, pathlib, uuid

def main():
    ap=argparse.ArgumentParser()
    ap.add_argument('--baseline',type=pathlib.Path,default=pathlib.Path('StreamerBot/TwitchCatchGame_Self_Installing_1.1.5.sb'))
    ap.add_argument('--output',type=pathlib.Path,default=pathlib.Path('StreamerBot/TwitchCatchGame_Self_Installing_1.1.8.sb'))
    args=ap.parse_args()
    root=pathlib.Path(__file__).resolve().parents[1]
    manifest=json.loads((root/'Source/action-manifest.json').read_text(encoding='utf-8'))
    raw=base64.b64decode(args.baseline.read_text(encoding='utf-8').strip())
    if raw[:4]!=b'SBAE': raise ValueError('Baseline is not a Streamer.bot SBAE export.')
    payload=json.loads(gzip.decompress(raw[4:]))
    data=payload['data']
    payload['meta']['version']='1.1.8'
    payload['meta']['description']='Twitch Catch Game 1.1.8: persistent manual catch chance overrides, safe one-time watchtime recalculation, read-only tenure audit, elapsed-time watchtime tracking, corrected catcher-side mutation traits, and Bot-first/Broadcaster-fallback private management whispers.'
    by_name={a['name']:a for a in data['actions']}
    by_id={a['actionId']:a for a in manifest}

    # Import runs in its own queue so !cgrecalculate can safely await it from the player-data queue.
    import_action=by_name['TwitchCatchGame - Import StreamElements Watchtime']
    import_queue='a95a8c50-8c4e-4b1b-a1a9-1cfc58c39b3d'
    import_action['queue']=import_queue
    if not any(q['id']==import_queue for q in data.get('queues',[])):
        data.setdefault('queues',[]).append({'id':import_queue,'blocking':True,'name':'CatchGame - Historical Import'})
    for item in manifest:
        if item['actionName']==import_action['name']:
            item['queue']=import_queue

    # Add the three 1.1.6 management command definitions and their action wrappers.
    template_action=by_name['CatchGame - Admin - CGSetModTime']
    template_command=next(c for c in data['commands'] if c['name']=='CGSetModTime')
    for item in manifest[-3:]:
        if item['actionName'] in by_name:
            raise ValueError('New action already exists: '+item['actionName'])
        action=json.loads(json.dumps(template_action))
        action['id']=item['actionId']; action['name']=item['actionName']
        action['queue']='29e87492-5dd6-485b-b8ef-d645aa392236'
        action['triggers']=[{'commandId':item['commandId'],'id':item['triggerId'],'type':401,'enabled':True,'exclusions':[]}]
        action['subActions'][0]['id']=str(uuid.uuid4())
        action['subActions'][0]['parentId']=item['actionId']
        data['actions'].append(action)
        cmd=json.loads(json.dumps(template_command))
        cmd['id']=item['commandId']; cmd['name']=item['commandName']; cmd['command']=item['commandText']
        cmd['_uiIwwMNAAL8h4D3YWTFGiJcGDYdb']=item['commandText']
        cmd['enabled']=False; cmd['group']='CatchGame - Management'
        data['commands'].append(cmd)
        by_name[item['actionName']]=action

    # Re-embed every source block from the manifest.
    lookup={(x['actionId'],x['subActionIndex']):x for x in manifest}
    updated=set()
    for action in data['actions']:
        for index,sub in enumerate(action.get('subActions',[])):
            key=(action['id'],index)
            if key not in lookup: continue
            item=lookup[key]
            if item['actionName']!=action['name']:
                raise ValueError('Action name mismatch for '+action['id'])
            source=root/item['sourceFile']
            lines=source.open('r',encoding='utf-8',newline='').read().splitlines(keepends=True)
            if len(lines)<5 or not lines[0].startswith('// Extracted from Streamer.bot'):
                raise ValueError('Invalid extraction header: '+str(source))
            code=''.join(lines[5:])
            sub['byteCode']=base64.b64encode(code.encode('utf-8')).decode('ascii')
            updated.add(key)
    if len(updated)!=len(manifest):
        missing=[x for x in manifest if (x['actionId'],x['subActionIndex']) not in updated]
        raise ValueError('Not all source files were embedded: '+str(missing[:4]))

    # Ensure no duplicate action/command IDs and all three new command IDs are enabled by setup.
    action_ids=[a['id'] for a in data['actions']]
    command_ids=[c['id'] for c in data['commands']]
    if len(action_ids)!=len(set(action_ids)): raise ValueError('Duplicate action IDs')
    if len(command_ids)!=len(set(command_ids)): raise ValueError('Duplicate command IDs')
    package=b'SBAE'+gzip.compress(json.dumps(payload,separators=(',',':'),ensure_ascii=False).encode('utf-8'),compresslevel=9,mtime=0)
    args.output.parent.mkdir(parents=True,exist_ok=True)
    args.output.write_text(base64.b64encode(package).decode('ascii'),encoding='utf-8')
    print('Built',args.output)
    print('Actions:',len(data['actions']),'Commands:',len(data['commands']),'Timers:',len(data['timers']),'Queues:',len(data['queues']),'C# blocks:',len(updated))

if __name__=='__main__': main()
