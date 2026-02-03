using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class SoundManager : NetworkBehaviour
{
    public static SoundManager Instance;

    [System.Serializable]
    public struct SoundData
    {
        public string name;      
        public AudioClip clip;   
        [Range(0f, 1f)] public float volume; 
    }

    [Header("효과음(SFX) 목록")]
    [SerializeField] private List<SoundData> soundList;

    
    [Header("배경음악(BGM) 목록")]
    [SerializeField] private List<SoundData> bgmList;

    private Dictionary<string, SoundData> soundDictionary = new Dictionary<string, SoundData>();
    private Dictionary<string, SoundData> bgmDictionary = new Dictionary<string, SoundData>();
    private AudioSource bgmSource; 
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        
        foreach (var sound in soundList)
        {
            if (!soundDictionary.ContainsKey(sound.name)) soundDictionary.Add(sound.name, sound);
        }

        
        foreach (var bgm in bgmList)
        {
            if (!bgmDictionary.ContainsKey(bgm.name)) bgmDictionary.Add(bgm.name, bgm);
        }

        
        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.loop = true;          
        bgmSource.spatialBlend = 0f;    
        bgmSource.playOnAwake = false;
    }

   
    public void PlayBGM(string bgmName)
    {
        if (bgmDictionary.TryGetValue(bgmName, out SoundData data))
        {
            
            if (bgmSource.clip == data.clip && bgmSource.isPlaying) return;

            bgmSource.clip = data.clip;
            bgmSource.volume = data.volume; 
            bgmSource.Play();
        }
        else
        {
            Debug.LogWarning($"BGM {bgmName}을(를) 찾을 수 없습니다!");
        }
    }

   
    public void StopBGM()
    {
        bgmSource.Stop();
    }
    
    
    public void PlayNetworkBGM(string bgmName)
    {
        if(IsServer)
        {
            PlayBGMClientRpc(bgmName);
        }
    }

    [ClientRpc]
    private void PlayBGMClientRpc(string bgmName)
    {
        PlayBGM(bgmName);
    }
    public void PlayNetworkSound(string soundName, Vector3 position)
    {
        
        if (!IsServer) return;

        PlaySoundClientRpc(soundName, position);
    }

    
    [ClientRpc]
    private void PlaySoundClientRpc(string soundName, Vector3 position)
    {
        PlayLocalSound(soundName, position);
    }

   
    public void PlayLocalSound(string soundName, Vector3 position)
    {
        if (soundDictionary.TryGetValue(soundName, out SoundData data))
        {
            GameObject soundObj = new GameObject("TempAudio_" + soundName);
            soundObj.transform.position = position;
            
            AudioSource source = soundObj.AddComponent<AudioSource>();
            source.clip = data.clip;
            source.volume = data.volume;
            source.spatialBlend = 100f; 
            source.minDistance = 300f;  
            source.maxDistance = 500f; 
            
            source.Play();

            Destroy(soundObj, data.clip.length);
        }
        else
        {
            Debug.LogWarning($"사운드 {soundName}을(를) 찾을 수 없습니다!");
        }
    }
    
    public void StopNetworkBGM()
    {
        
        if (IsServer)
        {
            StopBGMClientRpc();
        }
    }

    
    [ClientRpc]
    private void StopBGMClientRpc()
    {
        StopBGM();
    }
}
