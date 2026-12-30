import asyncio
from pathlib import Path
import sys
from mcp import ClientSession, StdioServerParameters
from mcp.client.stdio import stdio_client

async def test():
    server=Path(__file__).resolve().parents[1]/"ghostguide/scripts/server.py"
    params=StdioServerParameters(command=sys.executable,args=[str(server)])
    async with stdio_client(params) as (read,write):
        async with ClientSession(read,write) as client:
            await client.initialize()
            tools=await client.list_tools()
            assert {t.name for t in tools.tools}=={"windows","inspect_window","guide_step"}
            for name,kwargs,expected in [
              ("windows",{},None),
              ("inspect_window",{"window":0},"invalid_window"),
              ("guide_step",dict(window=0,target="wrong",action="A",why="B",expect="observe"),"invalid_window"),
              ("guide_step",dict(window=0,target="wrong",action="A",why="B",expect="observe",name="结果"),"unsupported_target"),
              ("guide_step",dict(window=0,target="wrong",action="A",why="B",expect="observe",preserve_query=True),"unsupported_target"),
              ("inspect_window",dict(window=0,page_only=True,label="杭州",list_peer="湖州"),"invalid_window"),
              ("inspect_window",dict(window=0,page_only=True,label="杭州",list_peer="湖州",row_peer="宁波"),"unsupported_target"),
              ("guide_step",dict(window=0,target="wrong",action="A",why="B",expect="appears",
                                 name="城区",role="Hyperlink",list_peer="湖州",label="杭州"),"invalid_window"),
              ("guide_step",dict(window=0,target="wrong",action="A",why="B",expect="page",
                                 list_peer="湖州",label="杭州",preserve_query=True),"invalid_window"),
              ("guide_step",dict(window=0,target="wrong",action="A",why="B",expect="appears",
                                 name="城区",role="Hyperlink",preserve_query=True),"unsupported_target"),
              ("inspect_window",dict(window=0,page_only=True,label="字典",column_peer="简介"),"invalid_window"),
              ("inspect_window",dict(window=0,page_only=True,label="字典",column_peer="简介",row_peer="首页"),"unsupported_target"),
              ("guide_step",dict(window=0,target="wrong",action="A",why="B",expect="page",column_peer="简介"),"invalid_window"),
              ("guide_step",dict(window=0,target="wrong",action="A",why="B",expect="page",
                                 row_peer="首页",column_peer="简介"),"unsupported_target"),
              ("inspect_window",{"window":0,"page_only":True,"row_peer":"首页"},"missing_condition"),
              ("guide_step",dict(window=0,target="wrong",action="A",why="B",expect="page",
                                 result_label="热点问题",row_peer="首页"),"missing_condition"),
              ("guide_step",dict(window=0,target="wrong",action="A",why="B",expect="page",
                                 role="Text",result_label="热点问题",row_peer="首页"),"invalid_window"),
              ("guide_step",dict(window=0,target="wrong",action="A",why="B",expect="click"),"invalid_step")]:
                response=await client.call_tool(name,kwargs)
                assert not response.is_error, name
                if expected: assert expected in str(response.content), name
                print("PASS",name)

if __name__=="__main__":asyncio.run(test())
