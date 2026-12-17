using UnityEngine;
using UnityEngine.Profiling;

public partial class Saltmere
{
    bool performance;
    float sampleSeconds;
    int sampleFrames;
    readonly float[] frameTimes=new float[512];
    readonly FrameTiming[] timing=new FrameTiming[1];
    readonly string[] performanceRows=new string[6];
    float frameBudget;
    static string Timing(double ms)=>ms>0?ms.ToString("0.0"):"—";
    void UpdatePerformance(){
        if(!running||state==null){performance=false;return;}
        if(!chatOpen&&Input.GetKeyDown(KeyCode.F3)){
            performance=!performance;
            sampleSeconds=0;sampleFrames=0;
            performanceRows[0]=null;
        }
        if(!performance)return;
        if(menu||map||terminal||inventory){sampleSeconds=0;sampleFrames=0;return;}
        bool supported=FrameTimingManager.IsFeatureEnabled();
        if(supported)FrameTimingManager.CaptureFrameTimings();
        float dt=Time.unscaledDeltaTime;
        if(dt<=0)return;
        frameTimes[sampleFrames++]=dt*1000;
        sampleSeconds+=dt;
        if(sampleSeconds<1&&sampleFrames<frameTimes.Length)return;
        System.Array.Sort(frameTimes,0,sampleFrames);
        float p95=frameTimes[Mathf.CeilToInt(sampleFrames*.95f)-1];
        frameBudget=p95/(1000f/60);
        bool hasTiming=supported&&FrameTimingManager.GetLatestTimings(1,timing)>0;
        string cpu=hasTiming?Timing(timing[0].cpuFrameTime):"—";
        string gpu=hasTiming?Timing(timing[0].gpuFrameTime):"—";
        performanceRows[0]=(sampleFrames/sampleSeconds).ToString("0.0")+" FPS    ·    P95  "+p95.ToString("0.0")+" ms";
        performanceRows[1]="CPU  "+cpu+"     GPU  "+gpu+" ms";
        long allocated=Profiler.GetTotalAllocatedMemoryLong();
        performanceRows[2]="Unity   "+(allocated>0?(allocated>>20)+" MiB":"—");
        performanceRows[3]=T("Ячейки|Комірки|Cells|Komórki")+"   "+world.VisibleCells+" / "+world.TotalCells+"     HLOD  "+world.PackedBlocks;
        performanceRows[4]=T("Фасады|Фасади|Facades|Fasady")+"   "+world.ResidentFacades+" / "+world.TotalFacades;
        performanceRows[5]=T("В очереди|У черзі|Pending|W kolejce")+"   "+world.PendingFacades;
        sampleSeconds=0;sampleFrames=0;
    }
    void DrawPerformance(){
        if(!performance||Event.current.type!=EventType.Repaint)return;
        Glass(new Rect(20,274,225,172),Tide);
        if(performanceRows[0]==null){
            ui.Text(new Rect(32,280,201,23),"F3    /    "+T("Замер…|Вимірювання…|Sampling…|Pomiar…"),14,TextAnchor.MiddleLeft,Tide);
            return;
        }
        for(int i=0;i<performanceRows.Length;i++)
            ui.Text(new Rect(32,280+i*25,201,23),performanceRows[i],i==0?14:13,TextAnchor.MiddleLeft,i==0?Tide:ui.White,i==0);
        // 16.67 ms target sits at the midpoint of the 0–33.33 ms scale.
        Meter(new Rect(32,434,201,4),Mathf.Clamp01(frameBudget*.5f),frameBudget>1?ui.Warm:Tide,2);
    }
}
