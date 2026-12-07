using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Obj = UnityEngine.Object;

[InitializeOnLoad]
static class IdleLoopCheckTemp
{
    const string Dir = "Temp/PistolIdleCheck/";
    const string Flag = "SP.PistolIdleCheck";
    const string Path = "Assets/Animations/Pistol/Pistol_Idle.anim";
    static void Log(string s) => File.AppendAllText(Dir+"result.txt",s+"\n");
    static IdleLoopCheckTemp()
    {
        EditorApplication.update += () => {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(Dir+"run"))return;
            File.Delete(Dir+"run");
            try {
                var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Path);
                var settings=AnimationUtility.GetAnimationClipSettings(clip);
                Log("Existing loop="+settings.loopTime+" length="+clip.length+" dirty="+EditorUtility.IsDirty(clip));
                if(!settings.loopTime){
                    Undo.RecordObject(clip,"Loop Pistol Idle");
                    settings.loopTime=true;
                    AnimationUtility.SetAnimationClipSettings(clip,settings);
                    EditorUtility.SetDirty(clip);
                    AssetDatabase.SaveAssetIfDirty(clip);
                }
                Log("Saved loop="+clip.isLooping);
                if(SceneManager.GetActiveScene().name!="SPScene")throw new Exception("Expected SPScene");
                SessionState.SetBool(Flag,true);
                EditorApplication.EnterPlaymode();
            }catch(Exception e){Log("FAIL "+e);}
        };
        EditorApplication.playModeStateChanged += state => {
            if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Flag,false))return;
            SessionState.SetBool(Flag,false);
            try{Obj.FindAnyObjectByType<PlayerInteraction>().StartCoroutine(Test());}
            catch(Exception e){Finish("FAIL "+e);}
        };
    }
    static void Finish(string s){Log(s);EditorApplication.ExitPlaymode();}
    static IEnumerator Test(){
        yield return new WaitForSecondsRealtime(.55f);
        foreach(var popup in Obj.FindObjectsByType<DialoguePopup>())popup.Continue();
        var gun=Obj.FindObjectsByType<Gun>().Single(g=>g.name=="Pistol");
        Obj.FindAnyObjectByType<WeaponLoadout>().Unlock(gun.weaponItem);
        var a=gun.weaponAnimator;
        var r=(RectTransform)a.transform;
        yield return null;yield return null;
        float end=Time.realtimeSinceStartup+9;
        float[] min={999,999},max={-999,-999};
        while(Time.realtimeSinceStartup<end){
            var st=a.GetCurrentAnimatorStateInfo(0);
            if(!st.IsName("Idle")||!st.loop||a.GetCurrentAnimatorClipInfo(0).First().clip.name!="Pistol_Idle"){
                Finish("FAIL wrong or non-looping state");yield break;
            }
            int n=Mathf.FloorToInt(st.normalizedTime);
            if(n>=2){
                Log("Cycle 1 Y "+min[0]+" to "+max[0]+", cycle 2 Y "+min[1]+" to "+max[1]+", elapsed cycles "+st.normalizedTime);
                Finish(min.All(y=>y < -6.8f)&&max.All(y=>y > -.2f)?"PASS":"FAIL motion");
                yield break;
            }
            min[n]=Mathf.Min(min[n],r.anchoredPosition.y);
            max[n]=Mathf.Max(max[n],r.anchoredPosition.y);
            yield return null;
        }
        Finish("FAIL timeout");
    }
}
