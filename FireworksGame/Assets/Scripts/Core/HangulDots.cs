using System.Collections.Generic;

namespace Fireworks
{
    public static class HangulDots
    {
        const string Lead="ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ", Medial="ㅏㅐㅑㅒㅓㅔㅕㅖㅗㅘㅙㅚㅛㅜㅝㅞㅟㅠㅡㅢㅣ", End=" ㄱㄲㄳㄴㄵㄶㄷㄹㄺㄻㄼㄽㄾㄿㅀㅁㅂㅄㅅㅆㅇㅈㅊㅋㅌㅍㅎ";
        static readonly Dictionary<char,string> glyph=new Dictionary<char,string>{
            ['ㄱ']="V1111",['ㄴ']="GGGGV",['ㄷ']="VGGGV",['ㄹ']="V1VGV",['ㅁ']="VHHHV",['ㅂ']="HHVHV",
            ['ㅅ']="44AHH",['ㅇ']="EHHHE",['ㅈ']="V4AHH",['ㅊ']="4V4AH",['ㅋ']="V1V11",
            ['ㅌ']="VGVGV",['ㅍ']="VAAAV",['ㅎ']="4VEHE",['ㅏ']="44744",['ㅐ']="99T99",['ㅑ']="47474",
            ['ㅒ']="9T9T9",['ㅓ']="44S44",['ㅔ']="55T55",['ㅕ']="4S4S4",['ㅖ']="5T5T5",['ㅗ']="0444V",
            ['ㅛ']="0AAAV",['ㅜ']="V4440",['ㅠ']="VAAA0",['ㅡ']="00V00",['ㅣ']="44444"
        };
        static readonly Dictionary<char,string> compound=new Dictionary<char,string>{
            ['ㄲ']="ㄱㄱ",['ㄳ']="ㄱㅅ",['ㄵ']="ㄴㅈ",['ㄶ']="ㄴㅎ",['ㄸ']="ㄷㄷ",['ㄺ']="ㄹㄱ",['ㄻ']="ㄹㅁ",['ㄼ']="ㄹㅂ",
            ['ㄽ']="ㄹㅅ",['ㄾ']="ㄹㅌ",['ㄿ']="ㄹㅍ",['ㅀ']="ㄹㅎ",['ㅃ']="ㅂㅂ",['ㅄ']="ㅂㅅ",['ㅆ']="ㅅㅅ",['ㅉ']="ㅈㅈ",
            ['ㅘ']="ㅗㅏ",['ㅙ']="ㅗㅐ",['ㅚ']="ㅗㅣ",['ㅝ']="ㅜㅓ",['ㅞ']="ㅜㅔ",['ㅟ']="ㅜㅣ",['ㅢ']="ㅡㅣ"
        };
        public static List<Ornament> Write(string text)
        {
            var dots=new List<Ornament>();
            void Draw(char c,double x,double y,double w,double h)
            {
                if(compound.TryGetValue(c,out var parts))
                {
                    Draw(parts[0],x,y,.42*w,h);Draw(parts[1],x+.58*w,y,.42*w,h);return;
                }
                if(!glyph.TryGetValue(c,out string rows))return;
                for(int i=0;i<5;i++)
                for(int j=0;j<5;j++)
                    if(("0123456789ABCDEFGHIJKLMNOPQRSTUV".IndexOf(rows[i])&(16>>j))!=0)
                        dots.Add(new Ornament(UpgradeId.Letter,x+w*j/4,y+h*(4-i)/4));
            }
            for(int i=0;i<text.Length;i++)
            {
                double x=.5+(i-text.Length*.5)*.125;
                int n=text[i]-'가';
                if(n<0||n>11171){Draw(text[i],x,.5,.09,.15);continue;}
                char v=Medial[n/28%21];
                bool lower="ㅗㅛㅜㅠㅡ".IndexOf(v)>=0;
                double b=n%28==0?.45:.54;
                Draw(Lead[n/588],x,lower?b+.08:b,lower?.1:.052,.73-b-(lower?.08:0));
                if(lower)Draw(v,x,b,.1,.05);else Draw(v,x+.061,b,.04,.73-b);
                if(n%28!=0)Draw(End[n%28],x,.44,.098,.07);
            }
            return dots;
        }
    }
}
