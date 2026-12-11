using System;
using System.Collections.Generic;
using UnityEngine;

namespace TidyRoom
{
    public sealed partial class RoomGame
    {
        [Serializable]
        sealed class SoundSetting
        {
            public AudioClipType type;
            public string clip;
            public float volume,pitchMin,pitchMax;
            [NonSerialized] public AudioClip audio;
        }

        [Serializable]
        sealed class SoundSettings { public SoundSetting[] sounds; }

        readonly Dictionary<AudioClipType,SoundSetting> sounds=new Dictionary<AudioClipType,SoundSetting>();
        readonly Dictionary<AudioClipType,float> lastSound=new Dictionary<AudioClipType,float>();
        readonly List<AudioSource> voices=new List<AudioSource>();

        void LoadSoundSettings()
        {
            var data=Resources.Load<TextAsset>("Audio/SoundSettings");
            foreach(var setting in JsonUtility.FromJson<SoundSettings>(data.text).sounds)
                sounds.Add(setting.type,setting);
        }

        void Sound(AudioClipType type,float minimumInterval=.04f)
        {
            if(PlayerPrefs.GetInt("TidyRoom.Sound",1)==0 || !sounds.TryGetValue(type,out var setting))return;
            if(type==AudioClipType.LevelFail || type==AudioClipType.LevelLose || type==AudioClipType.LevelWin)music.Stop();
            float now=Time.time;
            if(lastSound.TryGetValue(type,out float last) && now-last<minimumInterval)return;
            if(!setting.audio)setting.audio=Clip(setting.clip);
            if(!setting.audio)return;
            var voice=voices.Find(source=>!source.isPlaying);
            if(!voice)
            {
                voice=gameObject.AddComponent<AudioSource>();
                voice.playOnAwake=false;
                voices.Add(voice);
            }
            voice.clip=setting.audio;
            voice.volume=setting.volume;
            voice.pitch=1f+UnityEngine.Random.Range(setting.pitchMin,setting.pitchMax);
            lastSound[type]=now;
            voice.Play();
        }
        void RestartLevelMusic()
        {
            if(music && !music.isPlaying && PlayerPrefs.GetInt("TidyRoom.Music",1)==1 && music.clip)music.Play();
        }
        bool ButtonSoundAt(Vector3 world)
        {
            var root=modal?modal:profileGuide?profileGuide:home?home:levelView;
            RoomButtonSound selected=null;
            foreach(var candidate in root.GetComponentsInChildren<RoomButtonSound>())
                if(candidate.Contains(world) && (!selected || candidate.HitArea<selected.HitArea))selected=candidate;
            return selected && !selected.silent;
        }
    }
}
