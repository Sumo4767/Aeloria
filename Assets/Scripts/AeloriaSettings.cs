using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    // Names are also preference IDs. Appending actions does not change existing preferences.
    enum Binding { Forward, Backward, Left, Right, Sprint, Dash, Guard, Blade,
        Interact, Cast, Ember, Root, SelectEmber, Frost, Storm, Save, Mount, SchoolSelect, SchoolCast, SchoolPrevious, Inventory, Map, TargetLock, SwordSkill1, SwordSkill2, SwordSkill3, SwordSkill4 }
    const int MouseLeft=-1, MouseRight=-2, MouseMiddle=-3;
    const string SettingsPrefix="Aeloria.Settings.";
    static readonly int[] defaultBindings={(int)Key.W,(int)Key.S,(int)Key.A,(int)Key.D,
        (int)Key.LeftShift,(int)Key.Space,(int)Key.F,MouseLeft,(int)Key.E,(int)Key.Q,(int)Key.R,
        (int)Key.Digit1,(int)Key.Digit2,(int)Key.Digit3,(int)Key.Digit4,(int)Key.F5,(int)Key.H,(int)Key.T,(int)Key.G,(int)Key.Y,(int)Key.I,(int)Key.M,MouseMiddle,(int)Key.Digit5,(int)Key.Digit6,(int)Key.Digit7,(int)Key.Digit8};
    static readonly string[] bindingNames={"Move forward","Move backward","Move left","Move right",
        "Sprint","Dash","Parry / block","Sword attack","Interact","Cast selected Tether","Cast Ember",
        "Select Root","Select Ember","Select Frost","Select Storm","Quick save","Mount / dismount","Next Solvath rune","Cast Solvath rune","Previous Solvath rune","Inventory","Local chart","Lock hostile target","Sword skill slot 1","Sword skill slot 2","Sword skill slot 3","Sword skill slot 4"};
    readonly int[] bindings=(int[])defaultBindings.Clone();
    readonly bool[] inputHeld=new bool[defaultBindings.Length],inputPressed=new bool[defaultBindings.Length];
    readonly HashSet<Key> captureHeld=new HashSet<Key>();
    bool escapePressed,escapeWasHeld;
    Screen settingsReturn=Screen.Title;
    enum SettingsTab { Controls, Audio, Graphics }
    SettingsTab settingsTab;
    bool invertLook;
    float lookSensitivity=1f;
    int captureBinding=-1,captureFrame;
    string settingsNote="";

    string BindingPref(int index)=>SettingsPrefix+"Bind."+((Binding)index);
    static bool BindingAllowsMouse(int index)=>index==(int)Binding.Blade||index==(int)Binding.TargetLock;
    static bool CanBind(int index,int value){
        if(value<0)return BindingAllowsMouse(index)&&value>=MouseMiddle;
        var key=(Key)value;
        return Enum.IsDefined(typeof(Key),key)&&key!=Key.None&&key!=Key.Escape&&key!=Key.Enter&&
            key!=Key.NumpadEnter&&key!=Key.PrintScreen&&key!=Key.Pause&&key!=Key.Backquote;
    }
    void LoadSettings(){
        int priorCount=(int)Binding.SchoolSelect;
        for(int i=0;i<priorCount;i++){
            int value=PlayerPrefs.GetInt(BindingPref(i),defaultBindings[i]);
            bindings[i]=CanBind(i,value)?value:defaultBindings[i];
        }
        // Preserve the pre-school keymap. A new default must never cause old, valid
        // personal controls to reset just because G or T was already taken.
        var used=new HashSet<int>();
        bool duplicate=false;
        for(int i=0;i<priorCount;i++)if(!used.Add(bindings[i]))duplicate=true;
        if(duplicate){
            Array.Copy(defaultBindings,bindings,priorCount);used.Clear();
            for(int i=0;i<priorCount;i++)used.Add(bindings[i]);
        }
        // Complete the old keymap, including fallback controls, before allocating sword keys.
        int swordStart=(int)Binding.SwordSkill1;
        LoadBindingRange(priorCount,swordStart,used);
        LoadBindingRange(swordStart,bindings.Length,used);
        SetAeloriaSoundLevels(PlayerPrefs.GetFloat(SettingsPrefix+"Music",1),PlayerPrefs.GetFloat(SettingsPrefix+"Effects",1));
        lookSensitivity=Mathf.Clamp(PlayerPrefs.GetFloat(SettingsPrefix+"Look",1),.25f,2.5f);
        invertLook=PlayerPrefs.GetInt(SettingsPrefix+"Invert",0)!=0;
        LoadDisplaySettings();
    }
    void LoadBindingRange(int start,int end,HashSet<int> used){
        for(int i=start;i<end;i++){
            bindings[i]=(int)Key.None;
            int saved=PlayerPrefs.GetInt(BindingPref(i),(int)Key.None);
            if(CanBind(i,saved)&&used.Add(saved))bindings[i]=saved;
        }
        for(int i=start;i<end;i++){
            if(bindings[i]!=(int)Key.None)continue;
            if(used.Add(defaultBindings[i])){bindings[i]=defaultBindings[i];continue;}
            var alternatives=i==(int)Binding.SchoolSelect?
                new[]{Key.Y,Key.V,Key.B,Key.Digit5,Key.Digit6}:
                i==(int)Binding.SchoolCast?new[]{Key.C,Key.J,Key.U,Key.Digit7,Key.Digit8}:
                i==(int)Binding.SchoolPrevious?new[]{Key.U,Key.B,Key.J,Key.Digit8,Key.Digit9}:
                i==(int)Binding.Map?new[]{Key.N,Key.L,Key.P,Key.V,Key.B}:
                i==(int)Binding.TargetLock?new[]{Key.V,Key.B,Key.P,Key.U,Key.J}:
                i>=(int)Binding.SwordSkill1?new[]{Key.Digit9,Key.Digit0,Key.Z,Key.X,Key.C,Key.V,Key.B,Key.N,Key.L,Key.P,Key.U,Key.J}:
                new[]{Key.O,Key.P,Key.U,Key.J,Key.Backslash};
            foreach(var key in alternatives)if(used.Add((int)key)){bindings[i]=(int)key;break;}
            if(bindings[i]!=(int)Key.None)continue;
            foreach(Key key in Enum.GetValues(typeof(Key)))
                if(CanBind(i,(int)key)&&used.Add((int)key)){bindings[i]=(int)key;break;}
        }
    }
    void SaveSettings(){
        for(int i=0;i<bindings.Length;i++)PlayerPrefs.SetInt(BindingPref(i),bindings[i]);
        PlayerPrefs.SetFloat(SettingsPrefix+"Music",aelMusicGain);
        PlayerPrefs.SetFloat(SettingsPrefix+"Effects",aelEffectsGain);
        PlayerPrefs.SetFloat(SettingsPrefix+"Look",lookSensitivity);
        PlayerPrefs.SetInt(SettingsPrefix+"Invert",invertLook?1:0);
        SaveDisplaySettings();PlayerPrefs.Save();
    }
    ButtonControl BoundButton(Binding action,Keyboard keys){
        int value=bindings[(int)action];
        if(value>=0)return keys!=null?keys[(Key)value]:null;
        var mouse=Mouse.current;
        return mouse==null?null:value==MouseLeft?mouse.leftButton:value==MouseRight?mouse.rightButton:mouse.middleButton;
    }
