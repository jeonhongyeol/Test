using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Android;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace FirstShrine {
 public static class ShrineBuild {
  const string Scene="Assets/Scenes/FirstShrine.unity";
  [MenuItem("첫신당/Android 테스트 APK 빌드")]
  public static void BuildAndroid(){
   if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android))
    throw new BuildFailedException("Unity Hub에서 Android Build Support, SDK & NDK, OpenJDK를 추가하세요.");
   if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android &&
      !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android,BuildTarget.Android))
    throw new BuildFailedException("활성 플랫폼을 Android로 선택하고 다시 빌드하세요.");
   PlayerSettings.Android.useCustomKeystore=false;
   EditorUserBuildSettings.buildAppBundle=false;
   EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
   EditorUserBuildSettings.development=false;
   var apk=Path.GetFullPath("Build/FirstShrine-Unity-0.3.0.apk");
   Directory.CreateDirectory(Path.GetDirectoryName(apk));
   var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
    scenes=new[]{Scene},target=BuildTarget.Android,locationPathName=apk,options=BuildOptions.StrictMode
   });
   if(report.summary.result!=BuildResult.Succeeded||!File.Exists(apk))throw new BuildFailedException("APK 빌드 실패: "+report.summary.result);
   Debug.Log("첫신당 APK 생성: "+apk);
  }
#if UNITY_CLOUD_BUILD
  public static void PrepareCloudAndroid(UnityEngine.CloudBuild.BuildManifestObject manifest){
   ValidateData();
   ConfigureAndroidPlayer();
  }
#endif

  internal static void ConfigureAndroidPlayer(){
   ConfigureLauncherIcon();
   PlayerSettings.productName="첫신당";
   PlayerSettings.companyName="First Shrine";
   PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"kr.firstshrine.unity");
   PlayerSettings.bundleVersion="0.3.0"; PlayerSettings.Android.bundleVersionCode=5;
   PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
   PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevelAuto;
   PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
   PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
   PlayerSettings.defaultInterfaceOrientation=UIOrientation.AutoRotation;
   PlayerSettings.allowedAutorotateToPortrait=true;PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
   PlayerSettings.allowedAutorotateToLandscapeLeft=true;PlayerSettings.allowedAutorotateToLandscapeRight=true;
   PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
   PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3});
  }
  static void ConfigureLauncherIcon(){
   var background=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Branding/FirstShrineBackground.png");
   var foreground=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Branding/FirstShrineForeground.png");
   if(background==null || foreground==null)
    throw new BuildFailedException("첫신당 Android 아이콘 레이어 누락");
   var target=NamedBuildTarget.Android;
   var kind=AndroidPlatformIconKind.Adaptive;
   var icons=PlayerSettings.GetPlatformIcons(target,kind);
   foreach(var icon in icons){
    icon.SetTexture(background,0);
    icon.SetTexture(foreground,1);
   }
   PlayerSettings.SetPlatformIcons(target,kind,icons);
  }

  [MenuItem("첫신당/풀이 자료 검사")]
  public static void ValidateData(){
   var asset=Resources.Load<TextAsset>("Data/Archive");
   if(asset==null)throw new BuildFailedException("Archive.json 누락");
   var archive=JsonUtility.FromJson<Archive>(asset.text);
   var expected=new[]{("day_pillar",60),("stem_topic",40),("portrait_motif",36),("today_reading",120),("solar_term_card",24)};
   if(archive.cards.Length!=280||archive.cards.Select(x=>x.card_id).Distinct().Count()!=280||
    expected.Any(x=>archive.cards.Count(y=>y.kind==x.Item1)!=x.Item2)||
    archive.cards.Any(y=>string.IsNullOrWhiteSpace(y.voice_script_ko)||y.parts==null||y.parts.Length<3))
    throw new BuildFailedException("풀이 유형 수, ID, 대본 또는 본문 검증 실패");
   if(Almanac.Index(new DateTime(2026,12,1))!=45 ||
      !Almanac.TryLunar(archive,"2025-06-01",true,out var date) || Almanac.Key(date)!="2025-07-25" ||
      Almanac.TryLunar(archive,"2025-06-30",true,out _))
    throw new BuildFailedException("일주와 음력 윤달 검증 실패");
   for(var i=0;i<3;i++)
    if(Almanac.Daily(archive,new DateTime(2026,12,5),"work",i).topic_id!="work")
     throw new BuildFailedException("오늘의 운 주제 연결 실패");
   foreach(var cue in new[]{"Tap","Reveal","Seal","Nightfall"})
    if(Resources.Load<AudioClip>("Audio/"+cue)==null)throw new BuildFailedException("소리 누락: "+cue);
   Debug.Log("첫신당 풀이 280편 · 역법 기준 · 효과음 검사 통과");
  }
 }
 public sealed class ShrineAndroidBuildProcessor : BuildPlayerProcessor {
  public override void PrepareForBuild(BuildPlayerContext context){
   if(context.BuildPlayerOptions.target!=BuildTarget.Android)return;
   ShrineBuild.ValidateData();
   ShrineBuild.ConfigureAndroidPlayer();
  }
 }
}
