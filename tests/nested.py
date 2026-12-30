"""Three disposable windows. No mouse or keyboard input."""
from pathlib import Path
import subprocess
import time
from lab import guide

def test_nested():
    guide.build()
    exe=guide.build(Path(__file__).with_name('Lab.cs'),True)
    proc=subprocess.Popen([exe,'nested'])
    try:
        for _ in range(20):
            windows={w['title']:w for w in guide.run('windows') if w['title'].startswith('GhostGuide ')}
            if 'GhostGuide Child' in windows:break
            time.sleep(.1)
        child=windows['GhostGuide Child']
        assert child['enabled']
        hits=guide.run('inspect',child['window'],label='取消')
        assert len(hits)==1 and hits[0]['enabled']
        for name in ['GhostGuide Outer','GhostGuide Parent']:
            w=windows[name]
            assert not w['enabled']
            assert guide.run('inspect',w['window'],label='取消')['status']=='blocked_window'
            assert guide.run('step',w['window'],hits[0]['target'],'取消','返回上一层','return',
                             name='GhostGuide Parent',seconds=1,box=hits[0]['box'])['status']=='blocked_window'
        print('PASS nested same-name buttons and disabled ancestors')
    finally:
        if proc.poll() is None:proc.terminate()
        proc.wait(timeout=5)

if __name__=='__main__':test_nested()
