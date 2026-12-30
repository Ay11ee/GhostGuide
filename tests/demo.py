"""Interactive example. Only the learner clicks, even in the demo."""
import subprocess
import time
from pathlib import Path
from lab import guide


def main():
    guide.build()
    app = guide.build(Path(__file__).with_name("Lab.cs"), True)
    if any(w["title"]=="GhostGuide Lab" for w in guide.run("windows")):
        raise SystemExit("请先关闭已有的 GhostGuide Lab 窗口")
    p = subprocess.Popen([app])
    try:
        for _ in range(12):
            time.sleep(.25)
            matches=[w for w in guide.run("windows") if w["title"]=="GhostGuide Lab"]
            if len(matches)==1:
                break
        else:
            raise SystemExit("未找到唯一测试窗口")
        h=matches[0]["window"]
        initial=guide.run("inspect",h)
        real=next(a for a in initial if a["automationId"]=="ExportPreview")
        for label,expect,action,why,name in [
            ("包含列标题","toggle","勾选「包含列标题」","表头说明每列的含义，保留它能让接收者看懂每列数据。",""),
            ("预览","appears","点绿框里的「预览」","预览用来检查导出内容。带列标题的预览会在下方显示确认文字。","已生成带列标题的预览")]:
            controls=guide.run("inspect",h)
            if not isinstance(controls,list):
                raise SystemExit(str(controls))
            options=[a for a in controls if a["name"]==label and
                     (expect!="appears" or a["target"]==real["target"])]
            if not options or (expect=="toggle" and options[0]["toggle"]!="Off"):
                raise SystemExit("测试起点已变，请重新开始")
            target,=options
            result=guide.run("step",h,target["target"],action,why,expect,name,"Text",90)
            print(label,result,flush=True)
            if result["status"]!="verified":
                raise SystemExit(1)
        print("两步均通过。",flush=True)
    finally:
        if p.poll() is None:
            p.terminate()

if __name__=="__main__": main()
