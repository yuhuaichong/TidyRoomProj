using System;
using System.Collections.Generic;
using UnityEngine;

namespace LxHdCode
{
    public sealed partial class ChamberSession
    {
        [Serializable]
        sealed class AudioSetting
        {
            public SoundSampleKind type;
            public string clip;
            public float volume,pitchMin,pitchMax;
            [NonSerialized] public AudioClip audio;
        }

        [Serializable]
        sealed class AudioPreferences { public AudioSetting[] sounds; }

        readonly Dictionary<SoundSampleKind,AudioSetting> soundsEntry=new Dictionary<SoundSampleKind,AudioSetting>();
        readonly Dictionary<SoundSampleKind,float> latestAudio=new Dictionary<SoundSampleKind,float>();
        readonly List<AudioSource> voicesEntry=new List<AudioSource>();

        void FetchAudioPreferences()
        {
            var recordEntry=Resources.Load<TextAsset>("Audio/SoundSettings");
            foreach(var settingEntry in JsonUtility.FromJson<AudioPreferences>(recordEntry.text).sounds)
                soundsEntry.Add(settingEntry.type,settingEntry);
        }

        void Audio(SoundSampleKind kindEntryEntry,float lowerLimitPeriod=.04f)
        {
            if(PlayerPrefs.GetInt("TidyRoom.Sound",1)==0 || !soundsEntry.TryGetValue(kindEntryEntry,out var settingEntry))return;
            if(kindEntryEntry==SoundSampleKind.StageFail || kindEntryEntry==SoundSampleKind.StageLose || kindEntryEntry==SoundSampleKind.StageVictory)melody.Stop();
            float nowEntry=Time.time;
            if(latestAudio.TryGetValue(kindEntryEntry,out float latest) && nowEntry-latest<lowerLimitPeriod)return;
            if(!settingEntry.audio)settingEntry.audio=SampleEntry(settingEntry.clip);
            if(!settingEntry.audio)return;
            var voiceEntry=voicesEntry.Find(originEntryEntry=>!originEntryEntry.isPlaying);
            if(!voiceEntry)
            {
                voiceEntry=gameObject.AddComponent<AudioSource>();
                voiceEntry.playOnAwake=false;
                voicesEntry.Add(voiceEntry);
            }
            voiceEntry.clip=settingEntry.audio;
            voiceEntry.volume=settingEntry.volume;
            voiceEntry.pitch=1f+UnityEngine.Random.Range(settingEntry.pitchMin,settingEntry.pitchMax);
            latestAudio[kindEntryEntry]=nowEntry;
            voiceEntry.Play();
        }
        void RestartStageMelody()
        {
            if(melody && !melody.isPlaying && PlayerPrefs.GetInt("TidyRoom.Music",1)==1 && melody.clip)melody.Play();
        }
        bool ControlAudioOn(Vector3 sceneEntryEntry)
        {
            var baseEntry=popupEntryEntry?popupEntryEntry:identityWalkthrough?identityWalkthrough:homeEntry?homeEntry:levelView;
            ChamberControlAudio chosen=null;
            foreach(var candidateEntry in baseEntry.GetComponentsInChildren<ChamberControlAudio>())
                if(candidateEntry.ContainsEntry(sceneEntryEntry) && (!chosen || candidateEntry.HitRegion<chosen.HitRegion))chosen=candidateEntry;
            return chosen && !chosen.silent;
        }
    }
}
