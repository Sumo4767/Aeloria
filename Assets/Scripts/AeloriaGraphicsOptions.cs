using UnityEngine;
using UnityEngine.InputSystem;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    public enum GraphicsPreset { Low, Medium, High, Ultra }
    public GraphicsPreset ActiveGraphicsPreset { get; private set; }=GraphicsPreset.High;
    public int ActiveFrameRateLimit=>frameRateCaps[frameRateStep];
    const int UnlimitedFrameRate=-1;
    const int NativeDisplay=-1, WindowedDisplay=0, FullscreenDisplay=1;
    const string WindowModePref=SettingsPrefix+"WindowMode";
    const string WindowWidthPref=SettingsPrefix+"WindowWidth";
    const string WindowHeightPref=SettingsPrefix+"WindowHeight";
    bool WindowModeSupported=>!Application.isEditor&&!Application.isBatchMode&&
        Application.platform==RuntimePlatform.WindowsPlayer;

    void LoadWindowMode(){
        int selected=PlayerPrefs.GetInt(WindowModePref,NativeDisplay);
        if(WindowModeSupported&&(selected==WindowedDisplay||selected==FullscreenDisplay))
            ApplyWindowMode(selected==FullscreenDisplay);
    }

    void ChooseWindowMode(bool fullscreen){
        if(!WindowModeSupported)return;
        if(fullscreen&&!UnityEngine.Screen.fullScreen){
            PlayerPrefs.SetInt(WindowWidthPref,UnityEngine.Screen.width);
            PlayerPrefs.SetInt(WindowHeightPref,UnityEngine.Screen.height);
        }
        PlayerPrefs.SetInt(WindowModePref,fullscreen?FullscreenDisplay:WindowedDisplay);
        PlayerPrefs.Save();
        ApplyWindowMode(fullscreen);
    }

    void ApplyWindowMode(bool fullscreen){
        var mode=fullscreen?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed;
        if(UnityEngine.Screen.fullScreenMode==mode)return;
        var monitor=UnityEngine.Screen.mainWindowDisplayInfo;
        int width=monitor.width>0?monitor.width:Display.main.systemWidth;
        int height=monitor.height>0?monitor.height:Display.main.systemHeight;
        if(!fullscreen){
            width=Mathf.Clamp(PlayerPrefs.GetInt(WindowWidthPref,1280),1,Mathf.Max(1,width-80));
            height=Mathf.Clamp(PlayerPrefs.GetInt(WindowHeightPref,720),1,Mathf.Max(1,height-96));
        }
        UnityEngine.Screen.SetResolution(width,height,mode);
    }
    const int GraphicsPanelW=868,GraphicsPanelH=588;
    // Real display refresh rates are useful choices; the last stop is intentionally not a number.
    static readonly int[] frameRateCaps={30,45,60,75,90,100,120,144,165,180,200,240,300,360,UnlimitedFrameRate};
    static readonly string[] graphicsNames={"Low VFX","Medium","High","Ultra"};
    static readonly string[] graphicsNotes={
        "Fewer decorative effects for the lightest presentation.",
        "A balanced amount of scenery and effects.",
        "The standard Aeloria look.",
        "The fullest lighting and effects."
    };
    int frameRateStep=frameRateCaps.Length-1;
    int priorFrameRate,priorVsync;
    bool displayLoaded,frameRateFocus=true,frameRateDragging;

    // The renderer implementation is optional in source-only UI tests; the controller
    // owns state and initialization, and reapplies pacing after any quality configuration.
    partial void ApplyGraphicsPreset();

    void LoadDisplaySettings(){
        LoadWindowMode();
        int preset=PlayerPrefs.GetInt(SettingsPrefix+"GraphicsPreset",(int)GraphicsPreset.High);
        ActiveGraphicsPreset=preset<(int)GraphicsPreset.Low||preset>(int)GraphicsPreset.Ultra?
            GraphicsPreset.High:(GraphicsPreset)preset;
        frameRateStep=FindFrameRateStep(PlayerPrefs.GetInt(SettingsPrefix+"FrameRate",UnlimitedFrameRate));
        if(!displayLoaded){
            priorFrameRate=Application.targetFrameRate;priorVsync=QualitySettings.vSyncCount;
            displayLoaded=true;
        }
        ApplyFrameRate();
    }
    void SaveDisplaySettings(){
        PlayerPrefs.SetInt(SettingsPrefix+"GraphicsPreset",(int)ActiveGraphicsPreset);
        PlayerPrefs.SetInt(SettingsPrefix+"FrameRate",ActiveFrameRateLimit);
    }
    void RestoreDisplayPacing(){
        if(!displayLoaded)return;
        Application.targetFrameRate=priorFrameRate;QualitySettings.vSyncCount=priorVsync;
        displayLoaded=false;
    }
    void ApplyDisplaySettings(){
        ApplyGraphicsPreset();ApplyFrameRate();
    }
    void ApplyFrameRate(){
        // Desktop ignores targetFrameRate with VSync on, which would also make Unlimited misleading.
        QualitySettings.vSyncCount=0;Application.targetFrameRate=ActiveFrameRateLimit;
    }
    static int FindFrameRateStep(int requested){
        int last=frameRateCaps.Length-1;
        if(requested==UnlimitedFrameRate)return last;
        requested=Mathf.Clamp(requested,frameRateCaps[0],frameRateCaps[last-1]);
        int closest=0;
        for(int i=1;i<last;i++)
            if(Mathf.Abs(requested-frameRateCaps[i])<Mathf.Abs(requested-frameRateCaps[closest]))closest=i;
        return closest;
    }
    void ChooseGraphicsPreset(GraphicsPreset next){
        if(ActiveGraphicsPreset==next)return;
        ActiveGraphicsPreset=next;ApplyDisplaySettings();
    }
    void ChooseFrameRateStep(int next){
        next=Mathf.Clamp(next,0,frameRateCaps.Length-1);
        if(next==frameRateStep)return;
        frameRateStep=next;ApplyFrameRate();
    }
    void ResetDisplaySettings(){
        ActiveGraphicsPreset=GraphicsPreset.High;frameRateStep=frameRateCaps.Length-1;
        frameRateFocus=true;frameRateDragging=false;ApplyDisplaySettings();
    }
    static Rect FrameRateTrack(float width,float height){
        float left=(width-GraphicsPanelW)*.5f;
        float top=(height-GraphicsPanelH)*.5f;
        return new Rect(left+45,top+405,778,5);
    }
    void UpdateGraphicsSettingsKeys(Keyboard keys,Mouse mouse){
        if(keys?.tabKey.wasPressedThisFrame==true)frameRateFocus=!frameRateFocus;
        if(keys?.upArrowKey.wasPressedThisFrame==true)frameRateFocus=false;
        if(keys?.downArrowKey.wasPressedThisFrame==true)frameRateFocus=true;
        int delta=(keys?.rightArrowKey.wasPressedThisFrame==true?1:0)-(keys?.leftArrowKey.wasPressedThisFrame==true?1:0);
        if(frameRateFocus){
            if(keys?.homeKey.wasPressedThisFrame==true)ChooseFrameRateStep(0);
            else if(keys?.endKey.wasPressedThisFrame==true)ChooseFrameRateStep(frameRateCaps.Length-1);
            else if(delta!=0)ChooseFrameRateStep(frameRateStep+delta);
        }else if(delta!=0)ChooseGraphicsPreset((GraphicsPreset)Mathf.Clamp((int)ActiveGraphicsPreset+delta,0,graphicsNames.Length-1));

        if(mouse==null){frameRateDragging=false;return;}
        int physicalW=UnityEngine.Screen.width,physicalH=UnityEngine.Screen.height;
        float scale=Mathf.Min(physicalW/1280f,physicalH/720f);
        if(scale<=0){frameRateDragging=false;return;}
        var track=FrameRateTrack(physicalW/scale,physicalH/scale);
        var raw=mouse.position.ReadValue();
        var cursor=new Vector2(raw.x/scale,(physicalH-raw.y)/scale);
        bool grabbed=mouse.leftButton.wasPressedThisFrame&&
            new Rect(track.x-16,track.y-19,track.width+32,43).Contains(cursor);
        if(grabbed){frameRateFocus=true;frameRateDragging=true;}
        if(frameRateDragging&&(grabbed||mouse.leftButton.isPressed)){
            float t=Mathf.InverseLerp(track.xMin,track.xMax,cursor.x);
            ChooseFrameRateStep(Mathf.RoundToInt(t*(frameRateCaps.Length-1)));
        }
        if(!mouse.leftButton.isPressed)frameRateDragging=false;
    }
    void DrawGraphicsSettings(float l,float y){
        AelLabel(l,y+169,520,31,"Graphics preset",19,aelBone,true);
        if(!frameRateFocus)AelLabel(l+625,y+170,187,31,"Left / Right  Adjust",14,aelGold,false,TextAnchor.MiddleRight);
        float w=194;
        for(int i=0;i<graphicsNames.Length;i++){
            float x=l+i*206;
            var preset=(GraphicsPreset)i;
            bool selected=ActiveGraphicsPreset==preset;
            AelFrame(x,y+208,w,111,new Color(.075f,.073f,.103f));
            if(AelAction(x+7,y+215,w-14,40,graphicsNames[i],selected)){
                frameRateFocus=false;ChooseGraphicsPreset(preset);
            }
            AelLabel(x+13,y+264,w-26,46,graphicsNotes[i],14,selected?aelBone:aelDull);
        }
        AelFill(l,y+337,812,1,aelBorder);
        AelLabel(l,y+348,520,36,"Frame rate limit",19,aelBone,true);
        string cap=ActiveFrameRateLimit==UnlimitedFrameRate?"Unlimited":ActiveFrameRateLimit+" FPS";
        AelLabel(l+635,y+348,177,36,cap,21,aelGold,true,TextAnchor.MiddleRight);
        var track=FrameRateTrack(aelW,aelH);
        float thumb=track.x+track.width*frameRateStep/(frameRateCaps.Length-1);
        var rail=frameRateFocus?aelGold:aelBorder;
        AelFill(track.x,track.y,track.width,track.height,aelBorder);
        AelFill(track.x,track.y,thumb-track.x,track.height,rail);
        for(int i=0;i<frameRateCaps.Length;i++){
            float x=track.x+track.width*i/(frameRateCaps.Length-1);
            AelFill(x-1,track.y+8,2,4,i<=frameRateStep?rail:aelBorder);
        }
        AelFrame(thumb-7,track.y-7,14,19,frameRateFocus?aelGold:aelBone);
        AelLabel(track.x-15,y+423,100,27,"30 FPS",14,aelDull);
        AelLabel(track.xMax-110,y+423,125,27,"Unlimited",14,aelDull,false,TextAnchor.MiddleRight);
        AelFill(l,y+455,812,1,aelBorder);
        AelLabel(l,y+465,235,26,"Display mode",19,aelBone,true);
        AelLabel(l,y+492,409,24,WindowModeSupported?"Applies immediately and is saved.":"Available in the Windows game.",14,aelDull);
        if(WindowModeSupported){
            bool fullscreen=UnityEngine.Screen.fullScreen;
            if(AelAction(l+408,y+474,163,36,"Windowed",!fullscreen))ChooseWindowMode(false);
            if(AelAction(l+585,y+474,227,36,"Borderless Fullscreen",fullscreen))ChooseWindowMode(true);
        }
    }
 }
}
