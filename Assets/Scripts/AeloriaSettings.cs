using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    // Names are also preference IDs. Appending actions does not change existing preferences.
    enum Binding { Forward, Backward, Left, Right, Sprint, Dash, Guard, Blade,
        Interact, Cast, Ember, Root, SelectEmber, Frost, Storm, Save }
    const int MouseLeft=-1, MouseRight=-2, MouseMiddle=-3;
    const string SettingsPrefix="Aeloria.Settings.";
    static readonly int[] defaultBindings={(int)Key.W,(int)Key.S,(int)Key.A,(int)Key.D,
        (int)Key.LeftShift,(int)Key.Space,(int)Key.F,MouseLeft,(int)Key.E,(int)Key.Q,(int)Key.R,
        (int)Key.Digit1,(int)Key.Digit2,(int)Key.Digit3,(int)Key.Digit4,(int)Key.F5};
    static readonly string[] bindingNames={"Move forward","Move backward","Move left","Move right",
        "Sprint","Dash","Parry / block","Sword attack","Interact","Cast selected Tether","Cast Ember",
        "Select Root","Select Ember","Select Frost","Select Storm","Quick save"};
    readonly int[] bindings=(int[])defaultBindings.Clone();
    readonly bool[] inputHeld=new bool[defaultBindings.Length],inputPressed=new bool[defaultBindings.Length];
    readonly HashSet<Key> captureHeld=new HashSet<Key>();
    bool escapePressed,escapeWasHeld;
    Screen settingsReturn=Screen.Title;
    bool settingsAudio, invertLook;
    float lookSensitivity=1f, dialogueGain=1f;
    int captureBinding=-1,captureFrame;
    string settingsNote="";

    string BindingPref(int index)=>SettingsPrefix+"Bind."+((Binding)index);
    static bool CanBind(int index,int value){
        if(value<0)return index==(int)Binding.Blade&&value>=MouseMiddle;
        var key=(Key)value;
        return Enum.IsDefined(typeof(Key),key)&&key!=Key.None&&key!=Key.Escape&&key!=Key.Enter&&
            key!=Key.NumpadEnter&&key!=Key.PrintScreen&&key!=Key.Pause;
    }
    void LoadSettings(){
        for(int i=0;i<bindings.Length;i++){
            int value=PlayerPrefs.GetInt(BindingPref(i),defaultBindings[i]);
            bindings[i]=CanBind(i,value)?value:defaultBindings[i];
        }
        // A corrupt or partially saved duplicate must not trigger two gameplay actions.
        for(int i=0;i<bindings.Length;i++)
            if(Array.IndexOf(bindings,bindings[i])!=i){Array.Copy(defaultBindings,bindings,bindings.Length);break;}
        SetAeloriaSoundLevels(PlayerPrefs.GetFloat(SettingsPrefix+"Music",1),PlayerPrefs.GetFloat(SettingsPrefix+"Effects",1));
        dialogueGain=Mathf.Clamp01(PlayerPrefs.GetFloat(SettingsPrefix+"Dialogue",1));
        lookSensitivity=Mathf.Clamp(PlayerPrefs.GetFloat(SettingsPrefix+"Look",1),.25f,2.5f);
        invertLook=PlayerPrefs.GetInt(SettingsPrefix+"Invert",0)!=0;
    }
    void SaveSettings(){
        for(int i=0;i<bindings.Length;i++)PlayerPrefs.SetInt(BindingPref(i),bindings[i]);
        PlayerPrefs.SetFloat(SettingsPrefix+"Music",aelMusicGain);
        PlayerPrefs.SetFloat(SettingsPrefix+"Effects",aelEffectsGain);
        PlayerPrefs.SetFloat(SettingsPrefix+"Dialogue",dialogueGain);
        PlayerPrefs.SetFloat(SettingsPrefix+"Look",lookSensitivity);
        PlayerPrefs.SetInt(SettingsPrefix+"Invert",invertLook?1:0);
        PlayerPrefs.Save();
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
        settingsReturn=screen;settingsAudio=false;captureBinding=-1;settingsNote="";
        SetStoryScreen(Screen.Settings);
    }
    void CloseSettings(){
        captureBinding=-1;SaveSettings();SetStoryScreen(settingsReturn);
    }
    void BeginRebind(int index){
        captureBinding=index;captureFrame=Time.frameCount;settingsNote="";captureHeld.Clear();
        var keys=Keyboard.current;
        if(keys!=null)foreach(var key in keys.allKeys)if(key.isPressed)captureHeld.Add(key.keyCode);
    }
    void UpdateSettingsKeys(Keyboard keys){
        if(keys==null)return;
        if(escapePressed){
            if(captureBinding>=0){captureBinding=-1;settingsNote="Binding unchanged.";}
            else CloseSettings();
            return;
        }
        if(captureBinding<0||Time.frameCount<=captureFrame)return;
        foreach(var key in keys.allKeys){
            bool wasHeld=captureHeld.Contains(key.keyCode);
            if(key.isPressed)captureHeld.Add(key.keyCode);else captureHeld.Remove(key.keyCode);
            if(wasHeld||(!key.isPressed&&!key.wasPressedThisFrame))continue;
            Rebind(captureBinding,(int)key.keyCode);break;
        }
    }
    void AelSettings(){
        if(settingsReturn==Screen.Title&&!aelInkDisplay)AelArt(0,0,0,aelW,aelH);
        AelDialog(868,588,out float x,out float y);
        float l=x+28,r=x+441;
        AelLabel(l,y+15,810,24,"AELORIA   /   OPTIONS",13,aelGold,true);
        AelLabel(l,y+40,810,56,"Settings",39,aelBone,true);
        if(AelAction(l,y+106,181,37,"Controls",!settingsAudio)){
            settingsAudio=false;captureBinding=-1;settingsNote="";
        }
        if(AelAction(l+191,y+106,205,37,"Audio & camera",settingsAudio)){
            settingsAudio=true;captureBinding=-1;settingsNote="";
        }
        AelFill(l,y+155,812,1,aelBorder);
        if(!settingsAudio){
            for(int i=0;i<bindings.Length;i++){
                float bx=i<8?l:r,by=y+168+(i%8)*35;
                AelLabel(bx,by,229,30,bindingNames[i],15,aelBone);
                if(AelAction(bx+231,by,166,30,captureBinding==i?"Press a key...":BoundName((Binding)i),captureBinding==i))
                    BeginRebind(i);
            }
            string tip=captureBinding>=0?"Rebinding "+bindingNames[captureBinding]+". Press Esc to cancel.":
                "Tap guard to parry; hold to block. Esc always opens the pause menu.";
            AelLabel(l,y+452,812,24,string.IsNullOrEmpty(settingsNote)?tip:settingsNote,14,captureBinding>=0?aelGold:aelDull);
            if(captureBinding==(int)Binding.Blade){
                if(AelAction(l,y+483,125,31,"Left mouse"))Rebind((int)Binding.Blade,MouseLeft);
                if(AelAction(l+137,y+483,125,31,"Right mouse"))Rebind((int)Binding.Blade,MouseRight);
                if(AelAction(l+274,y+483,133,31,"Middle mouse"))Rebind((int)Binding.Blade,MouseMiddle);
            }
        }else{
            float music=AelSettingSlider(l,y+174,"Music",aelMusicGain,0,1);
            float effects=AelSettingSlider(l,y+235,"Sound effects",aelEffectsGain,0,1);
            SetAeloriaSoundLevels(music,effects);
            dialogueGain=AelSettingSlider(l,y+296,"Dialogue",dialogueGain,0,1);
            lookSensitivity=AelSettingSlider(l,y+357,"Mouse sensitivity",lookSensitivity,.25f,2.5f);
            if(vaelenVoice)vaelenVoice.volume=.82f*dialogueGain;
            AelLabel(l,y+423,310,36,"Invert vertical look",17,aelBone);
            if(AelAction(l+318,y+423,156,36,invertLook?"On":"Off",invertLook))invertLook=!invertLook;
            AelLabel(l,y+480,812,24,"These preferences apply to every chronicle.",14,aelDull);
        }
        AelFill(l,y+526,812,1,aelBorder);
        if(AelAction(l,y+539,220,35,settingsAudio?"Reset audio & camera":"Reset controls")){
            if(settingsAudio){
                SetAeloriaSoundLevels(1,1);dialogueGain=lookSensitivity=1;invertLook=false;
                if(vaelenVoice)vaelenVoice.volume=.82f;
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
