using System;

internal static class WishText {
    const string Marks="!\"#%&'()*+,-./:;<=>?@[]_~、。·“”‘’《》〈〉【】「」『』…—";
    static bool Allowed(char c){
        if(c==' '||c=='\u3000'||c=='\u3007')return true;
        if((c>='\u3400'&&c<='\u4dbf')||(c>='\u4e00'&&c<='\u9fff'))return true;
        // Recognize full-width IME input without rewriting the user's text.
        if(c>='\uff01'&&c<='\uff5e')c=(char)(c-0xfee0);
        return (c>='A'&&c<='Z')||(c>='a'&&c<='z')||(c>='0'&&c<='9')||Marks.IndexOf(c)>=0;
    }
    public static bool Try(string raw,out string word,out string issue){
        word="";
        // Trim horizontal padding only. A pasted newline or tab must fail even at an edge.
        string text=(raw??"").Trim(' ','\u3000','\u00a0');
        if(text.Length==0){issue="先写一句祝福吧";return false;}
        foreach(char c in text){
            if(char.IsControl(c)||c=='\u2028'||c=='\u2029'){
                issue="请只写一行，不用换行或制表符";return false;
            }
            if(!Allowed(c)){
                issue="请用中文、英文、数字和常用标点，去掉表情或特殊符号";return false;
            }
        }
        // Each allowed glyph is a single BMP character, including inner spaces.
        if(text.Length>6){issue="最多 6 个字，空格和标点也算";return false;}
        word=text;issue="";return true;
    }
    static void Expect(string raw,string expected){
        string word,issue;
        bool ok=Try(raw,out word,out issue);
        if(ok!=(expected!=null)||word!=(expected??"")||ok!=(issue==""))
            throw new InvalidOperationException("WishText validation failed");
    }
    public static void Check(){
        Expect(" 阿困　","阿困");Expect("你好，世界！","你好，世界！");
        Expect("A 2027","A 2027");Expect("　Ｌｕ２７！ ","Ｌｕ２７！");
        Expect("想你","想你");Expect("珍","珍");Expect("远　方","远　方");
        foreach(string s in new[]{null,""," 　","一二三四五六七","123 456","祝福\r\n",
            "\t爱","你\0好","祝\u2028福","好\u200b运","\ufeff爱","a\u202eb","你\u200d好",
            "\ud83d\ude0a","\u2764","\ud800","1\ufe0f\u20e3","e\u0301","\ue000"})
            Expect(s,null);
    }
}