// Cache edges once per gameplay update. The native edge also catches taps that
    // start and end between two Updates; held-state edges cover newly mapped inputs.
    void SampleBoundInput(Keyboard keys){
        for(int i=0;i<bindings.Length;i++){
            var control=BoundButton((Binding)i,keys);
            bool down=control?.isPressed==true;
            inputPressed[i]=(control?.wasPressedThisFrame==true)||(down&&!inputHeld[i]);
            inputHeld[i]=down;
        }
        bool escapeHeld=keys?.escapeKey.isPressed==true;
        escapePressed=keys?.escapeKey.wasPressedThisFrame==true||(escapeHeld&&!escapeWasHeld);
        escapeWasHeld=escapeHeld;
    }
    bool BoundDown(Binding action,Keyboard keys)=>inputPressed[(int)action];
    bool BoundHeld(Binding action,Keyboard keys)=>BoundButton(action,keys)?.isPressed==true;
    string BoundName(Binding b){
        int value=bindings[(int)b];
        if(value<0)return value==MouseLeft?"Left mouse":value==MouseRight?"Right mouse":"Middle mouse";
        string name=Keyboard.current!=null?Keyboard.current[(Key)value]?.displayName:null;
        if(!string.IsNullOrWhiteSpace(name))return name;
        var key=(Key)value;
        return key>=Key.Digit1&&key<=Key.Digit9?((int)key-(int)Key.Digit1+1).ToString():key.ToString();
    }
    string InteractHint(string action)=>"["+BoundName(Binding.Interact)+"]  "+action;
    bool Rebind(int index,int value){
        if(!CanBind(index,value)){settingsNote="That key is reserved. Choose a different key.";return false;}
        int old=bindings[index], other=Array.IndexOf(bindings,value);
        if(other!=index&&other>=0&&!CanBind(other,old)){
            settingsNote="Already used by "+bindingNames[other]+". Change that binding first.";
            return false;
        }
        if(other!=index&&other>=0)bindings[other]=old;
        bindings[index]=value;captureBinding=-1;
        settingsNote=other==index||other<0?"Binding saved.":"Swapped with "+bindingNames[other]+".";
        SaveSettings();return true;
    }
    void OpenSettings(){
        if(screen!=Screen.Title&&screen!=Screen.Pause)return;
        settingsReturn=screen;SetSettingsTab(SettingsTab.Controls);frameRateFocus=true;
        SetStoryScreen(Screen.Settings);
    }
    void CloseSettings(){
        captureBinding=-1;frameRateDragging=false;SaveSettings();SetStoryScreen(settingsReturn);
    }
    void SetSettingsTab(SettingsTab tab){
        settingsTab=tab;captureBinding=-1;settingsNote="";frameRateDragging=false;
    }
    void BeginRebind(int index){
        captureBinding=index;captureFrame=Time.frameCount;settingsNote="";captureHeld.Clear();
        var keys=Keyboard.current;
        if(keys!=null)foreach(var key in keys.allKeys)if(key.isPressed)captureHeld.Add(key.keyCode);
    }
    void UpdateSettingsKeys(Keyboard keys){
        if(escapePressed){
            if(captureBinding>=0){captureBinding=-1;settingsNote="Binding unchanged.";}
            else CloseSettings();
            return;
        }
        if(captureBinding<0){
            if(keys?.digit1Key.wasPressedThisFrame==true)SetSettingsTab(SettingsTab.Controls);
            else if(keys?.digit2Key.wasPressedThisFrame==true)SetSettingsTab(SettingsTab.Audio);
            else if(keys?.digit3Key.wasPressedThisFrame==true)SetSettingsTab(SettingsTab.Graphics);
            if(settingsTab==SettingsTab.Graphics)UpdateGraphicsSettingsKeys(keys,Mouse.current);
            return;
        }
        if(keys==null||Time.frameCount<=captureFrame)return;
        foreach(var key in keys.allKeys){
            bool wasHeld=captureHeld.Contains(key.keyCode);
            if(key.isPressed)captureHeld.Add(key.keyCode);else captureHeld.Remove(key.keyCode);
            if(wasHeld||(!key.isPressed&&!key.wasPressedThisFrame))continue;
            Rebind(captureBinding,(int)key.keyCode);break;
        }
    }
    void AelSettings(){
        if(settingsReturn==Screen.Title&&!aelInkDisplay)AelArt(0,0,0,aelW,aelH);
        AelDialog(GraphicsPanelW,GraphicsPanelH,out float x,out float y);
        float l=x+28,r=x+441;
        AelLabel(l,y+15,810,24,"AELORIA   /   OPTIONS",13,aelGold,true);
        AelLabel(l,y+40,810,56,"Settings",39,aelBone,true);
        if(AelAction(l,y+106,181,37,"Controls  [1]",settingsTab==SettingsTab.Controls))SetSettingsTab(SettingsTab.Controls);
        if(AelAction(l+191,y+106,205,37,"Audio & camera  [2]",settingsTab==SettingsTab.Audio))SetSettingsTab(SettingsTab.Audio);
        if(AelAction(l+406,y+106,181,37,"Graphics  [3]",settingsTab==SettingsTab.Graphics))SetSettingsTab(SettingsTab.Graphics);
        AelFill(l,y+155,812,1,aelBorder);
        if(settingsTab==SettingsTab.Controls){
            for(int i=0;i<bindings.Length;i++){
                const int leftRows=14;
                float bx=i<leftRows?l:r,by=y+168+(i<leftRows?i:i-leftRows)*22;
                AelLabel(bx,by,229,21,bindingNames[i],15,aelBone);
                if(AelAction(bx+231,by,166,21,captureBinding==i?"Press a key...":BoundName((Binding)i),captureBinding==i))
                    BeginRebind(i);
            }
            string tip=captureBinding>=0?"Rebinding "+bindingNames[captureBinding]+". Press Esc to cancel.":
                "Tap guard to parry; hold to block. Esc always opens the pause menu.";
            AelLabel(l,y+475,812,20,string.IsNullOrEmpty(settingsNote)?tip:settingsNote,14,captureBinding>=0?aelGold:aelDull);
            if(BindingAllowsMouse(captureBinding)){
                int slot=captureBinding;
                if(AelAction(l,y+496,125,25,"Left mouse"))Rebind(slot,MouseLeft);
                else if(AelAction(l+137,y+496,125,25,"Right mouse"))Rebind(slot,MouseRight);
                else if(AelAction(l+274,y+496,133,25,"Middle mouse"))Rebind(slot,MouseMiddle);
            }
        }else if(settingsTab==SettingsTab.Audio){
            float music=AelSettingSlider(l,y+174,"Music",aelMusicGain,0,1);
            float effects=AelSettingSlider(l,y+235,"Sound effects",aelEffectsGain,0,1);
            SetAeloriaSoundLevels(music,effects);
            lookSensitivity=AelSettingSlider(l,y+296,"Mouse sensitivity",lookSensitivity,.25f,2.5f);
            AelLabel(l,y+362,310,36,"Invert vertical look",17,aelBone);
            if(AelAction(l+318,y+362,156,36,invertLook?"On":"Off",invertLook))invertLook=!invertLook;
            AelLabel(l,y+480,812,24,"These preferences apply to every chronicle.",14,aelDull);
        }else DrawGraphicsSettings(l,y);
        AelFill(l,y+526,812,1,aelBorder);
        string resetLabel=settingsTab==SettingsTab.Controls?"Reset controls":settingsTab==SettingsTab.Audio?"Reset audio & camera":"Reset graphics";
        if(AelAction(l,y+539,220,35,resetLabel)){
            if(settingsTab==SettingsTab.Graphics)ResetDisplaySettings();
            else if(settingsTab==SettingsTab.Audio){
                SetAeloriaSoundLevels(1,1);lookSensitivity=1;invertLook=false;
            }else {
                Array.Copy(defaultBindings,bindings,bindings.Length);
                captureBinding=-1;settingsNote="Default controls restored.";
            }
            SaveSettings();
        }
        if(AelAction(x+625,y+539,215,35,"Done",true))CloseSettings();
    }
    float AelSettingSlider(float x,float y,string label,float value,float min,float max){
        AelLabel(x,y,300,37,label,17,aelBone);
        AelLabel(x+699,y,112,37,(label=="Mouse sensitivity"?value.ToString("0.00")+"x":Mathf.RoundToInt(value*100)+"%"),16,aelGold,false,TextAnchor.MiddleRight);
        float changed=GUI.HorizontalSlider(new Rect(x+318,y+13,365,24),value,min,max);
        return Mathf.Clamp(Mathf.Round(changed*100)/100,min,max);
    }
 }
}
