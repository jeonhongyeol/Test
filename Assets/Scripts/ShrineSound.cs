using System;
using UnityEngine;
namespace FirstShrine {
 public sealed class ShrineSound : MonoBehaviour {
  AudioSource effects,voice,bgm;
  AudioClip tap,reveal,seal;
  volatile int initialized=-2;
  string pending;
  float deadline;
  bool paused;
#if UNITY_ANDROID && !UNITY_EDITOR
  AndroidJavaObject tts;
  InitListener listener;
  [UnityEngine.Scripting.Preserve]
  sealed class InitListener : AndroidJavaProxy {
   readonly ShrineSound owner;
   public InitListener(ShrineSound owner):base("android.speech.tts.TextToSpeech$OnInitListener"){this.owner=owner;}
   [UnityEngine.Scripting.Preserve]
   public void onInit(int status){owner.initialized=status;}
  }
#endif
  public Action<string> Status;
  public bool Effects { get {return PlayerPrefs.GetInt("sound",1)==1;} }
  public bool Music { get {return PlayerPrefs.GetInt("music",0)==1;} }
  void Awake(){
   effects=Source(.55f); voice=Source(.9f); bgm=Source(.28f);
   tap=Resources.Load<AudioClip>("Audio/Tap"); reveal=Resources.Load<AudioClip>("Audio/Reveal"); seal=Resources.Load<AudioClip>("Audio/Seal");
   bgm.clip=Resources.Load<AudioClip>("Audio/Nightfall"); bgm.loop=true; RefreshMusic();
  }
  AudioSource Source(float volume){
   var a=gameObject.AddComponent<AudioSource>(); a.playOnAwake=false; a.spatialBlend=0; a.volume=volume; return a;
  }
  public void ToggleEffects(){PlayerPrefs.SetInt("sound",Effects?0:1); PlayerPrefs.Save(); if(!Effects)effects.Stop(); else Tap();}
  public void ToggleMusic(){PlayerPrefs.SetInt("music",Music?0:1); PlayerPrefs.Save(); RefreshMusic();}
  void RefreshMusic(){if(Music&&!paused&&bgm.clip!=null){ if(!bgm.isPlaying)bgm.Play(); }else bgm.Pause();}
  public void Tap(){Play(tap);}
  public void Reveal(){Play(reveal);}
  public void Seal(){Play(seal);}
  void Play(AudioClip clip){if(Effects&&clip!=null)effects.PlayOneShot(clip);}
  public void Speak(Reading r){
   StopVoice();
   var bundled=Resources.Load<AudioClip>("Narration/"+r.card_id);
   if(bundled!=null){voice.clip=bundled;voice.Play();Status?.Invoke("해온의 낭독을 재생 중");return;}
#if UNITY_ANDROID && !UNITY_EDITOR
   pending=r.voice_script_ko; deadline=Time.realtimeSinceStartup+6;
   Status?.Invoke("기기의 한국어 음성을 확인하고 있어요.");
   if(tts==null){
    try{
     initialized=-2;
     using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
     using(var activity=unity.GetStatic<AndroidJavaObject>("currentActivity")){
      listener=new InitListener(this);
      tts=new AndroidJavaObject("android.speech.tts.TextToSpeech",activity,listener);
     }
    }catch(Exception){initialized=-1;}
   }
#else
   Status?.Invoke("이 콘텐츠에는 아직 내장 낭독이 없어요. 아래 대본을 읽을 수 있어요.");
#endif
  }
  void Update(){
#if UNITY_ANDROID && !UNITY_EDITOR
   if(string.IsNullOrEmpty(pending))return;
   if(initialized==0&&tts!=null){
    var script=pending; pending=null;
    try{
     using(var locale=new AndroidJavaObject("java.util.Locale","ko","KR")){
      if(tts.Call<int>("setLanguage",locale)<0){Status?.Invoke("기기에 한국어 음성이 없어요. 자막은 아래에서 읽을 수 있어요.");return;}
     }
     if(!SelectOfflineKorean()){
      Status?.Invoke("한국어 오프라인 음성이 없어요. 기기의 TTS 설정에서 한국어를 설치해 주세요.");return;
     }
     tts.Call<int>("setSpeechRate",.91f);
     int result;
     using(var options=new AndroidJavaObject("android.os.Bundle")){
      result=tts.Call<int>("speak",script,0,options,"shrine-"+Guid.NewGuid().ToString("N"));
     }
     Status?.Invoke(result==0?"기기의 한국어 음성으로 낭독을 시작했어요.":"낭독을 시작하지 못했어요. 아래 대본을 읽을 수 있어요.");
    }catch(Exception){Status?.Invoke("낭독을 시작하지 못했어요. 아래 대본을 읽을 수 있어요.");}
   }else if(initialized!=-2||Time.realtimeSinceStartup>deadline){
    pending=null; Status?.Invoke("읽어주는 음성을 준비하지 못했어요. 아래 대본은 이용할 수 있어요.");
   }
#endif
  }
#if UNITY_ANDROID && !UNITY_EDITOR
  bool SelectOfflineKorean(){
   using(var current=tts.Call<AndroidJavaObject>("getVoice"))if(Usable(current))return true;
   using(var voices=tts.Call<AndroidJavaObject>("getVoices")){
    if(voices==null)return false;
    using(var iterator=voices.Call<AndroidJavaObject>("iterator")){
     while(iterator!=null&&iterator.Call<bool>("hasNext")){
      using(var candidate=iterator.Call<AndroidJavaObject>("next")){
       if(Usable(candidate)&&tts.Call<int>("setVoice",candidate)==0)return true;
      }
     }
    }
   }
   return false;
  }
  static bool Usable(AndroidJavaObject candidate){
   if(candidate==null||candidate.Call<bool>("isNetworkConnectionRequired"))return false;
   using(var locale=candidate.Call<AndroidJavaObject>("getLocale")){
    if(locale==null||locale.Call<string>("getLanguage")!="ko")return false;
   }
   using(var features=candidate.Call<AndroidJavaObject>("getFeatures")){
    return features==null||!features.Call<bool>("contains","notInstalled");
   }
  }
#endif
  public void StopVoice(){
   pending=null; if(voice!=null)voice.Stop();
#if UNITY_ANDROID && !UNITY_EDITOR
   if(initialized==0&&tts!=null)try{tts.Call<int>("stop");}catch(Exception){}
#endif
  }
  void OnApplicationPause(bool value){paused=value;if(value)StopVoice();if(bgm!=null)RefreshMusic();}
  void OnDestroy(){
#if UNITY_ANDROID && !UNITY_EDITOR
   if(tts!=null){try{tts.Call("shutdown");}catch(Exception){} tts.Dispose();}
#endif
  }
 }
}
