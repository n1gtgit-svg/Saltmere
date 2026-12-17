using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Retarget supplied Humanoid clips to the Character Pack rig. Root motion stays disabled.
// The procedural gait is a fallback only for missing or invalid clip imports.
public sealed class SaltmereAvatarMotion : MonoBehaviour
{
    Transform actor, pelvis, torso;
    Transform[] bones;
    Quaternion[] rest;
    Quaternion pelvisRest,torsoRest;
    Vector3 pelvisPosition,previous;
    float phase,weight,speed;
    bool ready;
    public bool Riding,Swimming;
    Transform spine,neck;
    Transform[] arms=new Transform[4],legs=new Transform[4];
    Transform[] hands=new Transform[2],feet=new Transform[2];
    float swimPhase,blend,bank,reachTime,airHeight,liftSpeed,lastRise;
    Vector3 reachPoint;
    public void Reach(Vector3 point){reachPoint=point;reachTime=.56f;}
    public float Surface(float floor,float rise,bool wet,bool riding){
        float dt=Mathf.Min(.08f,Time.deltaTime);
        blend=Mathf.MoveTowards(blend,wet?1:0,dt*(wet?2.45f:3.3f));
        float w=Mathf.SmoothStep(0,1,blend);
        if(!riding||!actor||(actor.position-previous).sqrMagnitude>16){
            airHeight=rise;liftSpeed=0;
        }else{
            float vx=Mathf.Abs(actor.position.x-previous.x)/Mathf.Max(.001f,dt);
            if(lastRise>.43f&&rise<lastRise&&vx>5.5f&&airHeight<=lastRise+.001f&&liftSpeed==0)
                liftSpeed=Mathf.Min(3.1f,vx*.28f);
            liftSpeed-=9.81f*dt;
            airHeight+=liftSpeed*dt;
            if(airHeight<=rise){airHeight=rise;liftSpeed=0;}
        }
        lastRise=rise;
        float shore=wet?-.62f:floor+airHeight;
        return Mathf.Lerp(shore,-1.98f+.14f*Mathf.Clamp01(speed/2.5f)+.037f*Mathf.Sin(swimPhase*2),w);
    }
    void Pose(float dt,float deltaYaw){
        float w=Mathf.SmoothStep(0,1,blend);
        float glide=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,2.4f,speed));
        bank=Mathf.Lerp(bank,Mathf.Clamp(-deltaYaw/dt*.032f,-7,7)*glide,1-Mathf.Exp(-7*dt));
        if(spine)spine.rotation=Quaternion.AngleAxis(bank,actor.forward)*spine.rotation;
        if(reachTime>0){
            reachTime=Mathf.Max(0,reachTime-dt);
            float amount=Mathf.Sin(Mathf.PI*reachTime/.56f)*(1-w);
            if(spine)spine.rotation=Quaternion.AngleAxis(amount*11,actor.right)*spine.rotation;
            if(arms[1])AimBone(arms[1],arms[3],reachPoint-arms[1].position,amount*.82f);
            if(arms[3])AimBone(arms[3],hands[1],reachPoint-arms[3].position,amount);
        }
        if(w<=0)return;
        swimPhase=Mathf.Repeat(swimPhase+dt*Mathf.Lerp(2.15f,4.35f,glide),Mathf.PI*2);
        float sweep=Mathf.Sin(swimPhase),pull=Mathf.Cos(swimPhase);
        float angle=w*(10+42*glide+3*pull);
        if(pelvis)pelvis.rotation=Quaternion.AngleAxis(angle,actor.right)*pelvis.rotation;
        if(neck)neck.rotation=Quaternion.AngleAxis(-angle*.79f,actor.right)*neck.rotation;
        for(int i=0;i<2;i++){
            float side=i==0?-1:1;
            float kick=side*Mathf.Sin(swimPhase*2);
            Vector3 outwards=actor.right*side;
            AimBone(arms[i],arms[i+2],actor.forward*(.21f+glide*(.29f+pull*.72f))+outwards*(.64f+sweep*.33f)-actor.up*(.35f-.18f*glide),w);
            AimBone(arms[i+2],hands[i],actor.forward*(.67f+.48f*pull)-outwards*(.29f-sweep*.43f)-actor.up*(.34f+.27f*sweep),w);
            AimBone(legs[i],legs[i+2],-actor.up*(1-.63f*glide+.24f*kick)-actor.forward*(.19f+.81f*glide-.15f*kick)+outwards*.11f,w);
            AimBone(legs[i+2],feet[i],-actor.forward*(.4f+.62f*glide)-actor.up*(.69f-.64f*glide+.41f*kick),w);
        }
    }
    void AimBone(Transform a,Transform b,Vector3 direction,float w){
        if(a&&b&&direction.sqrMagnitude>.00001f)
            a.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(b.position-a.position,direction),w)*a.rotation;
    }
    PlayableGraph graph;
    AnimationMixerPlayable mixer;
    AnimationClipPlayable[] motions;
    static AnimationClip[] cachedClips;
    float previousYaw,turn,turnVelocity;
    // Network positions arrive in discrete snapshots. Sampling them every rendering frame
    // creates alternating fast/idle animation states even while the actor moves smoothly.
    Vector3 samplePosition;
    float sampleElapsed,targetSpeed,speedSmoothVelocity;
    const float VelocitySampleInterval=.13f;
    static readonly string[] ClipNames={"HumanM@Idle01","HumanM@Walk01_Forward","HumanM@Run01_Forward","HumanM@Turn01_Left","HumanM@Turn01_Right"};
    static AnimationClip[] LoadClips(){
        if(cachedClips!=null)return cachedClips;
        var result=new AnimationClip[ClipNames.Length];
        for(int i=0;i<ClipNames.Length;i++){
            foreach(var clip in Resources.LoadAll<AnimationClip>("SaltmereVisuals/Motion/"+ClipNames[i]))
                if(clip&&clip.humanMotion&&!clip.name.StartsWith("__preview__")){result[i]=clip;break;}
        }
        cachedClips=result;return result;
    }
    bool InitializeClips(Animator animator){
        var clips=LoadClips();if(!clips[0]||!clips[1]||!clips[2])return false;
        animator.enabled=true;animator.applyRootMotion=false;animator.runtimeAnimatorController=null;
        animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        graph=PlayableGraph.Create("Saltmere humanoid locomotion");graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        mixer=AnimationMixerPlayable.Create(graph,clips.Length);motions=new AnimationClipPlayable[clips.Length];
        for(int i=0;i<clips.Length;i++)if(clips[i]){
            motions[i]=AnimationClipPlayable.Create(graph,clips[i]);motions[i].SetApplyFootIK(true);
            graph.Connect(motions[i],0,mixer,i);mixer.SetInputWeight(i,i==0?1f:0f);
        }
        var output=AnimationPlayableOutput.Create(graph,"Character",animator);output.SetSourcePlayable(mixer);
        graph.Play();return true;
    }
    void UpdateClips(float dt,float deltaYaw){
        // Continuously cross-fade between idle, walk and run, with a normalized mixer.
        // A small dead zone prevents visible foot shuffling while standing still.
        float motion=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.15f,.95f,speed));
        motion*=1-Mathf.SmoothStep(0,1,blend);
        float run=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(2.6f,4.7f,speed));
        float angularVelocity=Mathf.Clamp(deltaYaw/Mathf.Max(dt,.001f),-180f,180f);
        float desiredTurn=speed<.45f&&Mathf.Abs(angularVelocity)>28f
            ?Mathf.Clamp(angularVelocity/240f,-.5f,.5f):0f;
        turn=Mathf.SmoothDamp(turn,desiredTurn,ref turnVelocity,.24f,3f,dt);
        float left=motions[3].IsValid()?Mathf.Max(0f,-turn)*(1f-motion):0f;
        float right=motions[4].IsValid()?Mathf.Max(0f,turn)*(1f-motion):0f;
        float idle=(1f-motion)*(1f-left-right);
        float walk=motion*(1f-run);
        float sprint=motion*run;
        float sum=Mathf.Max(.0001f,idle+walk+sprint+left+right);
        mixer.SetInputWeight(0,idle/sum);
        mixer.SetInputWeight(1,walk/sum);
        mixer.SetInputWeight(2,sprint/sum);
        mixer.SetInputWeight(3,left/sum);
        mixer.SetInputWeight(4,right/sum);
        motions[1].SetSpeed(Mathf.Clamp(speed/1.9f,.78f,1.20f));
        motions[2].SetSpeed(Mathf.Clamp(speed/4.7f,.80f,1.18f));
    }



    public void Initialize(Transform owner, GameObject model)
    {
        actor=owner;
        var animator=model.GetComponentInChildren<Animator>(true);
        if(!animator || !animator.avatar || !animator.avatar.isValid || !animator.isHuman){
            Debug.LogWarning("Saltmere: humanoid rig unavailable; imported avatar remains static.");return;
        }
        previous=actor.position;samplePosition=actor.position;sampleElapsed=0f;
        targetSpeed=0f;speedSmoothVelocity=0f;turnVelocity=0f;
        previousYaw=actor.eulerAngles.y;
        spine=animator.GetBoneTransform(HumanBodyBones.Spine);
        neck=animator.GetBoneTransform(HumanBodyBones.Neck);
        var swimIds=new[]{HumanBodyBones.LeftUpperArm,HumanBodyBones.RightUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.RightLowerArm,
            HumanBodyBones.LeftUpperLeg,HumanBodyBones.RightUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.RightLowerLeg};
        for(int i=0;i<4;i++){arms[i]=animator.GetBoneTransform(swimIds[i]);legs[i]=animator.GetBoneTransform(swimIds[i+4]);}
        hands[0]=animator.GetBoneTransform(HumanBodyBones.LeftHand);hands[1]=animator.GetBoneTransform(HumanBodyBones.RightHand);
        feet[0]=animator.GetBoneTransform(HumanBodyBones.LeftFoot);feet[1]=animator.GetBoneTransform(HumanBodyBones.RightFoot);
        pelvis=animator.GetBoneTransform(HumanBodyBones.Hips);
        if(InitializeClips(animator)){ready=true;return;}
        Debug.LogWarning("Saltmere: humanoid clips missing or invalid; using fallback gait.");
        var ids=new[]{HumanBodyBones.LeftUpperArm,HumanBodyBones.RightUpperArm,HumanBodyBones.LeftUpperLeg,HumanBodyBones.RightUpperLeg,
            HumanBodyBones.LeftLowerLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.LeftLowerArm,HumanBodyBones.RightLowerArm,
            HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot};
        bones=new Transform[ids.Length];rest=new Quaternion[ids.Length];
        for(int i=0;i<ids.Length;i++)bones[i]=animator.GetBoneTransform(ids[i]);
        for(int i=0;i<6;i++)if(!bones[i])return;
        // Relax arms out of the calibration pose before storing local rest rotations.
        for(int i=0;i<2;i++){
            var lower=bones[6+i];if(!lower)continue;
            var direction=lower.position-bones[i].position;
            var down=actor.TransformDirection(new Vector3(i==0?-.19f:.19f,-1f,.07f));
            if(direction.sqrMagnitude>.000001f)bones[i].rotation=Quaternion.FromToRotation(direction,down)*bones[i].rotation;
        }
        for(int i=0;i<bones.Length;i++)if(bones[i])rest[i]=bones[i].localRotation;
        pelvis=animator.GetBoneTransform(HumanBodyBones.Hips);torso=animator.GetBoneTransform(HumanBodyBones.Spine);
        if(pelvis){pelvisRest=pelvis.localRotation;pelvisPosition=pelvis.localPosition;}
        if(torso)torsoRest=torso.localRotation;
        animator.applyRootMotion=false;
        // Manual bone animation owns the pose only if the prefab has no actual controller.
        if(animator.runtimeAnimatorController==null)animator.enabled=false;
        previous=actor.position;ready=true;
    }
    void OnEnable(){blend=bank=reachTime=liftSpeed=lastRise=airHeight=0;if(actor){previous=actor.position;samplePosition=actor.position;sampleElapsed=0f;
        previousYaw=actor.eulerAngles.y;weight=0;speed=0;targetSpeed=0;speedSmoothVelocity=0;phase=0;turn=0;turnVelocity=0;}
        if(graph.IsValid())graph.Play();}
    void OnDisable(){if(graph.IsValid())graph.Stop();}
    void OnDestroy(){if(graph.IsValid())graph.Destroy();}
    Quaternion Around(Transform bone,Quaternion original,Vector3 axis,float angle)
    {return Quaternion.AngleAxis(angle,bone.parent.InverseTransformDirection(axis))*original;}
    void Bone(int i,float angle){if(bones[i]&&bones[i].parent)bones[i].localRotation=Around(bones[i],rest[i],actor.right,angle);}
    void LateUpdate()
    {
        if(!ready||!actor)return;
        float dt=Mathf.Max(.0001f,Time.deltaTime);
        Vector3 position=actor.position;
        Vector3 frameDelta=position-previous;
        previous=position;frameDelta.y=0f;
        if(frameDelta.sqrMagnitude>16f){
            // Zone changes / teleport must not play a single frame of sprinting.
            samplePosition=position;sampleElapsed=0f;targetSpeed=0f;speed=0f;
            speedSmoothVelocity=0f;phase=0f;weight=0f;
            // Do not blend the last zone's turn into the new spawn orientation.
            previousYaw=actor.eulerAngles.y;turn=0f;turnVelocity=0f;
        }else{
            sampleElapsed+=dt;
            if(sampleElapsed>=VelocitySampleInterval){
                Vector3 displacement=position-samplePosition;displacement.y=0f;
                float measured=displacement.magnitude/sampleElapsed;
                targetSpeed=displacement.sqrMagnitude>16f?0f:Mathf.Clamp(measured,0f,6f);
                if(targetSpeed<.10f)targetSpeed=0f;
                samplePosition=position;
                sampleElapsed=0f;
            }
            speed=Mathf.SmoothDamp(speed,targetSpeed,ref speedSmoothVelocity,targetSpeed<speed?.115f:.155f,18f,dt);
            if(speed<.06f)speed=0f;
        }
        if(Riding){speed=targetSpeed=speedSmoothVelocity=turn=turnVelocity=0;previousYaw=actor.eulerAngles.y;}
        float deltaYaw=Mathf.DeltaAngle(previousYaw,actor.eulerAngles.y);previousYaw=actor.eulerAngles.y;
        if(graph.IsValid()){UpdateClips(dt,deltaYaw);Pose(dt,deltaYaw);return;}
        float run=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2f,5.4f,speed));
        weight=Mathf.MoveTowards(weight,Mathf.Clamp01(speed/.8f),dt*4.5f);
        phase=Mathf.Repeat(phase+dt*Mathf.Lerp(5.5f,13.4f,run)*weight,Mathf.PI*2);
        float wave=Mathf.Sin(phase),other=-wave,stride=Mathf.Lerp(23f,47f,run)*weight;
        float kneeL=-Mathf.Lerp(34f,67f,run)*Mathf.Max(0f,-wave)*weight,kneeR=-Mathf.Lerp(34f,67f,run)*Mathf.Max(0f,-other)*weight;
        Bone(0,-Mathf.Lerp(20f,39f,run)*wave*weight);Bone(1,-Mathf.Lerp(20f,39f,run)*other*weight);
        Bone(2,stride*wave);Bone(3,stride*other);Bone(4,kneeL);Bone(5,kneeR);
        Bone(6,(12f+run*39f+wave*8f)*weight);Bone(7,(12f+run*39f+other*8f)*weight);
        Bone(8,(-kneeL*.52f-stride*wave*.38f));Bone(9,(-kneeR*.52f-stride*other*.38f));
        if(pelvis&&pelvis.parent){
            float bounce=(Mathf.Abs(Mathf.Cos(phase))-.5f)*Mathf.Lerp(.022f,.075f,run)*weight;
            pelvis.localPosition=pelvisPosition+pelvis.parent.InverseTransformVector(actor.up*bounce);
            pelvis.localRotation=Around(pelvis,pelvisRest,actor.up,Mathf.Sin(phase)*4.0f*weight);
        }
        if(torso&&torso.parent){
            var turn=Around(torso,torsoRest,actor.up,-wave*5.2f*weight);
            torso.localRotation=Around(torso,turn,actor.right,-Mathf.Lerp(2,8,run)*weight);
        }
        Pose(dt,deltaYaw);
    }
}
