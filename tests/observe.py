"""Interactive only. Tester clicks the marked swap and then the relocated preview."""
from pathlib import Path
import subprocess
import time
from lab import guide


def main():
    guide.build()
    lab = guide.build(Path(__file__).with_name("Lab.cs"), True)
    with subprocess.Popen([lab]) as app:
        try:
            for _ in range(20):
                time.sleep(.2)
                windows = [w for w in guide.run("windows")
                           if w["title"] == "GhostGuide Lab" and w["front"]]
                if len(windows) == 1:
                    break
            window, = windows
            h = window["window"]

            def export():
                item, = [c for c in guide.run("inspect", h, label="预览")
                         if c["automationId"] == "ExportPreview"]
                return item

            before = export()
            swap, = guide.run("inspect", h, label="交换按钮位置")
            result = guide.run("step", h, swap["target"], "点「交换按钮位置」",
                               "调整布局后要重新辨认两个同名按钮。", "observe",
                               label=swap["name"], box=swap["box"], seconds=90)
            print(result, flush=True)
            assert result["status"] == "needs_review"
            # This independent observation is the evidence, not the click.
            for _ in range(10):
                current = export()
                if current["box"] != before["box"]:
                    break
                time.sleep(.1)
            assert before["box"] != current["box"] and current["target"] == before["target"]
            print("Rechecked", before["box"], current["box"], flush=True)
            result = guide.run("step", h, current["target"], "点绿框中的「预览」",
                               "查看导出效果，确认是否包含列标题。", "appears",
                               "已生成无标题预览", "Text", 90, label="预览", box=current["box"])
            print(result, flush=True)
            assert result["status"] == "verified"
        finally:
            if app.poll() is None:
                app.terminate()


if __name__ == "__main__":
    main()
