using UnityEngine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        AudioSource cutterBeat,lidBeat,wagonBeat,wheelLoop,hearthLoop;
        float previousSoundHeight=-20;
        int lastCutBeat,lastLidBeat,lastWagonBeat;
        AudioSource MillSource(string name,Vector3 at,float gain,bool loop=false){
            var speaker=WorkPart("Mill sound "+name,at,works).gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake=false;speaker.loop=loop;
            speaker.clip=Resources.Load<AudioClip>("Radio/works-"+name);
            speaker.spatialBlend=1;speaker.rolloffMode=AudioRolloffMode.Linear;
            speaker.minDistance=1.8f;speaker.maxDistance=loop?12:9;
            speaker.volume=gain;speaker.dopplerLevel=0;
            if(loop)worksSounds.Add(speaker);
            return speaker;
        }
        void InstallMillSounds(){
            cutterBeat=MillSource("stamp",new(33,13.32f,-31),.17f);
            lidBeat=MillSource("lid",new(18,7.31f,-13),.16f);
            wagonBeat=MillSource("case",new(71.5f,1.26f,-20),.23f);
            wheelLoop=MillSource("wheels",new(71.5f,1,-20),0,true);
            hearthLoop=MillSource("hearth",new(46,13.5f,-30),.12f,true);
        }
        void StopBeats(){
            cutterBeat.Stop();lidBeat.Stop();wagonBeat.Stop();
        }
        void Beat(AudioSource speaker,int id,ref int previous){
            if(id<=0 || id==previous)return;
            previous=id;
            speaker.pitch=.965f+(id%5)*.0175f;
            if(Application.isPlaying && radio.SoundOn && !pausedBySystem)
                speaker.Play();
        }
        void MachineSounds(){
            var f=factory;
            // A blocked belt can remain at a pitch boundary for many frames.
            // Key each impact by lot, including the brief handoff to the wagon.
            if(f.oven.phase>=.273f)Beat(cutterBeat,f.oven.slots[1],ref lastCutBeat);
            if(f.packing.phase>=3f/23)Beat(lidBeat,f.packing.slots[3],ref lastLidBeat);
            if(f.hoist>=6.15f*7/9){
                wagonBeat.transform.localPosition=new(71.5f,1.26f,-20+(f.loaded-2.5f)*1.64f);
                Beat(wagonBeat,f.hook,ref lastWagonBeat);
            }
            // Isolate sound through the slabs while keeping stair transitions smooth.
            if(Mathf.Abs(walkingHeight-previousSoundHeight)>.08f){
                previousSoundHeight=walkingHeight;
                void Localise(AudioSource source,float reach){
                    float dy=Mathf.Abs(walkingHeight+1.3f-source.transform.localPosition.y);
                    source.maxDistance=Mathf.SmoothStep(reach,4,Mathf.InverseLerp(1.5f,5.5f,dy));
                }
                foreach(var source in worksSounds)Localise(source,12);
                Localise(cutterBeat,9);Localise(lidBeat,9);Localise(wagonBeat,9);
            }
            float leg=f.rail<0?0:Mathf.Repeat(f.rail,6)/6;
            float speed=4*leg*(1-leg);
            wheelLoop.volume=.16f*speed;
            wheelLoop.pitch=.68f+.48f*speed;
            hearthLoop.volume=.105f+.026f*f.oven.Count/f.oven.slots.Length;
        }
    }
}
