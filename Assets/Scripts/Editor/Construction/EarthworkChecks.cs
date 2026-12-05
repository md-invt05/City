using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CityLab.Construction;
using UnityEditor;
using UnityEngine;
namespace CityLab.Editor.Construction
{
    [InitializeOnLoad]
    public static class EarthworkChecks
    {
        const string Key="Construction.EarthworkChecks";
        static EarthworkChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){SessionState.SetBool(Key,false);new GameObject("Earthwork probe").AddComponent<EarthworkProbe>();}};}
        [MenuItem("Tools/Construction/23 Check Soil Surface and Cutting Edge")]
        static void Run(){ConstructionPreparation.RequireEdit();Application.runInBackground=true;EditorApplication.isPaused=false;SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
    }
    public sealed class EarthworkProbe:MonoBehaviour
    {
        public string Progress;
        readonly List<string> report=new List<string>();int failures;
        void OnEnable(){Application.runInBackground=true;EditorApplication.update+=Pump;}
        void OnDisable()=>EditorApplication.update-=Pump;
        void Pump(){if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
        void Check(bool ok,string text){report.Add((ok?"PASS: ":"FAIL: ")+text);if(!ok)failures++;}
        IEnumerator Start()
        {
            yield return new WaitForSeconds(2);
            var dig=DeformableTerrain.Active.Single(t=>t.name=="ExcavationZone");
            var point=new Vector3(169,0,37);
            float removed=dig.Dig(point,1,.5f,2,-1);dig.Flush();yield return new WaitForFixedUpdate();
            Check(removed>.1f && dig.Height(point)<-.4f,"Local Dig changes geometry: "+removed+" m3, height "+dig.Height(point));
            bool hit=Physics.Raycast(point+Vector3.up*4,Vector3.down,out var ray,8);
            Check(hit && ray.collider.GetComponent<DeformableTerrain>()==dig && ray.point.y<-.4f,"Collider follows pit, no old flat floor: "+(hit?ray.collider.name+" "+ray.point.y:"miss"));
            float added=dig.Deposit(point,1,removed);dig.Flush();
            Check(Mathf.Abs(removed-added)<.0001f && System.Math.Abs(dig.VolumeChange)<.0001,"Dig/deposit volume balance "+dig.VolumeChange);
            dig.ResetTerrain();Check(Mathf.Abs(dig.Height(point))<.001f,"Reset exact initial surface");
            var e=FindFirstObjectByType<ExcavatorController>(); e.ExternalSimulation=true;
            var soil=e.bucket.earthwork;
            for(int i=0;i<240;i++)
            {
                Progress="Cutting approach "+i;
                e.Step(new ConstructionInputFrame{Brake=true,Boom=i<160?-1:0,Arm=i<160?-.75f:0,Bucket=i<160?-.337f:.5f},Time.fixedDeltaTime);
                if(i%10==0)report.Add("t="+(i*.02f).ToString("F2")+" edge="+soil.cuttingEdge.position.ToString("F3")+" angles="+e.Boom+","+e.Arm+","+e.Curl+" soil="+soil.soil.Volume+" blocked="+e.BlockedReason);
                yield return new WaitForFixedUpdate();
            }
            Check(soil.soil.Volume>0,"Real moving bucket removes soil: "+soil.soil.Volume);
            CityValidation.Capture(Camera.main,ConstructionPreparation.Reports+"/EarthworkCuttingDiagnostic.png");
            File.WriteAllText(ConstructionPreparation.Reports+"/EarthworkDevelopmentChecks.md","# Development checks — not final acceptance\n\n"+string.Join("\n\n",report)+"\n\nFailures: "+failures);
            Debug.Log("EARTHWORK_DEVELOPMENT_CHECKS: Failures="+failures);EditorApplication.isPlaying=false;
        }
    }
}
