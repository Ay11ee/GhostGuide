"""Run against a disposable foreground window. Only the tester provides input."""
from pathlib import Path
import sys,time
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'ghostguide/scripts'))
from guide import run
hwnd=int(sys.argv[1])
for i,spec in enumerate(sys.argv[2:],1):
    label,kind,why=spec.split('/')
    start=time.monotonic()
    rows=run('inspect',hwnd,label=label)
    if not isinstance(rows,list):sys.exit(str(rows))
    field='toggle' if kind in ('on','off') else kind
    hits=[a for a in rows if a['enabled'] and a['name']==label and (a['role']=='Button' if kind=='appears' else a.get(field) is not None)]
    if len(hits)!=1:sys.exit(f'{label} candidates={len(hits)}')
    a=hits[0]
    print(i,label,a['box'],a.get(field),round(time.monotonic()-start,2),flush=True)
    verb={'on':'开启','off':'关闭','select':'选择','expand':'展开','appears':'点击'}[kind]
    result=run('step',hwnd,a['target'],f'{i}  {verb}「{label}」',why,kind,name='预览已生成' if kind=='appears' else '',role='Text' if kind=='appears' else '',seconds=120,label=label)
    print(result,flush=True)
    if result['status']!='verified':sys.exit(1)
