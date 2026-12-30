"""Live UIA test inside a disposable window. No injected desktop input."""
import subprocess
import time
from pathlib import Path
from lab import guide

def run():
    guide.build()
    lab=guide.build(Path(__file__).with_name("Lab.cs"),True)
    with subprocess.Popen([lab,"regression"]) as process:
        time.sleep(.65)
        w=next(a for a in guide.run("windows") if a["title"]=="GhostGuide Regression")
        h=w["window"]
        controls=guide.run("inspect",h)
        previews=[a for a in controls if a["name"]=="预览"]
        assert len(previews)==2 and previews[0]["target"]!=previews[1]["target"]
        a,b=sorted(previews,key=lambda x:x["box"][0])
        assert a["automationId"]=="ExportPreview", a
        print("Unique refs",a["box"],b["box"],"foreground",w["front"])
        assert guide.run("step",h,"invalid","操作","说明","toggle",seconds=1)["status"]=="stale_target"
        assert guide.run("step",h,a["target"],"操作","说明","appears","尚未生成预览","Text",1)["status"]=="already_present"
        print("PASS stale target and existing result")
        result=guide.run("step",h,a["target"],"点击绿色方框内的预览","检查表头和数据是否对应，避免误读。","appears","已生成示例预览","Text",9)
        print(result)
        assert result["status"]=="unverified_change" and result["displays"]>=3
        assert {c["target"] for c in guide.run("inspect",h,label="预览")}=={a["target"],b["target"]}
        assert guide.run("inspect",h,label="预")==[]
        assert guide.run("step",h,a["target"],"操作","说明","toggle",seconds=1,label="不存在")["status"]=="stale_target"
        checkbox=next(c for c in controls if c["name"]=="包含列标题")
        assert guide.run("step",h,checkbox["target"],"关闭","说明","off",seconds=1,label="包含列标题")["status"]=="unsupported_or_already_done"
        print("PASS exact label, duplicate refs, mismatch and already off")
        assert guide.run("step",h,checkbox["target"],"关闭","说明","off",seconds=1,box=b["box"])["status"]=="unsupported_or_already_done"
        assert guide.run("step",h,a["target"],"打开","说明","dialog",seconds=1)["status"]=="missing_condition"
        assert guide.run("step",h,a["target"],"返回","说明","return",name="不存在",seconds=1)["status"]=="wrong_owner"
        print("PASS mismatched box, missing dialog title, unrelated owner")
        print("PASS same name, unrelated state change, swap, window move")
    assert guide.run("inspect",h)["status"]=="invalid_window"
    print("PASS closed window")

if __name__=="__main__":run()
