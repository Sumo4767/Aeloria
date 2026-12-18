using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    // Point-filtered tiles. Keep the trim at integer design pixels even on stretched panels.
    Texture2D giltKnot,giltWing,giltCap,giltWeave,giltPage;
    static readonly Color giltLight=new(1,.88f,.56f),giltDark=new(.34f,.20f,.11f),giltLine=new(.76f,.52f,.23f);
    static readonly Color giltCoal=new(.045f,.055f,.053f),giltSlate=new(.115f,.139f,.127f,.99f);
    Texture2D GiltTile(params string[] rows){
        int w=rows[0].Length,h=rows.Length;
        var tile=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Repeat};
        var colors=new[]{Color.clear,giltCoal,giltDark,giltLine,giltLight,new Color(.27f,.30f,.25f),new Color(.19f,.22f,.19f)};
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)tile.SetPixel(x,h-1-y,colors[rows[y][x]-'0']);
        tile.Apply(false,true);solvathResources.Add(tile);return tile;
    }
    Texture2D giltLetters;
    const string GiltAlphabet="ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-&'/";
    // Seven hand-set rows per letter. The text shader and font settings for dialogue
    // stay unchanged so arbitrary names and non-Latin characters remain legible.
    void BuildGiltLetters(){
        string[] rows={
            "0e11111f111111","1e09090e09091e","0f10101010100f","1e09090909091e","1f10101e10101f","1f10101e101010",
            "0f10101711110f","1111111f111111","1f04040404041f","0702020212120c","11121418141211","1010101010111f",
            "111b1515111111","11191915131311","0e11111111110e","1e11111e101010","0e11111115120d","1e11111e141211",
            "0f10100e01011e","1f15040404040e","1111111111110e","11111111110a04","1111111515150a","11110a040a1111",
            "11110a0404040e","1f01020408101f","0e11131519110e","040c040404040e","0e11010204081f","1e01010601011e",
            "02060a121f0202","1f10101e01011e","0710101e11110e","1f010204080808","0e11110e11110e","0e11110f01011e",
            "0000001f000000","0c12140815120d","04040800000000","01010204081010"
        };
        int width=rows.Length*7;
        giltLetters=new Texture2D(width,10,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        var pixels=new Color32[width*10];
        for(int n=0;n<rows.Length;n++)for(int y=0;y<7;y++){
            int bits=System.Convert.ToInt32(rows[n].Substring(y*2,2),16);
            for(int x=0;x<5;x++)if((bits&(16>>x))!=0){
                int i=n*7+x+1+(8-y)*width;
                pixels[i+1-width]=new Color32(35,21,15,255);
                pixels[i]=Color.Lerp(new Color(1,.95f,.76f),new Color(.82f,.55f,.27f),y/6f);
            }
        }
        giltLetters.SetPixels32(pixels);giltLetters.Apply(false,true);solvathResources.Add(giltLetters);
    }
    bool GiltHeading(float x,float y,float width,float height,string value,int size,TextAnchor anchor){
        if(string.IsNullOrEmpty(value)||value.Length>32)return false;
        float advance=Mathf.Floor(Mathf.Min(size*.68f,width/value.Length)/6)*6;
        if(advance<12||advance*1.36f>height)return false;
        foreach(char c in value)if(c!=' '&&GiltAlphabet.IndexOf(char.ToUpperInvariant(c))<0)return false;
        if(!GothicPaint)return true;
        if(!giltLetters)BuildGiltLetters();
        float unit=advance/6;
        if(anchor==TextAnchor.MiddleCenter)x+=(width-value.Length*advance)*.5f;
        else if(anchor==TextAnchor.MiddleRight)x+=width-value.Length*advance;
        y=Mathf.Round(y+height*.5f-unit*4.5f);
        float step=1f/GiltAlphabet.Length;
        foreach(char c in value){
            int at=GiltAlphabet.IndexOf(char.ToUpperInvariant(c));
            if(at>=0)GUI.DrawTextureWithTexCoords(new Rect(Mathf.Round(x),y,unit*7,unit*10),giltLetters,new Rect(at*step,0,step,1));
            x+=advance;
        }
        return true;
    }
    void EnsureGilt(){
        if(giltKnot)return;
        giltKnot=GiltTile("00000000100000000","00000001310000000","00111013431011100","01343134143134310",
            "14101310101310141","03131401410413130","00123101410132100","00001310101310000","00000134143100000","00000001310000000");
        giltWing=GiltTile("00011111111111","00144433322221","01421111111111","14213432100000",
            "13134114100000","13141013100000","13121131210000","13134310121000","12111100141000",
            "12100001210000","12100000100000","12100000000000","12100000000000","11100000000000");
        giltCap=GiltTile("001111","013444","142111","131000","131000","131000","121000","123111","012333","001111");
        giltWeave=GiltTile("15666111","61565116","66151156","61511656","15666111");
        giltPage=GiltTile("0033333333333300","0344444444444430","1322222222222231","1223333333333221","0122222222222210");
    }
    void GiltStamp(Texture2D tex,float x,float y,float w,float h,bool flip=false,bool up=false,float repeat=1){
        var uv=new Rect(flip?repeat:0,up?1:0,flip?-repeat:repeat,up?-1:1);
        GUI.DrawTextureWithTexCoords(new Rect(Mathf.Round(x),Mathf.Round(y),Mathf.Round(w),Mathf.Round(h)),tex,uv);
    }
    void GiltPanel(float x,float y,float w,float h,Color body,bool ornate){
        if(!GothicPaint||w<2||h<2)return;
        EnsureGilt();
        AelFill(x+2,y+3,w,h,new Color(.012f,.009f,.015f,.7f));
        AelFill(x,y,w,h,body);
        GothicFrameLines(x,y,w,h,giltCoal);
        if(w<22||h<18){GothicFrameLines(x+1,y+1,w-2,h-2,giltLine);return;}
        GothicFrameLines(x+1,y+1,w-2,h-2,ornate?giltLine:new Color(.48f,.43f,.30f));
        GothicFrameLines(x+3,y+3,w-6,h-6,ornate?giltDark:giltCoal);
        float c=ornate?28:Mathf.Min(14,h/2,w/2);
        if(ornate){
            AelFill(x+5,y+5,w-10,Mathf.Min(72,h*.22f),new Color(.64f,.64f,.43f,.085f));
            GiltStamp(giltWeave,x+12,y+5,w-24,5,false,false,(w-24)/8);
            GiltStamp(giltWeave,x+12,y+h-10,w-24,5,false,true,(w-24)/8);
            GiltStamp(giltKnot,x+w/2-17,y-8,34,20);
            GiltStamp(giltKnot,x+w/2-17,y+h-12,34,20,false,true);
        }
        GiltStamp(giltWing,x,y,c,c);GiltStamp(giltWing,x+w-c,y,c,c,true);
        GiltStamp(giltWing,x,y+h-c,c,c,false,true);GiltStamp(giltWing,x+w-c,y+h-c,c,c,true,true);
    }
    bool GiltAction(float x,float y,float w,float h,string value,bool primary,bool available,int size){
        var r=new Rect(x,y,w,h);
        bool hot=available&&r.Contains(Event.current.mousePosition);
        if(GothicPaint){
            EnsureGilt();
            var face=!available?giltCoal:hot?new Color(.92f,.78f,.49f):primary?new Color(.12f,.28f,.42f):giltSlate;
            AelFill(x+2,y+2,w-4,h-4,face);
            GothicFrameLines(x+1,y+1,w-2,h-2,giltCoal);
            GothicFrameLines(x+2,y+2,w-4,h-4,!available?aelBorder:primary||hot?giltLight:giltLine);
            AelFill(x+5,y+4,w-10,2,new Color(1,1,.72f,.14f));
            AelFill(x+5,y+h-6,w-10,2,new Color(0,0,0,.28f));
            if(available&&w>=54){
                GiltStamp(giltCap,x,y+h/2-10,10,20);
                GiltStamp(giltCap,x+w-10,y+h/2-10,10,20,true);
                if(primary&&w>110)GiltStamp(giltPage,x+w*.5f-16,y-2,32,7);
            }
        }
        float pad=w<54?3:10;
        AelLabel(x+pad,y,w-2*pad,h,value,size,!available?aelDull:hot?giltCoal:primary?giltLight:aelBone,true,TextAnchor.MiddleCenter);
        return available&&GUI.Button(r,GUIContent.none,aelButton);
    }
    void GiltBar(float x,float y,float w,float h,float value,Color ink,bool notches){
        if(!GothicPaint)return;
        EnsureGilt();
        AelFill(x-2,y-2,w+4,h+4,giltCoal);
        GothicFrameLines(x-2,y-2,w+4,h+4,giltLine);
        AelFill(x,y,w,h,new Color(.105f,.086f,.087f));
        float fill=Mathf.Round(w*Mathf.Clamp01(value));
        if(fill>0){
            AelFill(x,y,fill,h,Color.Lerp(ink,giltCoal,.45f));
            AelFill(x,y+1,fill,Mathf.Max(1,h*.55f),ink);
            AelFill(x,y+1,fill,1,Color.Lerp(ink,Color.white,.55f));
        }
        if(notches)for(int i=1;i<4;i++)AelFill(x+Mathf.Round(w*i/4),y,1,h,new Color(0,0,0,.35f));
        GiltStamp(giltCap,x-5,y-2,7,h+4);GiltStamp(giltCap,x+w-2,y-2,7,h+4,true);
        if(w>=300)GiltStamp(giltKnot,x+w/2-8,y-7,17,10);
    }
 }
}
