"""Run with a foreground Word 段落 or Excel 设置单元格格式 dialog, unchanged throughout."""
import sys
from time import perf_counter
from lab import guide

def check(window):
    def active():
        if not any(w['front'] and w['window']==window and w['title'] in ('段落','设置单元格格式')
                   for w in guide.run('windows')):
            raise SystemExit('Keep the test dialog in front')
    active()
    rows=guide.run('inspect',window)
    assert isinstance(rows,list)
    tabs=[r for r in rows if r['role']=='TabItem']
    assert len(tabs)>1 and sum(r['select']=='yes' for r in tabs)==1
    assert all(r['select'] in ('yes','no') for r in tabs)
    labels={r['name'] for r in rows if r['role'] in ('Button','CheckBox','TabItem')}
    assert '取消' in labels
    for name in sorted(labels-{'','关闭','上下文帮助'}):
        active()
        start=perf_counter()
        result=guide.run('inspect',window,label=name)
        expected=[r for r in rows if r['name']==name]
        assert sorted(result,key=lambda r:r['target'])==sorted(expected,key=lambda r:r['target']),name
        print(name,round(perf_counter()-start,3))
    active()
    print('PASS Office lookup parity')

if __name__=='__main__':
    check(int(sys.argv[1]))
