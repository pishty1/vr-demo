using System;
using System.Collections.Generic;
using UnityEngine;

namespace FirstShift
{
    public sealed class ShiftRadio
    {
        [Serializable] internal class Line { public string id, text; }
        [Serializable] internal class Script { public Line[] lines; }
        readonly Dictionary<string,string> captions = new();
        readonly Dictionary<string,AudioClip> clips = new();
        readonly AudioSource voice, vent, scanner, task;
        readonly Queue<AudioClip> pending=new();
        readonly AudioSource[] effects = new AudioSource[3];
        int nextEffect;
        bool suspended;
        public bool SoundOn { get; private set; }
        public string Cue { get; private set; }
        public string Caption(string id) => id == null ? "" : captions[id];
        public string TaskCaption(string id)=>captions["task/"+id];
        public void StopTask(){
            pending.Clear();
            task.Stop();task.clip=null;
        }
        public void ReadTask(params string[] keys){
            StopTask();
            if(!SoundOn||suspended)return;
            voice.Stop();
            foreach(string key in keys){
                var clip=Resources.Load<AudioClip>("TaskVoice/"+key);
                if(!clip)throw new InvalidOperationException("Missing task recording "+key);
                pending.Enqueue(clip);
            }
            NextTaskLine();
        }
        void NextTaskLine(){
            if(pending.Count==0)return;
            task.clip=pending.Dequeue();
            if(Application.isPlaying)task.Play();
        }

        public ShiftRadio(Transform head, Transform fan, Transform reader)
        {
            foreach (var clip in Resources.LoadAll<AudioClip>("Radio")) clips.Add(clip.name,clip);
            foreach (var line in JsonUtility.FromJson<Script>(Resources.Load<TextAsset>("Radio/lines").text).lines)
            {
                if (!clips.ContainsKey(line.id)) throw new InvalidOperationException("Missing radio clip "+line.id);
                captions.Add(line.id,line.text);
            }
            foreach(var line in JsonUtility.FromJson<Script>(Resources.Load<TextAsset>("TaskVoice/lines").text).lines)
                captions.Add("task/"+line.id,line.text);
            clips.Add("task/report",Resources.Load<AudioClip>("TaskVoice/report"));
            task=Source("Task narration",head,0);
            task.volume=.78f;
            head.gameObject.AddComponent<AudioListener>();
            voice = Source("Supervisor radio",head,0);
            voice.volume=.78f;
            vent=Source("Extractor sound",fan,1);
            vent.clip=clips["vent"];vent.loop=true;vent.volume=.35f;
            scanner=Source("Parcel scanner sound",reader,1);scanner.clip=clips["scanner"];scanner.volume=.30f;
            for (int i=0;i<effects.Length;i++) effects[i]=Source("Action sound",fan.root,.76f);
            SoundOn=true;
            ApplySound();
        }
        static AudioSource Source(string name,Transform parent,float spatial)
        {
            var obj=new GameObject(name);obj.transform.SetParent(parent,false);
            var source=obj.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=spatial;
            source.dopplerLevel=0;source.minDistance=2;source.maxDistance=18;source.rolloffMode=AudioRolloffMode.Linear;
            return source;
        }
        public void Select(string id)
        {
            if (Cue==id) return;
            voice.Stop();Cue=id;
            voice.clip=id==null ? null : clips[id];
            Replay();
        }
        public void Replay()
        {
            if (Application.isPlaying && SoundOn && !suspended && voice.clip) voice.Play();
        }
        public void Toggle()
        {
            SoundOn=!SoundOn;
            ApplySound();if(SoundOn)Replay();
        }
        public void Suspend(bool value)
        {
            if(suspended==value)return;
            suspended=value;ApplySound();
            if(!value)Replay();
        }
        void ApplySound()
        {
            if(!SoundOn || suspended){
                StopTask();voice.Stop();vent.Stop();scanner.Stop();foreach(var effect in effects)effect.Stop();
            }else if(Application.isPlaying&&!vent.isPlaying)vent.Play();
        }
        public void Tick()
        {
            if(Application.isPlaying&&!task.isPlaying&&pending.Count>0)NextTaskLine();
            vent.volume=Mathf.MoveTowards(vent.volume,voice.isPlaying||task.isPlaying?.13f:.35f,Time.unscaledDeltaTime*.8f);
        }
        public void Scan(){if(Application.isPlaying&&SoundOn&&!suspended){scanner.volume=voice.isPlaying||task.isPlaying?.12f:.30f;scanner.Play();}}
        public void Effect(string id,Vector3 at,float volume=.56f)
        {
            if(!SoundOn||suspended||!Application.isPlaying)return;
            var source=effects[nextEffect++%effects.Length];source.Stop();
            source.transform.position=at;source.clip=clips[id];source.volume=volume;source.Play();
        }
    }
}
