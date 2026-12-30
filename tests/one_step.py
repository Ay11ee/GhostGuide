"""One live test decision. No route, no mouse or keyboard injection."""
import json
import sys
from pathlib import Path
from lab import guide

def main():
    sys.stdout.reconfigure(encoding="utf-8", line_buffering=True)
    w,label,role,expect,why,options=json.loads(Path(sys.argv[1]).read_text(encoding="utf-8-sig"))
    web=options.pop("web",False)
    aid=options.pop("aid","")
    peers={k:v for k,v in options.items() if k.endswith("_peer")}
    rows=guide.run("inspect",w,label=label,page_only=web,**peers)
    if not isinstance(rows,list):
        print(rows)
        return
    hits=[r for r in rows if label in (r["name"],r["caption"]) and r["enabled"]
          and (not role or r["role"]==role) and (not aid or r["automationId"]==aid)
          and r["reachable"] is not False]
    if len(hits)!=1:
        print(label,"candidates",len(hits),[(r["name"],r["role"],r["box"],r["obstruction"]) for r in rows[:6]])
        return
    r=hits[0]
    print(label,r["role"],r["box"],expect)
    result=guide.run("step",w,r["target"],options.pop("action","点击「"+label+"」"),why,
                     expect,seconds=95,label=label,box=r["box"],**options)
    print(result)

if __name__=="__main__":
    main()
