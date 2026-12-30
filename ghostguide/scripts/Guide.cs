using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using A=System.Windows.Automation.AutomationElement;
using P=System.Drawing.Point;
using Clock=System.Diagnostics.Stopwatch;

class Request {
    public string row_peer {get;set;}
    public string column_peer {get;set;}
    public string list_peer {get;set;}
    public bool preserve_query {get;set;}
    public bool page_only {get;set;}
    public string result_label {get;set;}
    public bool page_edits {get;set;}
    public int[] box {get;set;}
    public string label {get;set;}
    public string op {get;set;}
    public long window {get;set;}
    public string target {get;set;}
    public string action {get;set;}
    public string why {get;set;}
    public string expect {get;set;}
    public string name {get;set;}
    public string role {get;set;}
    public int seconds {get;set;}
}
static class Win {
    public delegate bool WindowVisitor(IntPtr window,IntPtr unused);
    [DllImport("user32.dll")] public static extern bool EnumWindows(WindowVisitor visit,IntPtr unused);
    [DllImport("user32.dll")] public static extern bool IsHungAppWindow(IntPtr h);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int value,int size);
    public static bool Available(IntPtr h){
        int cloaked;
        return h!=IntPtr.Zero&&IsWindowVisible(h)&&!IsIconic(h)&&
            (DwmGetWindowAttribute(h,14,out cloaked,4)!=0||cloaked==0);
    }
    [DllImport("oleacc.dll")] public static extern int AccessibleObjectFromWindow(IntPtr h,uint id,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out Accessibility.IAccessible obj);
    [DllImport("oleacc.dll")] public static extern int AccessibleChildren(Accessibility.IAccessible obj,int first,int count,[Out,MarshalAs(UnmanagedType.LPArray,SizeParamIndex=2)]object[] children,out int actual);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,StringBuilder s,int n);
    public static string Title(IntPtr h){
        var s=new StringBuilder(1024);GetWindowText(h,s,s.Capacity);return s.ToString();
    }
    [DllImport("winmm.dll")] public static extern uint timeBeginPeriod(uint ms);
    [DllImport("winmm.dll")] public static extern uint timeEndPeriod(uint ms);
    [DllImport("user32.dll")] public static extern bool IsWindowEnabled(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h,int command);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    public static bool Owned(IntPtr child,IntPtr parent){
        uint a,b;
        return parent!=IntPtr.Zero&&GetWindow(child,4)==parent&&
            GetWindowThreadProcessId(child,out a)!=0&&GetWindowThreadProcessId(parent,out b)!=0&&a==b;
    }
    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr dpi);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(P p);
    [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h,int flag);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h,out RectangleNative r);
    [StructLayout(LayoutKind.Sequential)] public struct RectangleNative { public int l,t,r,b; }
    public static Rectangle Bounds(IntPtr h){
        RectangleNative r;GetWindowRect(h,out r);return Rectangle.FromLTRB(r.l,r.t,r.r,r.b);
    }
}
class Overlay:Form {
    public Rectangle hole;
    public string action,why;
    int bodyY;
    public Size MeasureCard(int maxWidth){
        using(var g=CreateGraphics())
        using(var title=new Font("Microsoft YaHei UI",11,FontStyle.Bold))
        using(var body=new Font("Microsoft YaHei UI",10)){
            var flags=TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix;
            int width=Math.Min(maxWidth,(int)(345*g.DpiX/96));
            Size limit=new Size(width-34,1000);
            bodyY=42+TextRenderer.MeasureText(g,action,title,limit,flags).Height+6;
            return new Size(width,bodyY+TextRenderer.MeasureText(g,why,body,limit,flags).Height+16);
        }
    }
    protected override bool ShowWithoutActivation {get{return true;}}
    protected override CreateParams CreateParams {
        get{var c=base.CreateParams;c.ExStyle|=0x080800A0;return c;}
    }
    public Overlay(){
        FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
        AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.Manual;
        DoubleBuffered=true;BackColor=TransparencyKey=Color.Magenta;
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;
        if(action==null){
            using(var p=new Pen(Color.FromArgb(0,63,50),8))g.DrawRectangle(p,hole);
            using(var p=new Pen(Color.FromArgb(28,241,155),4))g.DrawRectangle(p,hole);
            return;
        }
        g.Clear(Color.FromArgb(16,33,42));
        g.FillRectangle(Brushes.MediumSpringGreen,0,0,5,Height);
        using(var title=new Font("Microsoft YaHei UI",11,FontStyle.Bold))
        using(var body=new Font("Microsoft YaHei UI",10)){
            var flags=TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(g,"GhostGuide    /    ESC 结束",body,new Rectangle(16,10,Width-24,28),Color.Aquamarine,flags);
            TextRenderer.DrawText(g,action,title,new Rectangle(16,42,Width-28,bodyY-42),Color.White,flags);
            TextRenderer.DrawText(g,why,body,new Rectangle(16,bodyY,Width-28,Height-bodyY),Color.Gainsboro,flags);
        }
    }
}
class Guide {
    static JavaScriptSerializer json=new JavaScriptSerializer();
    static Request q;
    static IntPtr hwnd;
    static A root,el;
    static string Role(A a){return a.Current.ControlType.ProgrammaticName.Substring(12);}
    static Rectangle Rect(A a){
        var r=a.Current.BoundingRectangle;
        if(r.IsEmpty||r.Width<3||r.Height<3)return Rectangle.Empty;
        return Rectangle.FromLTRB((int)Math.Floor(r.Left),(int)Math.Floor(r.Top),(int)Math.Ceiling(r.Right),(int)Math.Ceiling(r.Bottom));
    }
    static string Ref(A a){
        var v=a.Current;
        var key=String.Join("|",hwnd,v.ProcessId,String.Join(".",a.GetRuntimeId()),v.ControlType.Id,v.AutomationId,v.Name);
        // Reused list rows can keep their label and runtime ID but change destination.
        if(web&&v.ControlType==ControlType.Hyperlink)key+="|"+PageKey(WebAddress(a));
        using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(key)),0,12).Replace("-","");
    }
    static bool Safe(A a){return !a.Current.IsPassword && !a.Current.IsOffscreen && !Rect(a).IsEmpty;}
    // Office SDM exposes hidden tab pages in MSAA. Use it only as an
    // index. A result must also be the live UIA element under its center.
    static Accessibility.IAccessible tabStrip;
    static bool OfficeDialog(){
        return Win.GetWindow(hwnd,4)!=IntPtr.Zero&&
            root.Current.ClassName.StartsWith("bosa_sdm_",StringComparison.OrdinalIgnoreCase);
    }
    static string TabState(A a){
        if(tabStrip==null)return null;
        int selected=0,index=0,match=0,n=tabStrip.accChildCount;
        if(n<1||n>100)return null;
        var bounds=Rect(a);
        string name=a.Current.Name;
        for(int i=1;i<=n;i++){
            int state=Convert.ToInt32(tabStrip.get_accState(i));
            if((state&2)!=0){selected++;index=i;}
            if(tabStrip.get_accName(i)!=name)continue;
            int x,y,w,h;
            tabStrip.accLocation(out x,out y,out w,out h,i);
            if(bounds==new Rectangle(x,y,w,h))match=i;
        }
        return selected!=1||match==0?null:match==index?"yes":"no";
    }
    static List<A> DialogMatches(bool supplement=false){
        if(Win.GetForegroundWindow()!=hwnd||!OfficeDialog())return null;
        try{
            var iid=typeof(Accessibility.IAccessible).GUID;
            Accessibility.IAccessible obj;
            if(Win.AccessibleObjectFromWindow(hwnd,0xfffffffc,ref iid,out obj)!=0||obj==null)return null;
            int count=obj.accChildCount,actual;
            if(count<1||count>1800)return null;
            var children=new object[count];
            if(Win.AccessibleChildren(obj,0,count,children,out actual)!=0||actual!=count)return null;
            var result=new List<A>();
            foreach(var child in children){
                var c=child as Accessibility.IAccessible;
                object id=c==null?child:0;
                c=c??obj;
                if((Convert.ToInt32(c.get_accState(id))&0x20038000)!=0)continue;
                int role=Convert.ToInt32(c.get_accRole(id));
                if(role==60&&c!=obj){
                    tabStrip=c;
                    if(supplement)continue;
                    int n=c.accChildCount;
                    if(n>100)return null;
                    for(int i=1;i<=n;i++){
                        if(c.get_accName(i)!=q.label)continue;
                        int left,top,width,height;
                        c.accLocation(out left,out top,out width,out height,i);
                        var center=new P(left+width/2,top+height/2);
                        if(Win.GetAncestor(Win.WindowFromPoint(center),2)!=hwnd)return null;
                        var tab=A.FromPoint(new System.Windows.Point(center.X,center.Y));
                        if(!Safe(tab)||Role(tab)!="TabItem"||tab.Current.Name!=q.label||
                            tab.Current.ProcessId!=root.Current.ProcessId||TabState(tab)==null)return null;
                        result.Add(tab);
                    }
                    continue;
                }
                if(supplement&&role!=43)continue;
                string label=c.get_accName(id);
                if(String.IsNullOrEmpty(label)||(!supplement&&label!=q.label))continue;
                int x,y,w,h;
                c.accLocation(out x,out y,out w,out h,id);
                var pt=new P(x+w/2,y+h/2);
                if(Win.GetAncestor(Win.WindowFromPoint(pt),2)!=hwnd){if(supplement)continue;return null;}
                var a=A.FromPoint(new System.Windows.Point(pt.X,pt.Y));
                if(!Safe(a)||a.Current.ProcessId!=root.Current.ProcessId||a.Current.Name!=label||
                    Rect(a)!=new Rectangle(x,y,w,h)||!(bool)a.GetCurrentPropertyValue(A.IsControlElementProperty)){
                    if(supplement)continue;
                    return null;
                }
                result.Add(a);
            }
            if((supplement||result.Count==1)&&Win.GetForegroundWindow()==hwnd&&obj.accChildCount==count)return result;
        }catch(COMException){}catch(ElementNotAvailableException){}catch(InvalidCastException){}
        return null;
    }
    // A hosted web view in Office can truncate a single descendants query.
    // Search sibling providers separately, including non-control host panes.
    static IEnumerable<A> Candidates(Condition condition){
        if(!OfficeDialog())return Find(condition);
        if(!String.IsNullOrEmpty(q.label))return DialogMatches()??Find(condition);
        var extra=DialogMatches(true);
        return extra==null?Find(condition):WithButtons(Find(condition),extra);
    }
    static IEnumerable<A> WithButtons(IEnumerable<A> items,List<A> extra){
        var seen=new HashSet<string>();
        foreach(var a in items){
            if(Role(a)=="Button"&&Safe(a))seen.Add(Ref(a));
            yield return a;
        }
        foreach(var a in extra)if(Role(a)=="Button"&&seen.Add(Ref(a)))yield return a;
    }
    static IEnumerable<A> Find(Condition condition){
        // Native owned dialogs do not host the Office ribbon. A single query
        // avoids one cross-process subtree request per dialog child.
        if(Win.GetWindow(hwnd,4)!=IntPtr.Zero){
            foreach(A item in root.FindAll(TreeScope.Descendants,condition))yield return item;
            yield break;
        }
        foreach(A branch in root.FindAll(TreeScope.Children,Condition.TrueCondition)){
            AutomationElementCollection items;
            try{
                var native=new IntPtr(branch.Current.NativeWindowHandle);
                if(native!=IntPtr.Zero&&Win.GetAncestor(native,2)!=hwnd)continue;
                if(native==IntPtr.Zero&&branch.Current.ProcessId!=root.Current.ProcessId)continue;
                if(branch.Current.ClassName=="MsoCommandBarDock"){
                    if(Rect(branch).IsEmpty||branch.Current.IsOffscreen)continue;
                    items=branch.FindAll(TreeScope.Subtree,new AndCondition(condition,new PropertyCondition(A.ProcessIdProperty,root.Current.ProcessId)));
                }else items=branch.FindAll(TreeScope.Subtree,condition);
            }
            catch(ElementNotAvailableException){continue;}
            foreach(A item in items)yield return item;
        }
    }
    static bool InPage(A element){
        var parent=element;
        for(int depth=0;depth<48;depth++){
            parent=TreeWalker.ControlViewWalker.GetParent(parent);
            if(parent==null||Automation.Compare(parent,root))break;
            if(parent.Current.ControlType==ControlType.Document)return true;
        }
        return false;
    }
    static string State(A a,string kind){
        object o;
        if(kind=="focus"){
            var focused=A.FocusedElement;
            return focused!=null&&Automation.Compare(a,focused)?"yes":"no";
        }
        if(kind=="toggle"&&a.TryGetCurrentPattern(TogglePattern.Pattern,out o))return ((TogglePattern)o).Current.ToggleState.ToString();
        if(kind=="select"&&a.TryGetCurrentPattern(SelectionItemPattern.Pattern,out o))return ((SelectionItemPattern)o).Current.IsSelected?"yes":"no";
        if(kind=="select"&&tabStrip!=null&&Role(a)=="TabItem")return TabState(a);
        if(kind=="expand"&&a.TryGetCurrentPattern(ExpandCollapsePattern.Pattern,out o))return ((ExpandCollapsePattern)o).Current.ExpandCollapseState.ToString();
        return null;
    }
    // A browser may expose a private-use icon beside the visible label.
    // Keep the original name in the ref and never normalize result evidence.
    static string Caption(string name){
        var plain=System.Text.RegularExpressions.Regex.Replace(name,@"^[\s\uE000-\uF8FF]+|[\s\uE000-\uF8FF]+$","");
        // AX renders nonbreaking spaces as ordinary spaces. Keep the boundary
        // between words and all punctuation. Never collapse distinct targets.
        return System.Text.RegularExpressions.Regex.Replace(plain,@"[ \t\r\n\u00A0\u202F]+"," ");
    }
    static bool Matches(A a,bool web){
        if(String.IsNullOrEmpty(q.label)||a.Current.Name==q.label)return true;
        if(!web||(Role(a)!="Button"&&Role(a)!="Hyperlink"))return false;
        return !String.IsNullOrWhiteSpace(q.label)&&Caption(a.Current.Name)==q.label;
    }
    static bool web;
    static IEnumerable<A> Documents(){
        return Find(new AndCondition(new PropertyCondition(A.ControlTypeProperty,ControlType.Document),
            new PropertyCondition(A.IsOffscreenProperty,false)));
    }
    static Uri WebAddress(A a){
        object value;
        Uri u;
        if(a.TryGetCurrentPattern(ValuePattern.Pattern,out value)&&
            Uri.TryCreate(((ValuePattern)value).Current.Value,UriKind.Absolute,out u)&&
            u.Scheme=="https"&&u.UserInfo.Length==0)return u;
        return null;
    }
    // Only ignore the navigation attribution parameter. Retain case and all
    // other query values, including duplicate keys, and never log URLs.
    static string PageKey(Uri u){
        if(u==null)return null;
        if(u.Host!="taobao.com"&&!u.Host.EndsWith(".taobao.com",StringComparison.OrdinalIgnoreCase))
            return u.AbsoluteUri;
        var parts=new List<string>();
        foreach(var part in u.Query.Length==0?new string[0]:u.Query.Substring(1).Split('&'))
            if(!part.StartsWith("spm=",StringComparison.Ordinal))parts.Add(part);
        return u.GetLeftPart(UriPartial.Path)+(parts.Count==0?"":"?"+String.Join("&",parts))+u.Fragment;
    }
    // Never disclose raw URLs, parameter names or values. Require the same
    // endpoint and an identical sequence of values for each original key.
    static Dictionary<string,List<string>> Fields(Uri u){
        var result=new Dictionary<string,List<string>>(StringComparer.OrdinalIgnoreCase);
        if(u.Query.Length<=1)return result;
        foreach(string part in u.Query.Substring(1).Split('&')){
            string key=Uri.UnescapeDataString(part.Split('=')[0].Replace("+"," "));
            if(!result.ContainsKey(key))result[key]=new List<string>();
            result[key].Add(part);
        }
        return result;
    }
    static bool PreservesQuery(string current,string destination){
        if(current==null||destination==null)return false;
        var a=new Uri(current);var b=new Uri(destination);
        if(a.GetLeftPart(UriPartial.Path)!=b.GetLeftPart(UriPartial.Path)||a.Fragment!=b.Fragment)return false;
        var after=Fields(b);
        foreach(var pair in Fields(a)){
            List<string> values;
            if(!after.TryGetValue(pair.Key,out values)||values.Count!=pair.Value.Count)return false;
            for(int i=0;i<values.Count;i++)if(pair.Value[i]!=values[i])return false;
        }
        return true;
    }
    static bool Verification(string title,Uri address){
        title=(title??"").Trim();
        if(address!=null&&(address.Host=="taobao.com"||address.Host.EndsWith(".taobao.com",StringComparison.OrdinalIgnoreCase))
            &&address.AbsolutePath.IndexOf("/_____tmd_____/punish",StringComparison.OrdinalIgnoreCase)>=0)return true;
        return System.Text.RegularExpressions.Regex.IsMatch(title,
            @"^(captcha verification|security verification|人机验证|安全验证|滑动验证|访问验证|验证码|验证中心|请完成安全验证)(?:$|[\s\-|_·])",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    }
    // A Chromium tab can temporarily use its complete URL as its title.
    static string PublicTitle(string text){
        int cut=text.IndexOfAny(new[]{'?','#'});
        if(cut<=0)return text;
        string prefix=text.Substring(0,cut);
        if(prefix.Contains("://")||System.Text.RegularExpressions.Regex.IsMatch(prefix,
            @"(?:^|\s)(?:[\w-]+\.)+[a-zA-Z]{2,}(?:[:/]\S*)?$"))return prefix+"…";
        return text;
    }
    static string expectedPage,sourcePage;
    static string slashPage;
    // Some links redirect from /path?x to /path/?x. Only consider this variant
    // for a link with a destination marker absent from the source page.
    static string AddedSlash(string key){
        if(key==null)return null;
        var uri=new Uri(key);
        if(uri.AbsolutePath.EndsWith("/",StringComparison.Ordinal))return null;
        return uri.GetLeftPart(UriPartial.Path)+"/"+uri.Query+uri.Fragment;
    }
    static A outerDocument;
    // Chromium may expose a document shell before it publishes any content.
    // Probe only the accessibility provider. No input or page reload.
    static A RefreshProvider(){
        // Chromium can temporarily detach its document after a navigation.
        // Wake its hit-test provider, but never use the hit as result evidence.
        if(Win.GetForegroundWindow()!=hwnd)return null;
        var r=outerDocument==null?Win.Bounds(hwnd):Rect(outerDocument);
        if(r.IsEmpty)return null;
        var p=new P(r.Left+r.Width/2,r.Top+r.Height/2);
        if(Win.GetAncestor(Win.WindowFromPoint(p),2)!=hwnd)return null;
        var hit=A.FromPoint(new System.Windows.Point(p.X,p.Y));
        root=A.FromHandle(hwnd);
        return hit;
    }
    static bool HasBody(){
        if(outerDocument==null){RefreshProvider();return false;}
        var content=new AndCondition(Automation.ControlViewCondition,
            new NotCondition(new PropertyCondition(A.NameProperty,"")),
            new PropertyCondition(A.IsOffscreenProperty,false),
            new OrCondition(new PropertyCondition(A.ControlTypeProperty,ControlType.Hyperlink),
                new PropertyCondition(A.ControlTypeProperty,ControlType.Text),
                new PropertyCondition(A.ControlTypeProperty,ControlType.Button),
                new PropertyCondition(A.ControlTypeProperty,ControlType.Edit),
                new PropertyCondition(A.ControlTypeProperty,ControlType.ListItem)));
        var first=outerDocument.FindFirst(TreeScope.Descendants,content);
        // An embedded ad can finish loading before the actual page.
        if(first!=null){
            if(Safe(first)&&!String.IsNullOrWhiteSpace(first.Current.Name)&&MainContent(first))return true;
            foreach(A item in outerDocument.FindAll(TreeScope.Descendants,content))
                if(Safe(item)&&!String.IsNullOrWhiteSpace(item.Current.Name)&&MainContent(item))return true;
        }
        RefreshProvider();
        return false;
    }
    static string Page(out bool blocked){
        blocked=false;
        outerDocument=null;
        var bounds=Win.Bounds(hwnd);
        var middle=new P(bounds.Left+bounds.Width/2,bounds.Top+bounds.Height/2);
        string key=null;
        int outerCount=0;
        foreach(var d in Documents()){
            var r=Rect(d);
            if(!r.Contains(middle))continue;
            if(r.Width>=bounds.Width*.75&&r.Height>=bounds.Height*.55&&!InPage(d)){
                outerCount++;
                outerDocument=d;
                var uri=WebAddress(d);
                if(Verification(d.Current.Name,uri))blocked=true;
                key=PageKey(uri);
            }else if(r.Width>=220&&r.Height>=150){
                var title=d.Current.Name??"";
                if(Verification(title,null)||title.Contains("登录")||title.Contains("安全验证")||title.Contains("验证码")||
                    title.IndexOf("sign in",StringComparison.OrdinalIgnoreCase)>=0)blocked=true;
            }
        }
        if(outerCount!=1)outerDocument=null;
        return outerCount==1?key:null;
    }
    static bool MainContent(A item){
        if(outerDocument==null)return false;
        var a=item;
        for(int depth=0;depth<48;depth++){
            a=TreeWalker.ControlViewWalker.GetParent(a);
            if(a==null||Automation.Compare(a,root))return false;
            if(a.Current.ControlType==ControlType.Document)return Automation.Compare(a,outerDocument);
        }
        return false;
    }
    static A UniqueContent(string label,string role){
        if(outerDocument==null)return null;
        var condition=new AndCondition(Automation.ControlViewCondition,
            new PropertyCondition(A.NameProperty,label),new PropertyCondition(A.IsOffscreenProperty,false));
        A result=null;
        foreach(A a in outerDocument.FindAll(TreeScope.Descendants,condition)){
            if(!Safe(a)||Role(a)!=role||!a.Current.IsEnabled||!MainContent(a)||!CenterHit(a))continue;
            if(result!=null)return null;
            result=a;
        }
        return result;
    }
    static A peer,sourceDocument;
    static bool ScopedReveal(){return peer!=null&&q.expect=="appears";}
    static bool Observing(){return q.expect=="observe";}
    static bool WatchNavigation(){return q.expect=="page"||ScopedReveal();}
    static string peerId;
    static A LinkGroup(A link){
        var parent=TreeWalker.ControlViewWalker.GetParent(link);
        if(parent!=null&&Role(parent)=="ListItem")parent=TreeWalker.ControlViewWalker.GetParent(parent);
        if(parent==null)return null;
        var type=Role(parent);
        return type=="List"||type=="ToolBar"||type=="Group"?parent:null;
    }
    static bool DistinctBoxes(Rectangle a,Rectangle b){
        if(Math.Min(Math.Min(a.Width,b.Width),Math.Min(a.Height,b.Height))<3)return false;
        var common=Rectangle.Intersect(a,b);
        // Fractional DPI rounding may add one pixel on each side.
        return common.IsEmpty||((common.Width<=2&&common.Width*5<=Math.Min(a.Width,b.Width))||
            (common.Height<=2&&common.Height*5<=Math.Min(a.Height,b.Height)));
    }
    static bool SameRow(Rectangle a,Rectangle b){
        if(!DistinctBoxes(a,b))return false;
        int overlap=Math.Min(a.Bottom,b.Bottom)-Math.Max(a.Top,b.Top);
        return overlap*4>=3*Math.Max(a.Height,b.Height);
    }
    static bool SameColumn(Rectangle a,Rectangle b){
        // UIA rounds both outer edges of adjacent rows outwards.
        if(a.Width<3||b.Width<3||a.Height<3||b.Height<3)return false;
        int overlapY=Math.Min(a.Bottom,b.Bottom)-Math.Max(a.Top,b.Top);
        int overlapX=Math.Min(a.Right,b.Right)-Math.Max(a.Left,b.Left);
        return overlapY<=2&&overlapX*4>=3*Math.Max(a.Width,b.Width)
            &&Math.Abs(a.Left-b.Left)<=Math.Max(3,Math.Min(a.Width,b.Width)/10);
    }
    static bool ColumnMode(){return !String.IsNullOrEmpty(q.column_peer);}
    static bool ListMode(){return !String.IsNullOrEmpty(q.list_peer);}
    static bool PeerMatches(A link){
        if(peer==null)return true;
        if(Role(link)!="Hyperlink"||!Safe(peer)||
            !peer.Current.IsEnabled||Ref(peer)!=peerId||!CenterHit(peer))return false;
        var targetBox=Rect(link);
        var peerBox=Rect(peer);
        if(ListMode()){
            if(!MainContent(link)||!DistinctBoxes(targetBox,peerBox))return false;
        }else if(!(ColumnMode()?SameColumn(targetBox,peerBox):SameRow(targetBox,peerBox)))return false;
        var a=LinkGroup(link);
        var b=LinkGroup(peer);
        return a!=null&&b!=null&&Automation.Compare(a,b)&&(!ListMode()||Role(a)=="List");
    }
    static string TargetId(A a){
        return peer==null?Ref(a):Ref(a)+(ListMode()?".list.":ColumnMode()?".col.":".")+peerId;
    }
    static bool Modal(){
        bool blocked;
        Page(out blocked);
        return blocked;
    }
    static bool Appeared(){
        if(peer!=null)return UniqueContent(q.name,q.role)!=null;
        var cond=new AndCondition(new PropertyCondition(A.NameProperty,q.name),new PropertyCondition(A.IsOffscreenProperty,false));
        int n=0;
        foreach(A a in Find(cond))if(Safe(a)&&Role(a)==q.role&&(!web||CenterHit(a)))n++;
        return n==1;
    }
    static object Run(){
        var list=new List<object>();
        if(q.op=="windows"){
            var front=Win.GetForegroundWindow();
            // Query native captions without asking unrelated UIA providers to respond.
            Win.EnumWindows(delegate(IntPtr h,IntPtr unused){
                if(!Win.Available(h))return true;
                string title=PublicTitle(Win.Title(h));
                if(title.Length>0&&title!="Program Manager")
                    list.Add(new{window=h.ToInt64(),title=title,front=h==front,
                        enabled=Win.IsWindowEnabled(h)&&!Win.IsHungAppWindow(h)});
                return true;
            },IntPtr.Zero);
            return list;
        }
        hwnd=new IntPtr(q.window);
        if(hwnd==IntPtr.Zero||Win.GetAncestor(hwnd,2)!=hwnd||!Win.IsWindowVisible(hwnd)||Win.IsIconic(hwnd))return new{status="invalid_window"};
        if(!Win.Available(hwnd)||!Win.IsWindowEnabled(hwnd)||Win.IsHungAppWindow(hwnd))return new{status="blocked_window"};
        root=A.FromHandle(hwnd);
        int seen=0;
        Condition filter=new AndCondition(Automation.ControlViewCondition,new PropertyCondition(A.IsOffscreenProperty,false));
        web=root.Current.ClassName.StartsWith("Chrome_WidgetWin",StringComparison.Ordinal);
        bool covered=web&&Modal();
        if(q.page_only&&(!web||q.op!="inspect"||String.IsNullOrWhiteSpace(q.label)))
            return new{status="unsupported_target"};
        if(covered&&(q.page_only||q.page_edits||q.expect=="page"||Observing()||
            (outerDocument!=null&&Verification(outerDocument.Current.Name,WebAddress(outerDocument)))))
            return new{status="blocked_page"};
        if(q.page_only&&Win.GetForegroundWindow()!=hwnd)return new{status="not_foreground"};
        if(q.page_only&&!HasBody())return new{status="page_unavailable"};
        string currentKey=q.page_only?PageKey(WebAddress(outerDocument)):null;
        if(!String.IsNullOrEmpty(q.row_peer)||ColumnMode()||ListMode()){
            var contextName=ListMode()?q.list_peer:ColumnMode()?q.column_peer:q.row_peer;
            if(!web||String.IsNullOrWhiteSpace(q.label)||q.label==contextName||
               ((ColumnMode()?1:0)+(ListMode()?1:0)+(String.IsNullOrEmpty(q.row_peer)?0:1)!=1)||
               !(q.page_only||q.expect=="page"||q.expect=="appears"||Observing()))return new{status="unsupported_target"};
            if(outerDocument==null)return new{status="page_unavailable"};
            peer=UniqueContent(contextName,"Hyperlink");
            if(peer==null)return new{status="unverified_peer"};
            peerId=Ref(peer);
        }
        if(q.page_edits){
            if(!web||q.op!="inspect")return new{status="unsupported_window"};
            filter=new AndCondition(filter,new PropertyCondition(A.ControlTypeProperty,ControlType.Edit));
        }
        if(!String.IsNullOrEmpty(q.label)){
            Condition names=new PropertyCondition(A.NameProperty,q.label);
            if(web)names=new OrCondition(names,new PropertyCondition(A.ControlTypeProperty,ControlType.Button),
                new PropertyCondition(A.ControlTypeProperty,ControlType.Hyperlink));
            filter=new AndCondition(filter,names);
        }
        if(q.op=="step"&&q.box!=null&&q.box.Length==4&&Win.GetForegroundWindow()==hwnd){
            var hint=new Rectangle(q.box[0],q.box[1],q.box[2],q.box[3]);
            var pt=new P(hint.Left+hint.Width/2,hint.Top+hint.Height/2);
            if(Win.GetAncestor(Win.WindowFromPoint(pt),2)==hwnd){
                var live=A.FromPoint(new System.Windows.Point(pt.X,pt.Y));
                if(Safe(live)&&Rect(live)==hint&&TargetId(live)==q.target&&PeerMatches(live)&&
                    Matches(live,web))el=live;
            }
        }
        if(el!=null&&q.expect=="select"&&Role(el)=="TabItem"&&OfficeDialog())DialogMatches(true);
        if(el==null)foreach(A a in Candidates(filter)){
            if(++seen>1800) return new{status="too_many_controls"};
            try{
                if(!Safe(a)||!Matches(a,web))continue;
                if(q.page_only&&!MainContent(a))continue;
                if(!PeerMatches(a))continue;
                string id=TargetId(a);
                if(q.op=="inspect"){
                    string text=a.Current.Name,role=Role(a);
                    if(role=="Edit"||role=="Document")text="";
                    if(web&&(role=="TabItem"||role=="Window"||role=="Pane"))text=PublicTitle(text);
                    if(text.Length>96)text=text.Substring(0,96);
                    var b=Rect(a);
                    bool pageEdit=web&&role=="Edit"&&InPage(a);
                    if(q.page_edits&&!pageEdit)continue;
                    bool? reachable=null;
                    string obstruction=null;
                    Rectangle exposed=Rectangle.Empty;
                    if(web&&Win.GetForegroundWindow()==hwnd&&(q.page_edits||!String.IsNullOrEmpty(q.label))){
                        reachable=!(covered&&InPage(a))&&CenterHit(a);
                        if(reachable==false&&!covered){
                            obstruction=Obstruction(b);
                            if(q.page_only&&role=="Hyperlink"&&obstruction=="tooltip"){
                                exposed=ExposedLink(a,b);
                                reachable=!exposed.IsEmpty;
                            }
                        }
                    }
                    bool pageLink=q.page_only&&role=="Hyperlink";
                    var destination=pageLink?PageKey(WebAddress(a)):null;
                    var group=pageLink?LinkGroup(a):null;
                    list.Add(new{target=id,name=text,caption=web&&(role=="Button"||role=="Hyperlink")?Caption(text):text,role=role,automationId=a.Current.AutomationId,enabled=a.Current.IsEnabled,reachable=reachable,
                        pageEdit=pageEdit,obstruction=obstruction,
                        linkGroup=group==null?null:Role(group)+"."+Ref(group),
                        differentPage=destination==null||currentKey==null?null:(bool?)(destination!=currentKey),
                        preservesQuery=pageLink?(bool?)PreservesQuery(currentKey,destination):null,
                        visibleBox=exposed.IsEmpty?null:new[]{exposed.X,exposed.Y,exposed.Width,exposed.Height},
                        box=new[]{b.X,b.Y,b.Width,b.Height},toggle=State(a,"toggle"),select=State(a,"select"),expand=State(a,"expand")});
                }else if(id==q.target){
                    if(el!=null)return new{status="ambiguous"};
                    el=a;
                }
            }catch(ElementNotAvailableException){}
        }
        if(!Win.IsWindowEnabled(hwnd)||!Win.Available(hwnd))return new{status="blocked_window"};
        // Chromium sometimes retains the pre-scroll tree until asked for a
        // fresh hit. No coordinates from the probe are returned as a target.
        if(q.op=="inspect"){
            if(q.page_only&&list.Count==0)RefreshProvider();
            return list;
        }
        if(q.op!="step"||el==null||!el.Current.IsEnabled)return new{status="stale_target"};
        if(covered&&InPage(el))return new{status="blocked_page"};
        if(Observing()){
            // A known control can reveal an unknown menu. Do not claim any
            // outcome for its click, or turn a broad container into a target.
            if(!String.IsNullOrEmpty(q.name)||!String.IsNullOrEmpty(q.role)||
               !String.IsNullOrEmpty(q.result_label)||q.preserve_query)return new{status="unsupported_target"};
            switch(Role(el)){
                case "Button":case "Hyperlink":case "MenuItem":case "TabItem":
                case "SplitButton":case "ComboBox":case "TreeItem":case "ListItem":
                case "RadioButton":case "CheckBox":break;
                default:return new{status="unsupported_target"};
            }
            if(Win.GetForegroundWindow()!=hwnd){
                menuPopup=Win.GetForegroundWindow();
                if(!RibbonItem(el))return new{status="not_foreground"};
            }
        }else if(q.expect=="page"){
            if(String.IsNullOrWhiteSpace(q.result_label)!=String.IsNullOrWhiteSpace(q.role))
                return new{status="missing_condition"};
            if(!web||!InPage(el)||Win.GetForegroundWindow()!=hwnd)
                return new{status="unsupported_target"};
            bool blocked;
            sourcePage=Page(out blocked);
            if(blocked)return new{status="blocked_page"};
            if(Role(el)=="Hyperlink")expectedPage=PageKey(WebAddress(el));
            else if((Role(el)=="Text"||Role(el)=="ListItem"||Role(el)=="Button"||Role(el)=="TabItem")
                &&sourcePage!=null&&!String.IsNullOrEmpty(q.name)&&q.name.StartsWith("/",StringComparison.Ordinal)
                &&!q.name.StartsWith("//",StringComparison.Ordinal)&&q.name.IndexOfAny(new[]{'\\','?','#'})<0){
                Uri required;
                var origin=new Uri(sourcePage).GetLeftPart(UriPartial.Authority);
                if(Uri.TryCreate(origin+q.name,UriKind.Absolute,out required)&&required.GetLeftPart(UriPartial.Authority)==origin)
                    expectedPage=PageKey(required);
            }
            if(expectedPage==null||sourcePage==null||sourcePage==expectedPage)return new{status="unsupported_target"};
            if(q.preserve_query&&!PreservesQuery(sourcePage,expectedPage))return new{status="filter_conflict"};
            if(Role(el)=="Hyperlink"&&!String.IsNullOrWhiteSpace(q.result_label)&&
                outerDocument.FindFirst(TreeScope.Descendants,new PropertyCondition(A.NameProperty,q.result_label))==null){
                slashPage=AddedSlash(expectedPage);
                if(q.preserve_query)slashPage=null;
                if(slashPage==sourcePage)slashPage=null;
            }
        }else if(Crossing()){
            if(String.IsNullOrWhiteSpace(q.name))return new{status="missing_condition"};
            if(q.expect=="return"){
                owner=Win.GetWindow(hwnd,4);
                if(!Win.Owned(hwnd,owner)||Win.Title(owner)!=q.name)return new{status="wrong_owner"};
            }else{
                if(q.expect=="replace"){
                    owner=Win.GetWindow(hwnd,4);
                    if(!Win.Owned(hwnd,owner)||Win.IsWindowEnabled(owner))return new{status="wrong_owner"};
                }
                var visited=new HashSet<IntPtr>();
                for(var h=Win.GetWindow(hwnd,0);h!=IntPtr.Zero;h=Win.GetWindow(h,2)){
                    if(!visited.Add(h)||visited.Count>8192)return new{status="unverified_window"};
                    if(Win.Owned(h,q.expect=="replace"?owner:hwnd)&&Win.IsWindowVisible(h))prior.Add(h);
                }
            }
        }else if(q.expect=="appears"){
            if(String.IsNullOrWhiteSpace(q.name)||String.IsNullOrWhiteSpace(q.role))return new{status="missing_condition"};
            if(peer!=null){
                sourcePage=PageKey(WebAddress(outerDocument));
                if(sourcePage==null||!MainContent(el))return new{status="unsupported_target"};
                sourceDocument=outerDocument;
            }
            foreach(A existing in Find(new AndCondition(new PropertyCondition(A.NameProperty,q.name),new PropertyCondition(A.IsOffscreenProperty,false))))
                if(Safe(existing)&&Role(existing)==q.role)return new{status="already_present"};
        }else{
            initial=State(el,Kind());
            if(Desired()!=null&&(initial==Desired()||initial=="Indeterminate"))return new{status="unsupported_or_already_done"};
            if(initial==null||initial=="yes"||initial=="LeafNode"||
                (Kind()=="expand"&&initial!=(q.expect=="collapse"?"Expanded":"Collapsed")))return new{status="unsupported_or_already_done"};
        }
        using(var guard=new Mutex(false,@"Local\GhostGuide.SingleStep")){
            try{if(!guard.WaitOne(0))return new{status="busy"};}catch(AbandonedMutexException){}
            try{return Walk();}finally{guard.ReleaseMutex();}
        }
    }
    static string initial;
    static string Desired(){return q.expect=="on"?"On":q.expect=="off"?"Off":null;}
    static string Kind(){return Desired()!=null?"toggle":q.expect=="collapse"?"expand":q.expect;}
    static IntPtr owner;
    static HashSet<IntPtr> prior=new HashSet<IntPtr>();
    static bool Crossing(){return q.expect=="dialog"||q.expect=="return"||q.expect=="replace";}
    static bool Related(IntPtr h){
        if(q.expect=="replace")return h==owner||Win.Owned(h,owner);
        return q.expect=="dialog"?Win.Owned(h,hwnd):h==owner;
    }
    static bool Destination(IntPtr h){
        if(h==hwnd||!Win.Available(h)||!Win.IsWindowEnabled(h))return false;
        if(q.expect=="dialog"){
            if(prior.Contains(h)||!Win.Owned(h,hwnd))return false;
        }else if(q.expect=="replace"){
            if(prior.Contains(h)||!Win.Owned(h,owner)||Win.IsWindowVisible(hwnd)||
               !Win.Available(owner)||Win.IsWindowEnabled(owner))return false;
        }else if(h!=owner||Win.IsWindowVisible(hwnd))return false;
        return Win.Title(h)==q.name;
    }
    static string Obstruction(Rectangle r){
        if(!Win.Bounds(hwnd).Contains(r))return "clipped";
        var p=new P(r.Left+r.Width/2,r.Top+r.Height/2);
        var h=Win.GetAncestor(Win.WindowFromPoint(p),2);
        if(h==hwnd)return "overlap";
        uint pid,other;
        if(h!=IntPtr.Zero&&Win.GetWindowThreadProcessId(h,out other)!=0&&
            Win.GetWindowThreadProcessId(hwnd,out pid)!=0&&pid==other){
            var popup=A.FromHandle(h);
            if(popup!=null&&(Role(popup)=="ToolTip"||popup.FindFirst(TreeScope.Descendants,
                new PropertyCondition(A.ControlTypeProperty,ControlType.ToolTip))!=null))return "tooltip";
            return "popup";
        }
        return "other_window";
    }
    static Rectangle Uncovered(Rectangle r,Rectangle tooltip){
        var clip=Rectangle.Intersect(r,tooltip);
        if(clip.IsEmpty||!clip.Contains(r.Left+r.Width/2,r.Top+r.Height/2))return Rectangle.Empty;
        var best=Rectangle.Empty;
        foreach(var part in new[]{
            Rectangle.FromLTRB(r.Left,r.Top,clip.Left-5,r.Bottom),
            Rectangle.FromLTRB(clip.Right+5,r.Top,r.Right,r.Bottom),
            Rectangle.FromLTRB(r.Left,r.Top,r.Right,clip.Top-5),
            Rectangle.FromLTRB(r.Left,clip.Bottom+5,r.Right,r.Bottom)}){
            if(part.Width<30||part.Height<18||part.Width*part.Height*3<r.Width*r.Height)continue;
            if(part.Width*part.Height>best.Width*best.Height)best=part;
        }
        return best;
    }
    static Rectangle ExposedLink(A link,Rectangle r){
        var p=new P(r.Left+r.Width/2,r.Top+r.Height/2);
        var popup=Win.GetAncestor(Win.WindowFromPoint(p),2);
        if(popup==hwnd||popup==IntPtr.Zero||Obstruction(r)!="tooltip")return Rectangle.Empty;
        var part=Uncovered(r,Win.Bounds(popup));
        if(part.IsEmpty)return Rectangle.Empty;
        foreach(int x in new[]{1,2,3})
            if(!Hits(r,new P(part.Left+part.Width*x/4,part.Top+part.Height/2),link))return Rectangle.Empty;
        return Win.GetAncestor(Win.WindowFromPoint(p),2)==popup&&Rect(link)==r?part:Rectangle.Empty;
    }
    static bool CenterHit(A target){
        var r=Rect(target);
        return !r.IsEmpty&&Win.Bounds(hwnd).Contains(r)&&Hits(r,new P(r.Left+r.Width/2,r.Top+r.Height/2),target);
    }
    static bool Placeholder(A hit,A target){
        if(hit.Current.ControlType==ControlType.Document)return true;
        if(hit.Current.ControlType==ControlType.List&&target.Current.ControlType==ControlType.Hyperlink)return true;
        if(hit.Current.ControlType!=ControlType.ListItem||target.Current.ControlType!=ControlType.Hyperlink)return false;
        var parent=TreeWalker.ControlViewWalker.GetParent(target);
        return parent!=null&&Automation.Compare(parent,hit);
    }
    static bool Hits(Rectangle r,P pt,A target=null){
        if(!r.Contains(pt)||Win.GetAncestor(Win.WindowFromPoint(pt),2)!=hwnd)return false;
        var a=A.FromPoint(new System.Windows.Point(pt.X,pt.Y));
        // Chromium can answer the first hit test with a document or list parent
        // while resolving the actual node. Retry only that placeholder, never
        // a different actionable control, and never move the probe point.
        for(int retry=0;web&&retry<3&&a!=null&&Placeholder(a,target??el);retry++){
            Thread.Sleep(30);
            if(Win.GetForegroundWindow()!=hwnd||Win.GetAncestor(Win.WindowFromPoint(pt),2)!=hwnd||
                Rect(target??el)!=r)return false;
            a=A.FromPoint(new System.Windows.Point(pt.X,pt.Y));
        }
        for(int i=0;i<10&&a!=null;i++){
            if(Automation.Compare(a,target??el))return true;
            a=TreeWalker.ControlViewWalker.GetParent(a);
        }
        return false;
    }
    static Rectangle clippedLink,originalLink;
    // Office exposes a drop-down twice: as children of the dialog combo and
    // as a separate SDM popup with different runtime IDs. Only for observe,
    // bind the visible item by both providers and the live parent geometry.
    static IntPtr listPopup;
    // Office ribbon galleries take foreground without a titled app window.
    // The Win32 popup, the open control and the UIA menu must agree.
    static IntPtr menuPopup;
    static bool ActiveFrame(){return Win.GetForegroundWindow()==(menuPopup==IntPtr.Zero?hwnd:menuPopup);}
    static bool RibbonSurface(IntPtr h){
        if(h==IntPtr.Zero||h!=Win.GetForegroundWindow()||!Win.Owned(h,hwnd)||
           !Win.IsWindowVisible(h)||!Win.IsWindowEnabled(hwnd))return false;
        var popup=A.FromHandle(h);
        return popup!=null&&Role(popup)=="Menu"&&popup.Current.ClassName=="Net UI Tool Window";
    }
    static bool ExpandedMenu(IntPtr h){
        if(!RibbonSurface(h)||TargetId(el)!=q.target||State(el,"expand")!="Expanded")return false;
        foreach(A m in el.FindAll(TreeScope.Descendants,new PropertyCondition(A.ControlTypeProperty,ControlType.Menu)))
            if(Safe(m)&&Rect(m)==Win.Bounds(h)&&m.Current.ProcessId==el.Current.ProcessId)return true;
        return false;
    }
    static bool RibbonItem(A item){
        if(!RibbonSurface(menuPopup)||(Role(item)!="ListItem"&&Role(item)!="MenuItem"&&Role(item)!="Button"))return false;
        var r=Rect(item);
        var bounds=Win.Bounds(menuPopup);
        if(!bounds.Contains(r)||r==bounds||r.Height<6||r.Width<8||String.IsNullOrWhiteSpace(item.Current.Name))return false;
        foreach(int n in new[]{1,2,3}){
            var p=new P(r.Left+r.Width*n/4,r.Top+r.Height/2);
            if(Win.GetAncestor(Win.WindowFromPoint(p),2)!=menuPopup)return false;
        }
        A menu=null,parent=TreeWalker.ControlViewWalker.GetParent(item);
        for(int n=0;parent!=null&&n<8;n++,parent=TreeWalker.ControlViewWalker.GetParent(parent)){
            if(Role(parent)=="Menu"&&Rect(parent)==bounds)menu=parent;
            if(menu!=null&&State(parent,"expand")=="Expanded"&&Role(parent)!="Menu")break;
        }
        if(menu==null||parent==null||State(parent,"expand")!="Expanded"||Role(parent)=="Menu")return false;
        int matches=0;
        var types=new OrCondition(new PropertyCondition(A.ControlTypeProperty,ControlType.MenuItem),
            new PropertyCondition(A.ControlTypeProperty,ControlType.ListItem),new PropertyCondition(A.ControlTypeProperty,ControlType.Button));
        foreach(A leaf in menu.FindAll(TreeScope.Descendants,types)){
            if(!Safe(leaf)||!Rect(leaf).IntersectsWith(r))continue;
            if(Automation.Compare(leaf,item)&&Rect(leaf)==r)matches++;
            else if(!DistinctBoxes(r,Rect(leaf)))return false;
        }
        return matches==1&&ActiveFrame();
    }
    static bool AtCombo(Rectangle combo,Rectangle list,Rectangle row){
        return combo.Width>0&&combo.Height>0&&row.Width>=8&&row.Height>=5&&
            list.Contains(row)&&Math.Abs(combo.Left-list.Left)<=4&&
            (Math.Abs(combo.Bottom-list.Top)<=4||Math.Abs(combo.Top-list.Bottom)<=4);
    }
    static bool OfficeRow(A item,out IntPtr popup){
        popup=IntPtr.Zero;
        if(Role(item)!="ListItem"||!Safe(item)||!OfficeDialog()||Win.GetForegroundWindow()!=hwnd)return false;
        var combo=TreeWalker.ControlViewWalker.GetParent(item);
        if(combo==null||Role(combo)!="ComboBox"||!Safe(combo)||!combo.Current.IsEnabled)return false;
        var row=Rect(item);
        var pt=new P(row.Left+row.Width/2,row.Top+row.Height/2);
        var h=Win.GetAncestor(Win.WindowFromPoint(pt),2);
        uint p1,p2;
        if(h==IntPtr.Zero||h==hwnd||!Win.IsWindowVisible(h)||
           Win.GetWindowThreadProcessId(h,out p1)!=Win.GetWindowThreadProcessId(hwnd,out p2)||
           p1!=p2||p1==0||!AtCombo(Rect(combo),Win.Bounds(h),row))return false;
        var surface=A.FromHandle(h);
        if(surface==null||!surface.Current.ClassName.StartsWith("_sdm_",StringComparison.OrdinalIgnoreCase))return false;
        var hit=A.FromPoint(new System.Windows.Point(pt.X,pt.Y));
        if(hit==null||!Safe(hit)||!hit.Current.IsEnabled||hit.Current.ProcessId!=item.Current.ProcessId||
           Role(hit)!="ListItem"||String.IsNullOrWhiteSpace(item.Current.Name)||
           hit.Current.Name!=item.Current.Name||Rect(hit)!=row)return false;
        popup=h;
        return true;
    }
    static bool ComboOpen(){
        if(State(el,"expand")=="Expanded")return true;
        if(!OfficeDialog())return false;
        // A combo obtained before expansion can keep its old empty child list.
        // Probe the live surface next to it, then bind the row to a fresh combo.
        var box=Rect(el);
        foreach(int y in new[]{box.Bottom+10,box.Top-10}){
            var pt=new P(box.Left+box.Width/2,y);
            var h=Win.GetAncestor(Win.WindowFromPoint(pt),2);
            if(h==hwnd||h==IntPtr.Zero||!AtCombo(box,Win.Bounds(h),new Rectangle(pt.X-4,y-3,8,6)))continue;
            var fresh=A.FromHandle(hwnd);
            var filter=new AndCondition(new PropertyCondition(A.ControlTypeProperty,ControlType.ComboBox),
                new PropertyCondition(A.NameProperty,el.Current.Name));
            foreach(A combo in fresh.FindAll(TreeScope.Descendants,filter)){
                if(Rect(combo)!=box||TargetId(combo)!=q.target)continue;
                var item=combo.FindFirst(TreeScope.Children,new AndCondition(
                    new PropertyCondition(A.ControlTypeProperty,ControlType.ListItem),
                    new PropertyCondition(A.IsOffscreenProperty,false)));
                IntPtr popup;
                if(item!=null&&OfficeRow(item,out popup)&&popup==h)return true;
            }
        }
        return false;
    }
    static Rectangle Locate(){
        if(!ActiveFrame() || !Win.IsWindowEnabled(hwnd)||Win.IsIconic(hwnd)||!Safe(el)||!el.Current.IsEnabled||TargetId(el)!=q.target||!PeerMatches(el))return Rectangle.Empty;
        var r=Rect(el);
        if(menuPopup!=IntPtr.Zero)return Screen.FromRectangle(r).Bounds.Contains(r)&&RibbonItem(el)?r:Rectangle.Empty;
        if(!Win.Bounds(hwnd).Contains(r)||!Screen.FromRectangle(r).Bounds.Contains(r))return Rectangle.Empty;
        if(Observing()&&Role(el)=="ListItem"&&OfficeDialog()){
            IntPtr h;
            if(OfficeRow(el,out h)){
                if(listPopup==IntPtr.Zero)listPopup=h;
                return listPopup==h?r:Rectangle.Empty;
            }
            if(listPopup!=IntPtr.Zero)return Rectangle.Empty;
        }
        if(Hits(r,new P(r.Left+r.Width/2,r.Top+r.Height/2))){
            // Moving the pointer onto the link dismisses its tooltip. Do not
            // reset the click watcher mid-press just because more is exposed.
            if(r==originalLink&&!clippedLink.IsEmpty&&Hits(r,new P(clippedLink.Left+clippedLink.Width/2,
                clippedLink.Top+clippedLink.Height/2)))return clippedLink;
            clippedLink=Rectangle.Empty;
            return r;
        }
        if(!web||q.expect!="page"||Role(el)!="Hyperlink")return Rectangle.Empty;
        originalLink=r;
        clippedLink=ExposedLink(el,r);
        return clippedLink;
    }
    static Rectangle Card(Rectangle r,Overlay view){
        var s=Screen.FromRectangle(r).WorkingArea;
        var size=view.MeasureCard(s.Width-16);
        int w=size.Width,h=size.Height;
        int x=Math.Max(s.Left+8,Math.Min(s.Right-w-8,r.Left));
        int y=Math.Max(s.Top+8,Math.Min(s.Bottom-h-8,r.Top));
        var app=Win.Bounds(hwnd);
        if(Kind()=="expand"){
            int sideX=r.Left<app.Left+app.Width/2?app.Right-w-24:app.Left+24;
            var away=new Rectangle(sideX,y,w,h);
            if(s.Contains(away)&&!away.IntersectsWith(Rectangle.Inflate(r,18,18)))return away;
        }
        // Leave space for the external label and following rows in web forms.
        if(Role(el)=="CheckBox"&&r.Width<=r.Height*2){
            var aside=new Rectangle(r.Right+Math.Max(200,r.Height*7),y,w,h);
            if(s.Contains(aside))return aside;
            aside.X=r.Left-w-18;
            if(s.Contains(aside))return aside;
        }
        if(app.Width<w*2){
            foreach(int edge in new[]{app.Right+12,app.Left-w-12}){
                var side=new Rectangle(edge,y,w,h);
                if(s.Contains(side))return side;
            }
        }
        foreach(var pt in new[]{new P(x,r.Bottom+18),new P(x,r.Top-h-18),new P(r.Right+18,y),new P(r.Left-w-18,y)}){
            var card=new Rectangle(pt,new Size(w,h));
            if(s.Contains(card))return card;
        }
        return Rectangle.Empty;
    }
    static volatile bool invoked;
    // Sample the left button only while the marker is live. UIA calls on the
    // main thread may block for longer than an entire mouse click.
    sealed class ClickWatch:IDisposable {
        readonly Thread thread;
        bool fineTimer;
        volatile bool stop;
        Rectangle active;
        bool down,pressed,ready;
        bool checking;
        public volatile bool interrupted;
        public volatile bool cancelled;
        P start,end;
        public ClickWatch(){
            fineTimer=Win.timeBeginPeriod(1)==0;
            thread=new Thread(Poll){IsBackground=true};thread.Start();
        }
        public void Set(Rectangle r){
            lock(this){active=r;down=true;ready=pressed=false;}
        }
        public bool Take(out P from,out P to){
            lock(this){
                from=start;to=end;bool result=ready;ready=false;
                if(result&&WatchNavigation())checking=true;
                return result;
            }
        }
        void Poll(){
            while(!stop){
                lock(this){
                    if(checking){
                        // Once the expected click is consumed, no pointer position
                        // is needed. A later click must not complete the old step.
                        if(Win.GetAsyncKeyState(27)<0)cancelled=true;
                        if(Win.GetAsyncKeyState(1)<0||Win.GetForegroundWindow()!=hwnd)interrupted=true;
                    }else if(!active.IsEmpty){
                        bool held=Win.GetAsyncKeyState(1)<0;
                        if(held!=down){
                            P p=Cursor.Position;
                            var surface=menuPopup!=IntPtr.Zero?menuPopup:listPopup==IntPtr.Zero?hwnd:listPopup;
                            bool hit=active.Contains(p)&&ActiveFrame()&&
                                Win.GetAncestor(Win.WindowFromPoint(p),2)==surface;
                            if(held){start=p;pressed=hit;ready=false;}
                            else{end=p;ready=pressed&&(hit||((Crossing()||q.expect=="expand")&&active.Contains(p)&&Win.GetForegroundWindow()!=hwnd));pressed=false;}
                            down=held;
                        }
                    }
                }
                Thread.Sleep(2);
            }
        }
        public void Dispose(){stop=true;thread.Join();if(fineTimer)Win.timeEndPeriod(1);}
    }
    static object Walk(){
        using(var ring=new Overlay())
        using(var card=new Overlay()){
            card.action=q.action;card.why=q.why;card.Text="GhostGuide · "+q.action;
            AutomationEventHandler handler=(sender,args)=>{if(Win.GetForegroundWindow()==hwnd)invoked=true;};
            bool subscribed=false;
            try{
                if(!Observing()&&!Crossing()&&!WatchNavigation())try{Automation.AddAutomationEventHandler(InvokePattern.InvokedEvent,el,TreeScope.Element,handler);subscribed=true;}catch(InvalidOperationException){}
                using(var watcher=new ClickWatch())return Loop(ring,card,watcher);
            }finally{if(subscribed)Automation.RemoveAutomationEventHandler(InvokePattern.InvokedEvent,el,handler);}
        }
    }
    // Chromium focus borders may change the measured box by a few pixels.
    // Never enlarge the clickable area: both points must hit the same element.
    static bool BorderChange(Rectangle a,Rectangle b){
        return !a.IsEmpty&&!b.IsEmpty&&Math.Abs(a.Left-b.Left)<=3&&Math.Abs(a.Top-b.Top)<=3&&
            Math.Abs(a.Right-b.Right)<=3&&Math.Abs(a.Bottom-b.Bottom)<=3;
    }
    static bool NeedsNewBox(Rectangle supplied,Rectangle current){
        return !supplied.IsEmpty&&!BorderChange(supplied,current);
    }
    static object ReviewClick(int displays,Overlay ring,Overlay card,ClickWatch watcher){
        watcher.Set(Rectangle.Empty);ring.Hide();card.Hide();
        if(!web){
            // Most Office dialogs activate just after the button release.
            for(int i=0;i<10;i++){
                if(Win.GetAsyncKeyState(27)<0)return new{status="cancelled"};
                if(!ActiveFrame()||!Win.IsWindowEnabled(hwnd))return ReviewWindow(displays);
                Thread.Sleep(25);
            }
        }
        return new{status="needs_review",expect="observe",displays=displays};
    }
    static object ReviewWindow(int displays){
        // Popup activation can pass through the owner. Never confirm an
        // outcome from focus alone. Only return a directly owned stable modal.
        var timer=Clock.StartNew();
        while(timer.ElapsedMilliseconds<550){
            if(Win.GetAsyncKeyState(27)<0)return new{status="cancelled"};
            var active=Win.GetForegroundWindow();
            if(Win.Owned(active,hwnd)&&!Win.IsWindowEnabled(hwnd)&&Win.Available(active)&&Win.IsWindowEnabled(active)){
                Thread.Sleep(120);
                if(active==Win.GetForegroundWindow()&&Win.Owned(active,hwnd)&&Win.Available(active)&&
                   Win.IsWindowEnabled(active)&&!Win.IsWindowEnabled(hwnd))
                    return new{status="needs_review",reason="owned_dialog",window=active.ToInt64(),displays=displays};
            }
            if(active!=IntPtr.Zero&&active!=hwnd&&active!=menuPopup&&!Win.Owned(active,hwnd))break;
            Thread.Sleep(30);
        }
        return new{status=Win.IsWindowEnabled(hwnd)?"unverified_window":"blocked_window",displays=displays};
    }
    static object Loop(Overlay ring,Overlay card,ClickWatch watcher){
        var clock=Clock.StartNew();
        long next=0,armed=-1,success=-1,unexpected=-1;
        Rectangle shown=Rectangle.Empty,last=Rectangle.Empty,frame=Rectangle.Empty;
        bool foreground=false;
        bool checkCover=web&&InPage(el);
        bool observeCombo=Observing()&&Role(el)=="ComboBox";
        if(observeCombo&&ComboOpen())return new{status="already_present"};
        long checkAt=0;
        int displays=0;
        long steadySince=-1;
        var expectedBox=web&&q.box!=null&&q.box.Length==4?
            new Rectangle(q.box[0],q.box[1],q.box[2],q.box[3]):Rectangle.Empty;
        var firstFrame=Win.Bounds(hwnd);
        while(clock.ElapsedMilliseconds<q.seconds*1000){
            Application.DoEvents();Thread.Sleep(8);
            long now=clock.ElapsedMilliseconds;
            if(Win.GetAsyncKeyState(27)<0)return new{status="cancelled"};
            if(web&&Win.Bounds(hwnd)!=firstFrame)
                return new{status="unverified_change",reason="window_moved",displays=displays};
            // A validation warning may block an otherwise ordinary tab change.
            // Never resume the old step when the modal is later dismissed.
            if(!Crossing()&&!shown.IsEmpty&&(!Win.IsWindowEnabled(hwnd)||(Observing()&&!ActiveFrame()))){
                watcher.Set(Rectangle.Empty);ring.Hide();card.Hide();
                return ReviewWindow(displays);
            }
            if(Observing()&&!ActiveFrame())return new{status="unverified_window",displays=displays};
            if(q.expect=="expand"&&!shown.IsEmpty&&!ActiveFrame()){
                ring.Hide();card.Hide();
                var popup=Win.GetForegroundWindow();
                for(int i=0;i<60&&Win.GetAsyncKeyState(1)<0;i++)Thread.Sleep(10);
                Thread.Sleep(35);
                P start,end;
                bool clicked=watcher.Take(out start,out end)||(armed>=0&&now-armed<500);
                if(!ExpandedMenu(popup))return new{status="unverified_window",displays=displays};
                Thread.Sleep(180);
                if(Win.GetAsyncKeyState(27)<0)return new{status="cancelled"};
                if(!ExpandedMenu(popup))return new{status="unverified_change",displays=displays};
                if(!clicked)return new{status="needs_review",reason="menu_visible",displays=displays};
                return new{status="verified",expect="expand",displays=displays};
            }
            if(Crossing()&&!shown.IsEmpty&&Win.GetForegroundWindow()!=hwnd){
                ring.Hide();card.Hide();
                P start,end;
                // Modal dialogs may activate on mouse-down and acquire their
                // title only after initialization. Don't discard the release.
                for(int i=0;i<60&&Win.GetAsyncKeyState(1)<0;i++)Thread.Sleep(10);
                Thread.Sleep(30);
                var dest=Win.GetForegroundWindow();
                if(watcher.Take(out start,out end)||invoked)armed=now;
                watcher.Set(Rectangle.Empty);
                if(armed<0||now-armed>3500)return new{status="unverified_window",reason="no_click"};
                for(int i=0;i<40&&!Destination(dest);i++){
                    if(dest!=IntPtr.Zero&&dest!=hwnd&&!Related(dest))
                        return new{status="unverified_window",reason="unrelated"};
                    Thread.Sleep(20);dest=Win.GetForegroundWindow();
                }
                if(!Destination(dest))return new{status="unverified_window",reason="destination"};
                for(int i=0;i<12;i++){
                    Thread.Sleep(20);
                    if(Win.GetAsyncKeyState(27)<0)return new{status="cancelled"};
                    if(Win.GetForegroundWindow()!=dest)return new{status="unverified_window"};
                }
                if(!Destination(dest))return new{status="unverified_window"};
                return new{status="verified",expect=q.expect,window=dest.ToInt64(),displays=displays};
            }
            if(!ActiveFrame()||(!shown.IsEmpty&&frame!=Win.Bounds(hwnd))){
                watcher.Set(Rectangle.Empty);ring.Hide();card.Hide();shown=last=Rectangle.Empty;invoked=false;success=armed=-1;continue;
            }
            foreground=true;
            bool held=Win.GetAsyncKeyState(1)<0;
            if(held)armed=success=-1;
            P from,to;
            if(!held&&watcher.Take(out from,out to)&&!shown.IsEmpty){
                if(Observing())return ReviewClick(displays,ring,card,watcher);
                if(WatchNavigation()){
                    ring.Hide();card.Hide();watcher.Set(Rectangle.Empty);
                    return CheckPage(displays,watcher);
                }else if(Crossing())armed=now;
                else{
                    var current=Rect(el);
                    if(BorderChange(shown,current)&&TargetId(el)==q.target&&Hits(current,from)&&
                       (from==to||Hits(current,to)))armed=now;
                }
            }
            if(invoked){if(!shown.IsEmpty)armed=now;invoked=false;}
            if(now<next)continue;
            next=now+85;
            // A popup can capture mouse-up. A visible list is reason to look
            // again, never proof of a click or of the final selection.
            if(observeCombo&&!shown.IsEmpty&&!held&&ComboOpen())
                return new{status="needs_review",reason="list_visible",displays=displays};
            if(armed>=0&&now-armed>3500)success=armed=-1;
            if(Crossing()&&(armed>=0||held))continue;
            if(checkCover&&!WatchNavigation()&&now>=checkAt){
                if(Modal())return new{status="blocked_page",displays=displays};
                checkAt=now+450;
            }
            if(WatchNavigation()){
                if(held)continue;
                bool blocked;
                string activePage;
                try{activePage=Page(out blocked);}
                catch(Exception e){
                    // A fast navigation may destroy the document inside Page().
                    // Only the already observed press/release can start verification.
                    if(!(e is ElementNotAvailableException)&&!(e is COMException))throw;
                    if(shown.IsEmpty||!watcher.Take(out from,out to))throw;
                    ring.Hide();card.Hide();watcher.Set(Rectangle.Empty);
                    return CheckPage(displays,watcher);
                }
                // A new tab may be activated while UIA is enumerating the old one.
                if(!shown.IsEmpty&&watcher.Take(out from,out to)){
                    ring.Hide();card.Hide();watcher.Set(Rectangle.Empty);
                    return CheckPage(displays,watcher);
                }
                if(blocked)return new{status="blocked_page"};
                if(Win.Bounds(hwnd)!=firstFrame)return new{status="unverified_change",reason="window_moved",displays=displays};
                if(activePage==null)return new{status="unverified_page",reason="page_unavailable",displays=displays};
                if(activePage!=sourcePage)return new{status="unexpected_page",reason="without_target_click",displays=displays};
                if(ScopedReveal()){
                    if(!Automation.Compare(sourceDocument,outerDocument))return new{status="unexpected_page"};
                    if(Appeared()){
                        if(!shown.IsEmpty&&watcher.Take(out from,out to)){
                            ring.Hide();card.Hide();watcher.Set(Rectangle.Empty);
                            return CheckPage(displays,watcher);
                        }
                        return new{status="unverified_change",displays=displays};
                    }
                }
            }else if(!Observing()&&!Crossing()&&(armed>=0||!held)){
                bool done=false;
                if(q.expect=="appears")done=Appeared();
                else{
                    string state=State(el,Kind());
                    done=state!=null&&Ref(el)==q.target&&Safe(el)&&
                        (Desired()!=null?state==Desired():q.expect=="toggle"?state!=initial&&state!="Indeterminate":q.expect=="collapse"?state=="Collapsed":q.expect=="expand"?state=="Expanded":state=="yes");
                }
                if(armed<0&&done){
                    // A different control or background refresh may create the requested
                    // result. Never credit that result to a later click.
                    if(unexpected<0)unexpected=clock.ElapsedMilliseconds;
                    if(now-unexpected>180)return new{status="unverified_change",displays=displays};
                    continue;
                }
                if(!done)unexpected=-1;
                if(done){
                    // UIA may deliver an invocation during the result query.
                    // Only accept a late signal within one sampling interval.
                    if(unexpected>=0&&armed-unexpected>125)return new{status="unverified_change",displays=displays};
                    if(success<0)success=now;
                    if(now-success>=180&&Win.GetForegroundWindow()==hwnd)return new{status="verified",expect=q.expect,displays=displays};
                    continue;
                }
                success=-1;
            }
            Rectangle r;
            try{
                bool stale=armed<0&&TargetId(el)!=q.target;
                r=stale?Rectangle.Empty:Locate();
                if(WatchNavigation()&&!shown.IsEmpty&&watcher.Take(out from,out to)){
                    ring.Hide();card.Hide();watcher.Set(Rectangle.Empty);
                    return CheckPage(displays,watcher);
                }
                if(stale)return new{status="stale_target",displays=displays};
            }catch(Exception e){
                if(WatchNavigation()&&!shown.IsEmpty&&watcher.Take(out from,out to)){
                    ring.Hide();card.Hide();watcher.Set(Rectangle.Empty);
                    return CheckPage(displays,watcher);
                }
                if(!Crossing()||(!(e is COMException)&&!(e is ElementNotAvailableException)))throw;
                if(shown.IsEmpty)return new{status="stale_target"};
                Thread.Sleep(25);
                if(Win.GetForegroundWindow()==hwnd)return new{status="unverified_window"};
                continue;
            }
            if(Observing()&&!shown.IsEmpty&&watcher.Take(out from,out to))
                return ReviewClick(displays,ring,card,watcher);
            if(Crossing()&&!shown.IsEmpty&&Win.GetForegroundWindow()!=hwnd)continue;
            if(Observing()&&!shown.IsEmpty&&r.IsEmpty)
                return new{status="unverified_change",reason="target_hidden",displays=displays};
            if(web){
                if(!r.IsEmpty&&NeedsNewBox(expectedBox,Rect(el)))
                    return new{status="unverified_change",reason="layout_changed",displays=displays};
                if(r.IsEmpty&&displays==0&&now>=1800)
                    return new{status="not_visible",reason="reinspect",displays=displays};
                if(r.IsEmpty||r!=last)steadySince=now;
            }
            if(BorderChange(shown,r))r=shown;
            if(r!=shown){watcher.Set(Rectangle.Empty);ring.Hide();card.Hide();shown=Rectangle.Empty;}
            if(!r.IsEmpty&&r==last&&shown.IsEmpty&&(!web||now-steadySince>=260)){
                var place=Card(r,card);
                if(place.IsEmpty)return new{status="no_space"};
                frame=Win.Bounds(hwnd);
                if(web&&(frame!=firstFrame||Locate()!=r))return new{status="unverified_change",reason="layout_changed",displays=displays};
                ring.hole=new Rectangle(6,6,r.Width+4,r.Height+4);
                ring.Bounds=Rectangle.Inflate(r,8,8);
                card.Bounds=place;ring.Show();card.Show();shown=r;displays++;
                watcher.Set(r);
                Console.Error.WriteLine("marked "+r);
            }
            last=r;
        }
        return new{status=!foreground?"not_foreground":displays==0?"not_visible":"timeout",displays=displays};
    }
    static long PageDeadline(long now,long deadline,bool unavailable,bool destination=false){
        // Extend only for an unreadable document, never for a missing marker
        // on an otherwise readable page. Give a late body time to stabilize.
        return unavailable?Math.Min(destination?90000L:60000L,Math.Max(deadline,now+3000L)):deadline;
    }
    static object CheckPage(int displays,ClickWatch watcher){
        if(ScopedReveal())return CheckReveal(displays,watcher);
        var timer=Clock.StartNew();
        long stable=-1;
        bool requireMarker=!String.IsNullOrWhiteSpace(q.result_label);
        string previous=null,previousKey=null;
        bool arrived=false;
        long deadline=12000;
        int samples=0;
        bool waiting=false;
        int noAddress=0,noBody=0;
        long nextProbe=1500;
        while(timer.ElapsedMilliseconds<deadline){
            if(watcher.cancelled||Win.GetAsyncKeyState(27)<0)return new{status="cancelled"};
            if(watcher.interrupted)return new{status="unverified_page",reason="interrupted"};
            if(Win.GetForegroundWindow()!=hwnd)return new{status="unverified_window"};
            bool blocked;
            string key;
            string marker=null;
            try{
                key=Page(out blocked);
                if(blocked)return new{status="blocked_page",displays=displays};
                if(key!=null&&key!=sourcePage&&key!=expectedPage&&key!=slashPage)
                    return new{status="unexpected_page",reason="different_destination"};
                if(arrived&&key==sourcePage)
                    return new{status="unexpected_page",reason="returned_to_source"};
                if(key!=null&&(key==expectedPage||key==slashPage))arrived=true;
                if(key==null){
                    waiting=true; noAddress++; RefreshProvider();
                }else{
                    waiting=!HasBody();
                    if(waiting)noBody++;
                }
                if(!waiting&&key!=null&&(key==expectedPage||key==slashPage)&&requireMarker){
                    var item=UniqueContent(q.result_label,q.role);
                    if(item!=null)marker=Ref(item);
                    else if(timer.ElapsedMilliseconds>=nextProbe){
                        // Some providers publish only a navigation shell at first.
                        // A hit on the document itself is not evidence of readiness.
                        nextProbe=timer.ElapsedMilliseconds+1000;
                        var hit=RefreshProvider();
                        if(hit==null||Automation.Compare(hit,outerDocument)){
                            waiting=true;noBody++;
                        }
                    }
                }
            }
            catch(ElementNotAvailableException){key=null;waiting=true;noAddress++;}
            catch(COMException e){
                if(e.ErrorCode!=unchecked((int)0x80040201)&&e.ErrorCode!=unchecked((int)0x80010108))throw;
                key=null;waiting=true;noAddress++;
            }
            if(watcher.cancelled)return new{status="cancelled"};
            if(watcher.interrupted)return new{status="unverified_page",reason="interrupted"};
            deadline=PageDeadline(timer.ElapsedMilliseconds,deadline,waiting,arrived);
            if(waiting){
                stable=-1;samples=0;
                Thread.Sleep(timer.ElapsedMilliseconds<2000?140:400);
                continue;
            }
            if(key!=null&&(key==expectedPage||key==slashPage)){
                if(requireMarker&&marker==null){stable=-1;samples=0;}
                else if(stable<0||previous!=marker||previousKey!=key){stable=timer.ElapsedMilliseconds;samples=1;}
                else samples++;
                previous=marker;
                previousKey=key;
                if(samples>=3&&stable>=0&&timer.ElapsedMilliseconds-stable>=600&&timer.ElapsedMilliseconds<deadline&&Win.GetForegroundWindow()==hwnd)
                    return new{status="verified",expect="page",contentVerified=requireMarker,addedSlash=key!=expectedPage,displays=displays,waitMs=timer.ElapsedMilliseconds,noAddress=noAddress,noBody=noBody};
            }else{
                stable=-1;
                if(key!=null&&key!=sourcePage)return new{status="unexpected_page",reason="different_destination"};
            }
            Thread.Sleep(100);
        }
        return new{status="unverified_page",reason=waiting?"page_unavailable":arrived&&requireMarker?"content_not_confirmed":"navigation_not_confirmed",displays=displays,waitMs=timer.ElapsedMilliseconds,noAddress=noAddress,noBody=noBody};
    }
    // Floating menus can move on click. Require the original click, then a
    // newly visible result that stops moving within the same document.
    static object CheckReveal(int displays,ClickWatch watcher){
        var timer=Clock.StartNew();
        string prior=null;
        long since=0;
        while(timer.ElapsedMilliseconds<9000){
            if(watcher.cancelled)return new{status="cancelled"};
            if(watcher.interrupted||Win.GetForegroundWindow()!=hwnd)return new{status="unverified_change"};
            bool blocked;
            string page=Page(out blocked);
            if(blocked)return new{status="blocked_page"};
            if(page!=sourcePage||outerDocument==null||!Automation.Compare(sourceDocument,outerDocument))
                return new{status="unexpected_page"};
            var item=UniqueContent(q.name,q.role);
            var key=item==null?null:Ref(item)+"|"+Rect(item);
            if(key==null||key!=prior){prior=key;since=timer.ElapsedMilliseconds;}
            else if(timer.ElapsedMilliseconds-since>=350&&timer.ElapsedMilliseconds<9000&&
                !watcher.cancelled&&!watcher.interrupted&&Win.GetForegroundWindow()==hwnd)
                return new{status="verified",expect="appears",displays=displays,waitMs=timer.ElapsedMilliseconds};
            Thread.Sleep(125);
        }
        return new{status="unverified_change",reason="result_not_stable"};
    }
    [MTAThread] static void Main(){
        Win.SetProcessDpiAwarenessContext(new IntPtr(-4));
        Console.OutputEncoding=new UTF8Encoding(false);
        try{q=json.Deserialize<Request>(Console.ReadLine());Console.WriteLine(json.Serialize(Run()));}
        catch(Exception ex){Console.WriteLine(json.Serialize(new{status="unverified",reason=ex.GetType().Name}));}
    }
}
