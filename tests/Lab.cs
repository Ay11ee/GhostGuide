using System;
using System.Drawing;
using System.Windows.Forms;

class Lab:Form {
    CheckBox target;
    Button ok,wrong;
    Label result;
    public Lab(){
        Text="GhostGuide Lab";StartPosition=FormStartPosition.CenterScreen;
        ClientSize=new Size(680,440);BackColor=Color.White;Font=new Font("Microsoft YaHei UI",11);
        Controls.Add(new Label{Text="导出清单",Font=new Font(Font,FontStyle.Bold),Bounds=new Rectangle(32,25,610,36)});
        Controls.Add(new Label{Text="选择需要导出的内容，再预览清单。所有操作仅在此窗口内生效。",Bounds=new Rectangle(32,68,620,40)});
        target=new CheckBox{Text="包含列标题",Bounds=new Rectangle(40,120,190,38)};
        var other=new CheckBox{Text="包含行号",Bounds=new Rectangle(300,120,180,38)};
        ok=new Button{Name="ExportPreview",Text="预览",Bounds=new Rectangle(40,206,155,54)};
        wrong=new Button{Name="ExamplePreview",Text="预览",Bounds=new Rectangle(300,206,155,54)};
        result=new Label{Text="尚未生成预览",Bounds=new Rectangle(40,285,550,46)};
        var move=new Button{Text="移动窗口",Bounds=new Rectangle(40,357,160,46)};
        var swap=new Button{Text="交换按钮位置",Bounds=new Rectangle(300,357,180,46)};
        move.Click+=(s,e)=>{Left+=Left>150?-110:110;Top+=Top>150?-80:80;};
        swap.Click+=(s,e)=>{int x=ok.Left;ok.Left=wrong.Left;wrong.Left=x;};
        ok.Click+=(s,e)=>result.Text=target.Checked?"已生成带列标题的预览":"已生成无标题预览";
        wrong.Click+=(s,e)=>result.Text="已生成示例预览";
        Controls.AddRange(new Control[]{target,other,ok,wrong,result,move,swap});
    }
    [STAThread]static void Main(string[] args){
        Application.EnableVisualStyles();
        var lab=new Lab();
        if(args.Length>0&&args[0]=="nested"){
            lab.Text="GhostGuide Outer";
            lab.Shown+=(s,e)=>{
                using(var parent=new Form{Text="GhostGuide Parent"})
                using(var child=new Form{Text="GhostGuide Child"}){
                    foreach(var f in new[]{parent,child})
                        f.Controls.Add(new Button{Text="取消",Dock=DockStyle.Bottom});
                    parent.Shown+=(sender,ev)=>child.ShowDialog(parent);
                    parent.ShowDialog(lab);
                }
                lab.Close();
            };
        }else if(args.Length>0){
            lab.Text="GhostGuide Regression";
            var tick=new Timer{Interval=3300};
            int stage=0;
            tick.Tick+=(s,e)=>{
                tick.Interval=1800;
                switch(++stage){
                    case 1:((Button)lab.Controls[8]).PerformClick();break;
                    case 2:lab.Left+=50;break;
                    case 3:tick.Interval=15000;lab.wrong.PerformClick();break;
                    case 4:tick.Interval=1800;lab.ok.Enabled=false;break;
                    case 5:lab.Close();break;
                }
            };
            lab.Shown+=(s,e)=>tick.Start();
        }
        Application.Run(lab);
    }
}
