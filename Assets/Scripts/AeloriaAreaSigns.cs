using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        // An original 5x7 lettering face, carved into boards rather than drawn above the world.
        // Each row is a five-bit mask; this avoids a floating font renderer and an imported font.
        static readonly string[] signAlphabet={
            "0E11111F111111","1E11111E11111E","0F10101010100F","1E11111111111E",
            "1F10101E10101F","1F10101E101010","0F10101711110F","1111111F111111",
            "1F04040404041F","0702020212120C","11121418141211","1010101010101F",
            "111B1515111111","11191513111111","0E11111111110E","1E11111E101010",
            "0E11111115120D","1E11111E141211","0F10100E01011E","1F040404040404",
            "1111111111110E","11111111110A04","11111115151B11","11110A040A1111",
            "11110A04040404","1F01020408101F"
        };
        static int SignGlyph(char symbol,int row)
        {
            if(symbol>='A'&&symbol<='Z'){
                string code=signAlphabet[symbol-'A'];
                int H(char c)=>c>='A'?c-'A'+10:c-'0';
                return H(code[row*2])*16+H(code[row*2+1]);
            }
            return symbol switch{
                ' '=>0,'-' =>row==3?14:0,'·'=>row==3?4:0,'\''=>row<2?4:0,
                '/'=>1<<Mathf.Clamp(row-1,0,4),
                '↑'=>row switch{0=>4,1=>14,2=>21,_=>4},
                '←'=>row switch{1=>4,2=>8,3=>31,4=>8,5=>4,_=>0},
                '→'=>row switch{1=>4,2=>2,3=>31,4=>2,5=>4,_=>0},
                '.'=>row==6?4:0,
                _=>row is 0 or 6?31:17
            };
        }
        static string[] SignLines(string label,int wrap)
        {
            label=label.ToUpperInvariant().Replace("  /  "," / ").Replace("  "," ");
            if(label.Length<=wrap)return new[]{label};
            int split=label.IndexOf(" · ",System.StringComparison.Ordinal);
            if(split>0)return new[]{label.Substring(0,split),label.Substring(split+3)};
            int gap=label.LastIndexOf(' ',label.Length/2);
            if(gap<5)gap=label.IndexOf(' ',label.Length/2);
            return gap>4?new[]{label.Substring(0,gap),label.Substring(gap+1)}:new[]{label};
        }
        Transform BuildAreaSign(string label,Vector3 at,float yaw,float pixel,bool brass,
            float ground=float.NaN,Transform parent=null)
        {
            string[] lines=SignLines(label,brass?19:20);
            int longest=0;foreach(var line in lines)longest=Mathf.Max(longest,line.Length);
            // Clamp long labels to the width of the actual mounting surface.
            pixel=Mathf.Min(pixel,.69f/Mathf.Max(1,longest));
            float width=Mathf.Max(1.02f,longest*6*pixel+.44f);
            float height=lines.Length*(9*pixel)+.30f;
            const float face=-.091f;
            int panel=brass?45:7, timber=brass?76:29, edge=brass?25:67;
            var b=new SolvathMesh();
            void Piece(int ink,float x,float y,float z,float w,float h,float d,float roll=0)=>
                b.Box(ink,new Vector3(x,y,z),new Vector3(w,h,d),Quaternion.Euler(0,0,roll));
            Piece(timber,0,0,0,width,height,.176f);
            for(int side=-1;side<=1;side+=2){
                Piece(edge,0,side*height*.475f,-.015f,width+.055f,.047f,.24f);
                Piece(edge,side*width*.475f,0,-.015f,.049f,height,.24f);
            }
            // Recessed oak/iron inset and stepped carved corner rivets.
            Piece(panel,0,0,0,width-.134f,height-.14f,.182f);
            for(int sx=-1;sx<=1;sx+=2)for(int sy=-1;sy<=1;sy+=2)
                Piece(edge,sx*(width*.5f-.13f),sy*(height*.5f-.133f),-.10f,.07f,.07f,.036f,45);
            if(float.IsNaN(ground)){
                // Plaques are bolted into surrounding masonry/ironwork. Keep the hardware behind
                // the face to avoid obscuring letters or protruding into walkable paths.
                float bracket=Mathf.Min(width*.28f,.76f);
                for(int sx=-1;sx<=1;sx+=2)
                    Piece(brass?76:30,sx*bracket,-height*.20f,.19f,.15f,height*.72f,.48f);
            }else{
                float drop=Mathf.Max(.67f,at.y-ground);
                float post=Mathf.Min(width*.30f,.75f);
                for(int sx=-1;sx<=1;sx+=2){
                    Piece(timber,sx*post,-drop*.5f,.093f,.16f,drop+.18f,.17f);
                    Piece(brass?62:30,sx*post,-drop+.073f,.087f,.37f,.23f,.38f);
                    Piece(edge,sx*post,-height*.5f+.045f,.08f,.20f,.085f,.22f);
                }
            }
            void DrawLetters(int direction)
            {
                float z=direction*(face-.035f);
                for(int line=0;line<lines.Length;line++)
                {
                    string word=lines[line];
                    float top=((lines.Length-1)*4.5f-line*9f+3.5f)*pixel;
                    for(int glyph=0;glyph<word.Length;glyph++)for(int row=0;row<7;row++)
                    {
                        int mask=SignGlyph(word[glyph],row);
                        for(int run=0;run<5;run++){
                            if((mask&(1<<(4-run)))==0)continue;
                            int end=run+1;
                            while(end<5&&(mask&(1<<(4-end)))!=0)end++;
                            float a=(glyph*6+run-(word.Length*6-1)*.5f)*pixel*direction;
                            float c=a+(end-run)*pixel*direction,y=top-row*pixel;
                            var p0=new Vector3(a,y-pixel,z);var p1=new Vector3(c,y-pixel,z);
                            var p2=new Vector3(c,y,z);var p3=new Vector3(a,y,z);
                            b.Quad(brass?74:28,p0,p1,p2,p3);
                            run=end-1;
                        }
                    }
                }
            }
            DrawLetters(1);
            // Signs along trails read from either direction. Wall plaques have a blank back.
            if(!float.IsNaN(ground)&&!label.Contains("←")&&!label.Contains("→"))DrawLetters(-1);
            var sign=SolRender("Physical sign / "+label,b);
            if(parent)sign.SetParent(parent,false);
            sign.localPosition=at;sign.localRotation=Quaternion.Euler(0,yaw,0);
            return sign;
        }
    }
}
