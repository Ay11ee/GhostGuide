"""Check URL identity offline using the same compiled PageKey as live guides."""
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory
from lab import guide


def test_page():
    source = (guide.HERE / 'Guide.cs').read_text(encoding='utf-8-sig')
    marker = '[MTAThread] static void Main(){'
    assert source.count(marker) == 1
    main = """
    static void Require(bool ok,string caseName){
        if(!ok)throw new InvalidOperationException(caseName);
    }
    static void Main(){
        long deadline=12000;
        for(long t=0;t<=22000;t+=400)deadline=PageDeadline(t,deadline,true);
        Require(deadline==25000,"slow page can settle after 22s");
        Require(PageDeadline(11000,12000,false)==12000,"no extension for missing evidence");
        Require(PageDeadline(59500,60000,true)==60000,"bounded slow load");
        Require(PageDeadline(3000,12000,true)==12000,"early sample");
        Require(PageDeadline(60000,60000,true,true)==63000,"arrived but waiting for body");
        Require(PageDeadline(89000,89000,true,true)==90000,"late body capped");
        Require(PageDeadline(11900,12000,false,true)==12000,"missing marker cannot extend");
        const string path="https://example.org/filters";
        string before=path+"?area=1&hall=2&hall=3";
        Require(PreservesQuery(before,path+"?hall=2&area=1&hall=3&service=1"),"additional filter");
        Require(!PreservesQuery(before,path+"?hall=2&hall=3"),"dropped area");
        Require(!PreservesQuery(before,before.Replace("area=1","area=2")),"changed area");
        Require(!PreservesQuery(before,before+"&%61rea=2"),"encoded duplicate");
        Require(!PreservesQuery(before,before+"&AREA=2"),"case duplicate");
        Require(!PreservesQuery(before,before.Replace("2&hall=3","3&hall=2")),"duplicate order");
        Require(!PreservesQuery(before,before.Replace("/filters","/else")),"changed path");
        Require(!PreservesQuery(before,before+"#tab"),"different fragment");
        Require(!PreservesQuery(before,before.Replace("example.org","example.net")),"different host");
        Require(!PreservesQuery(null,before),"missing page");
        Require(Verification("CAPTCHA Verification",null),"top captcha");
        Require(Verification("安全验证 - 测试",null),"verification");
        Require(!Verification("如何获取验证码",null),"help article");
        Require(Verification("",new Uri("https://sf.taobao.com/list/_____tmd_____/punish?test=1")),"loading gate");
        Require(!Verification("",new Uri("https://nottaobao.com/_____tmd_____/punish")),"unrelated domain");
        Require(PublicTitle("sf.taobao.com/list?example=private")=="sf.taobao.com/list…","query");
        Require(PublicTitle("What happened?")=="What happened?","regular title");
        Require(AddedSlash("https://example.org/view?tag=2#part")=="https://example.org/view/?tag=2#part","slash");
        Require(AddedSlash("https://example.org/view/")==null,"double slash");
        var link=new Rectangle(40,100,100,24);
        var row=new Rectangle(40,125,100,23);
        Require(AtCombo(link,new Rectangle(39,124,110,72),row),"popup below");
        Require(AtCombo(link,new Rectangle(40,28,110,72),new Rectangle(41,30,100,23)),"popup above");
        Require(!AtCombo(link,new Rectangle(25,124,130,72),row),"shifted popup");
        Require(!AtCombo(link,new Rectangle(40,124,110,15),row),"clipped row");
        Require(NeedsNewBox(link,new Rectangle(80,100,100,24)),"layout changed");
        Require(!NeedsNewBox(link,new Rectangle(41,100,100,24)),"small border change");
        Require(Caption("测试\u00a0 / \u202f名称")=="测试 / 名称","web whitespace");
        Require(Caption("A B")!="AB"&&Caption("A?")!=Caption("A？"),"preserve distinctions");
        var tip=new Rectangle(85,95,55,40);
        var free=Uncovered(link,tip);
        Require(!free.IsEmpty&&link.Contains(free)&&!free.IntersectsWith(tip),"partially obscured");
        Require(Uncovered(link,new Rectangle(55,95,85,40)).IsEmpty,"insufficient area");
        Require(Uncovered(link,link).IsEmpty,"fully covered");
        Require(Uncovered(link,new Rectangle(40,100,20,24)).IsEmpty,"center already visible");
        Require(DistinctBoxes(link,new Rectangle(139,100,80,24)),"fractional scaling");
        Require(SameRow(link,new Rectangle(139,100,80,24)),"rounded row");
        Require(!DistinctBoxes(link,new Rectangle(120,100,80,24)),"real overlap");
        Require(!SameRow(link,new Rectangle(120,100,80,24)),"overlapping links");
        Require(SameRow(link,new Rectangle(160,102,90,24)),"aligned");
        Require(!SameRow(link,new Rectangle(160,128,90,24)),"other row");
        Require(!SameRow(link,new Rectangle(50,100,70,24)),"nested");
        Require(!SameRow(link,new Rectangle(160,65,90,118)),"oversized");
        Require(SameColumn(link,new Rectangle(40,123,100,25)),"rounded edges");
        Require(SameColumn(link,new Rectangle(42,310,98,30)),"separate chapter");
        Require(!SameColumn(link,new Rectangle(40,100,100,24)),"same item");
        Require(!SameColumn(link,new Rectangle(170,128,100,24)),"different column");
        Require(!SameColumn(link,new Rectangle(40,130,220,60)),"wide column parent");
        string line;
        while((line=Console.ReadLine())!=null)
            Console.WriteLine(PageKey(new Uri(line)));
    }
    static void OriginalMain(){
    """
    tb = 'https://sf.taobao.com/list/0.htm'
    pairs = [
        (tb, tb+'?spm=abc', True),
        (tb+'?spm=1&a=2', tb+'?a=2&spm=3', True),
        (tb+'?item_biz_type=10', tb+'?item_biz_type=4', False),
        (tb+'?province=%D5%E3%BD%AD', tb+'?province=%BD%AD%CB%D5', False),
        (tb+'?province=%E6%B5%99%E6%B1%9F', tb+'?province=%E6%B1%9F%E8%8B%8F', False),
        (tb+'?province=%D5%E3%BD%AD&spm=abc', tb+'?province=%D5%E3%BD%AD', True),
        (tb+'?a=1&a=2', tb+'?a=1', False),
        (tb+'?spm_id=1', tb+'?spm_id=2', False),
        (tb+'?x=', tb, False),
        (tb+'#one', tb+'#two', False),
        (tb, tb.replace('list', 'LIST'), False),
        (tb, tb.replace('sf.', 's.'), False),
        ('https://example.org/?spm=1', 'https://example.org/?spm=2', False),
        ('https://nottaobao.com/?spm=1', 'https://nottaobao.com/', False),
        ('https://www.bilibili.com/v/popular/rank/tech', 'https://www.bilibili.com/v/popular/rank/knowledge', False),
        ('https://help.jd.com/user/issue/list-29.html', 'https://help.jd.com/user/issue/list-31.html', False),
    ]
    with TemporaryDirectory() as temp:
        path = Path(temp) / 'TestPage.cs'
        path.write_text(source.replace(marker, main), encoding='utf-8')
        lines = ''.join(a+'\n'+b+'\n' for a,b,_ in pairs)
        values = subprocess.check_output([guide.build(path)], input=lines, text=True, timeout=10).splitlines()
    assert len(values) == len(pairs)*2
    for i,(a,b,same) in enumerate(pairs):
        assert (values[2*i] == values[2*i+1]) == same, (a,b)
    print('PASS',len(pairs),'page identity checks and',main.count('Require(')-1,'guard checks')


if __name__ == '__main__':
    test_page()
