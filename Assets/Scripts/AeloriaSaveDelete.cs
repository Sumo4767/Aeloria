using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        int deleteChronicleSlot=-1;
        int deleteChronicleClosedFrame=-1;
        bool deleteChronicleWaitForSubmitRelease;
        string deleteChronicleSnapshot;
        bool DeleteChroniclePending=>deleteChronicleSlot>=0;

        bool BeginDeleteChronicle()
        {
            if(screen!=Screen.Title||sessionStarted||DeleteChroniclePending||selectedSlot<0||selectedSlot>=3||!HasWorld(selectedSlot))
                return false;
            deleteChronicleSlot=selectedSlot;
            deleteChronicleSnapshot=PlayerPrefs.GetString(StoryKey(deleteChronicleSlot));
            aelMusicPanel=false;
            confirmFresh=false;
            return true;
        }

        void CancelDeleteChronicle()
        {
            if(!DeleteChroniclePending)return;
            deleteChronicleSlot=-1;deleteChronicleSnapshot=null;
            // A cancelling Enter must not also continue/start a chronicle in the same frame.
            deleteChronicleClosedFrame=Time.frameCount;
        }

        bool TickDeleteChronicleKeys(Keyboard keyboard)
        {
            bool submit=keyboard?.enterKey.isPressed==true||keyboard?.numpadEnterKey.isPressed==true||
                keyboard?.enterKey.wasPressedThisFrame==true||keyboard?.numpadEnterKey.wasPressedThisFrame==true;
            if(!DeleteChroniclePending)
            {
                if(deleteChronicleWaitForSubmitRelease)
                {
                    if(!submit)deleteChronicleWaitForSubmitRelease=false;
                    return true;
                }
                return deleteChronicleClosedFrame==Time.frameCount;
            }
            if(escapePressed||keyboard?.escapeKey.isPressed==true||submit)
            {
                deleteChronicleWaitForSubmitRelease=submit;
                CancelDeleteChronicle();
            }
            return true;
        }

        bool ConfirmDeleteChronicle()
        {
            if(!DeleteChroniclePending||screen!=Screen.Title||sessionStarted)return false;
            int target=deleteChronicleSlot;
            string snapshot=deleteChronicleSnapshot;
            CancelDeleteChronicle();
            if(target!=selectedSlot)return false;

            string key=StoryKey(target);
            if(!PlayerPrefs.HasKey(key)||!string.Equals(snapshot,PlayerPrefs.GetString(key),StringComparison.Ordinal))
            {
                StoryNote("That save changed. Nothing was deleted.");
                return false;
            }

            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            confirmFresh=false;
            AeloriaMenuSound(false);
            StoryNote("Chronicle "+(target+1)+" deleted.");
            return true;
        }

        bool DrawDeleteChronicle()
        {
            if(!DeleteChroniclePending)return false;
            AelDialog(574,246,out float x,out float y);
            string name="Chronicle "+(deleteChronicleSlot+1);
            AelFill(x+27,y+22,38,2,aelBlood);
            AelLabel(x+27,y+29,518,22,"M A N A G E   S A V E S",11,aelDull,true);
            AelLabel(x+27,y+54,518,46,"Delete "+name+"?",30,aelBone,true);
            AelLabel(x+27,y+103,518,54,
                "This permanently removes this chronicle's progress. Other saves and settings stay unchanged.",
                16,aelDull);
            AelFill(x+27,y+171,520,1,aelBorder);
            if(AelAction(x+27,y+187,247,38,"Cancel  [Esc]",true))
            {
                CancelDeleteChronicle();
                return true;
            }
            // The standard button may receive keyboard activation in IMGUI. A keyboard action
            // never reaches this destructive path, even if the pointer remains over the button.
            var e=Event.current;
            bool pointerRelease=e.rawType==EventType.MouseUp&&e.button==0;
            var danger=new Rect(x+298,y+187,249,38);
            bool over=danger.Contains(e.mousePosition);
            AelFill(danger.x,danger.y,danger.width,danger.height,over?new Color(.54f,.18f,.25f):new Color(.28f,.095f,.15f));
            AelFill(danger.x,danger.y,3,danger.height,aelBlood);
            AelFill(danger.x,danger.y+danger.height-1,danger.width,1,aelBorder);
            AelLabel(danger.x+12,danger.y,danger.width-24,danger.height,"Delete "+name,16,aelBone,true);
            if(GUI.Button(danger,GUIContent.none,aelButton)&&pointerRelease&&over)ConfirmDeleteChronicle();
            return true;
        }
    }
}
