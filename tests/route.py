"""Interactive regression runner. The tester supplies every click."""
import sys,json
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'ghostguide/scripts'))
from guide import run
sys.stdout.reconfigure(encoding="utf-8",line_buffering=True)
h,steps=json.loads(Path(sys.argv[1]).read_text(encoding="utf-8-sig"))
for i,(label,role,kind,why,*args) in enumerate(steps,1):
    label,_,aid=label.partition('#')
    options=args.pop() if args and isinstance(args[-1],dict) else {}
    page_only=kind=='page' or bool(options.get('column_peer') or options.get('row_peer') or options.get('list_peer'))
    rows=run('inspect',h,label=label,page_edits=not label and not aid and role=='Edit',page_only=page_only,
             row_peer=options.get('row_peer',''), column_peer=options.get('column_peer',''), list_peer=options.get('list_peer',''))
    if not isinstance(rows,list):sys.exit(str(rows))
    hits=[a for a in rows if (not aid or a['automationId']==aid) and a['enabled'] and a.get('reachable') is not False and label in (a['name'],a.get('caption')) and a['role']==role]
    if not label and not aid and role=='Edit':
        hits=[a for a in hits if a.get('pageEdit')]
    if len(hits)!=1:sys.exit(f'{label} candidates={len(hits)}')
    a=hits[0]
    print(i,label,role,kind,a['box'])
    if a.get('obstruction'): print('obstruction',a['obstruction'],'visible',a.get('visibleBox'))
    caption=label or '搜索框'
    if len(caption)>24:caption=caption[:23]+'…'
    r=run('step',h,a['target'],f"{i} 点击「{caption}」",why,kind,*args,seconds=110,label=label,box=a['box'],**options)
    print(r)
    if r['status']!='verified':sys.exit(1)
    if options.get('result_label') and not r.get('contentVerified'):sys.exit('Missing content evidence')
    h=r.get('window',h)
