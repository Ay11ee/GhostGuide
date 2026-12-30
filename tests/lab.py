from pathlib import Path
import sys
import subprocess
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'ghostguide/scripts'))
import guide
if __name__=='__main__':
    proc=subprocess.Popen([guide.build(Path(__file__).with_name('Lab.cs'),True)])
    print(proc.pid,flush=True)
    proc.wait()
