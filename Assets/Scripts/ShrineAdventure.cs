using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FirstShrine {
 public sealed partial class ShrineGame {
  static readonly string[] Elements = {"목","화","토","금","수"};
  static readonly Color[] ElementColors = {C(0x34775e),C(0xaa5144),C(0x866341),C(0x626c84),C(0x315b85)};
  static readonly string[] Places = {"등불 정자","사주 성단","초상 화랑","별의 서고"};
  static readonly Vector2[] Sites = {new Vector2(.23f,.45f),new Vector2(.74f,.52f),new Vector2(.31f,.18f),new Vector2(.77f,.21f)};
  static readonly string[] RoomArt = {"Night","Season","Reading","Portrait","Night"};
  Text journeyHud;
  ShrineLights lights;
  int Seals => PlayerPrefs.GetInt("element-seals",0);

  void UpdateHud(){
   int count=0;
   for(int i=0;i<5;i++) if((Seals&(1<<i))!=0)count++;
   journeyHud.text="달빛 신당   ·   인장 "+count+"/5";
  }
  void SettleSeal(int element){
   PlayerPrefs.SetInt("element-seals",Seals|(1<<element));
   PlayerPrefs.Save();
   UpdateHud();
  }
  RectTransform Stage(string name,float height){
   var stage=Box(main,name);
   Fill(stage,Ink);
   stage.gameObject.AddComponent<RectMask2D>();
   var layout=stage.gameObject.AddComponent<LayoutElement>();
   layout.minHeight=layout.preferredHeight=height;
   return stage;
  }
  void Place(RectTransform rt,Vector2 pos,float width,float height){
   rt.anchorMin=rt.anchorMax=pos;
   rt.sizeDelta=new Vector2(width,height);
   rt.anchoredPosition=Vector2.zero;
  }
  void MapRoom(){
   Label(main,"달빛 군도",46,Gold,true);
   Label(main,"가고 싶은 전각을 눌러 등불을 옮기세요.",28,Sand);
   var stage=Stage("신당 지도",viewportWidth*.9375f);
   var map=Box(stage,"섬과 다리");Stretch(map);
   var art=map.gameObject.AddComponent<RawImage>();
   art.texture=Resources.Load<Texture2D>("Game/ShrineIsles");art.raycastTarget=false;
   var light=Box(stage,"길잡이 등불");
   var origin=new Vector2(.51f,.36f);
   Place(light,origin,72,90);
   var lantern=light.gameObject.AddComponent<RawImage>();
   lantern.texture=Resources.Load<Texture2D>("Game/GuideLantern");lantern.raycastTarget=false;
   bool travelling=false;
   for(int i=0;i<Sites.Length;i++){
    int destination=i;
    var sign=Box(stage,Places[i]);
    Place(sign,Sites[i],Mathf.Min(178,viewportWidth*.29f),60);
    Hook(sign,Fill(sign,i==1?Jade:Ink),()=>{
     if(travelling)return;
     travelling=true;sound.Tap();
     StartCoroutine(Travel(light,origin,Sites[destination],destination));
    });
    TextAt(sign,Places[i],25,Gold,true,TextAnchor.MiddleCenter);
   }
   light.SetAsLastSibling();
   Button(main,"절기 정원  ›",()=>Push(()=>Library(4,0)),68,Jade,Sand,28);
  }
  IEnumerator Travel(RectTransform marker,Vector2 from,Vector2 to,int destination){
   int token=chapterToken;
   if(!reduced){
    for(float t=0;t<1;t+=Time.unscaledDeltaTime*2){
     if(marker==null||token!=chapterToken)yield break;
     marker.anchorMin=marker.anchorMax=Vector2.Lerp(from,to,Mathf.SmoothStep(0,1,t));
     marker.anchoredPosition=Vector2.up*Mathf.Sin(t*Mathf.PI)*20;
     yield return null;
    }
   }
   if(token==chapterToken){sound.Seal();Root(destination+1);}
  }

  void BeginRitual(DateTime birth,DateTime day,Reading pillar){
   int start=Array.IndexOf(Elements,pillar.stem_element_ko);
   int step=0;
   int reward=Almanac.Index(day)%5;
   Action screen=()=>{
    Heading("사주 성단","상생의 별자리","태어난 날의 일간에서 시작해 다음 기운으로 빛을 이어 주세요.");
    int next=(start+step)%5;
    var board=Stage("오행 성단",Mathf.Min(viewportWidth*.85f,480));
    var orbit=Box(board,"상생 궤도");Stretch(orbit);
    var dial=orbit.gameObject.AddComponent<ShrineDial>();
    dial.raycastTarget=false;
    var clue=Box(board,"안내");Place(clue,new Vector2(.5f,.5f),210,88);
    var hint=TextAt(clue,Elements[next]+" 터치\n"+step+" / 3",26,Gold,true,TextAnchor.MiddleCenter);
    for(int i=0;i<5;i++){
     int index=i;
     float phase=Mathf.PI*.5f-i*2*Mathf.PI/5;
     var point=Box(board,Elements[i]);
     Place(point,new Vector2(.5f+.34f*Mathf.Cos(phase),.5f+.34f*Mathf.Sin(phase)),92,70);
     Hook(point,Fill(point,ElementColors[i]),()=>{
      if(index!=next){hint.text="다음은 "+Elements[next]+"\n다시 시도";sound.Tap();return;}
      sound.Seal();step++;
      if(step<3){Render();return;}
      SettleSeal(reward);sound.Reveal();
      Replace(()=>PersonalFortune(birth,day,pillar));
     });
     TextAt(point,Elements[i],32,Sand,true,TextAnchor.MiddleCenter);
    }
    Label(main,"오늘의 수집 인장   "+Elements[reward],28,Gold,true);
    Label(main,"상생 순서   목 → 화 → 토 → 금 → 수 → 목",27,Mist);
    Button(main,"의식 건너뛰고 운세 열기",()=>Replace(()=>PersonalFortune(birth,day,pillar)),65,Slate,Sand,26);
   };
   Push(screen);
  }
  void SealShelf(){
   var shelf=Row(main);
   for(int i=0;i<5;i++){
    bool found=(Seals&(1<<i))!=0;
    var slot=Panel(shelf,found?ElementColors[i]:Slate);
    Label(slot,Elements[i],30,found?Gold:Muted,true,TextAnchor.MiddleCenter);
   }
   Label(main,"사주 성단의 의식을 마치면 그날의 인장이 밝혀집니다.",25,Mist);
  }
 }
}
