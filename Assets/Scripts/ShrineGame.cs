using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace FirstShrine {
 public sealed partial class ShrineGame : MonoBehaviour {
  static Color C(uint c){return new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);}
  static readonly Color Ink=C(0x0b131b), Slate=C(0x162732), Jade=C(0x24463e), Gold=C(0xf0cb8d),
   Sand=C(0xffefd4), Muted=C(0xbfc4bc), Mist=C(0x8eac9d), Line=C(0x665440), Plum=C(0x382934);
  static readonly string[] Tabs={"군도","정자","성단","화랑","서고"};

  Archive archive;
  Font regular,bold;
  Canvas canvas;
  RectTransform safe,body,main,view,nav;
  ScrollRect scroller;
  ShrineSound sound;
  Sprite round;
  
  Text status;
  int tab;
  Action current;
  readonly Stack<(Action,float)> history=new Stack<(Action,float)>();
  readonly HashSet<string> saved=new HashSet<string>(), read=new HashSet<string>();
  Vector2Int dims;
  Rect lastSafe;
  float viewportWidth;
  int chapterToken;
  bool reduced,layoutBusy;
  int LibraryPageSize=14;
  readonly Dictionary<int,string> chapterLabels=new Dictionary<int,string>{{0,"전체"},{1,"오늘의 운"},{2,"사주"},{3,"관상"},{4,"절기"},{5,"일간"}};
  readonly string[] kinds={"","today_reading","day_pillar","portrait_motif","solar_term_card","stem_topic"};
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
  static void Boot(){if(FindFirstObjectByType<ShrineGame>()==null)new GameObject("First Shrine • Unity").AddComponent<ShrineGame>();}
  void Awake(){
   Application.targetFrameRate=60; Screen.sleepTimeout=SleepTimeout.SystemSetting;
   var camera=FindFirstObjectByType<Camera>();
   if(camera==null){camera=new GameObject("Quiet Camera").AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Ink;camera.cullingMask=0;}
   if(FindFirstObjectByType<AudioListener>()==null)camera.gameObject.AddComponent<AudioListener>();
   Screen.autorotateToPortrait=true; Screen.autorotateToPortraitUpsideDown=false;
   Screen.autorotateToLandscapeLeft=true; Screen.autorotateToLandscapeRight=true;
   Screen.orientation=ScreenOrientation.AutoRotation;
   var content=Resources.Load<TextAsset>("Data/Archive");
   regular=Resources.Load<Font>("Fonts/Regular");bold=Resources.Load<Font>("Fonts/Bold");
   if(regular==null)regular=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
   if(bold==null)bold=regular;
   var rt=Resources.Load<Texture2D>("Art/Round");
   if(rt!=null)round=Sprite.Create(rt,new Rect(0,0,rt.width,rt.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,Vector4.one*18);
   archive=content==null?null:JsonUtility.FromJson<Archive>(content.text);
   foreach(var id in PlayerPrefs.GetString("saved","").Split('|'))if(id.Length>0)saved.Add(id);
   foreach(var id in PlayerPrefs.GetString("read","").Split('|'))if(id.Length>0)read.Add(id);
   reduced=PlayerPrefs.GetInt("reduced",0)==1;
   sound=gameObject.AddComponent<ShrineSound>();
   sound.Status=s=>{if(status!=null)status.text=s;};
   MakeShell();
   if(archive?.cards==null||archive.cards.Length==0){
    current=()=>Label(main,"풀이 데이터를 열 수 없어요. 앱에 포함된 자료를 확인해 주세요.",38,Gold,true);Render();
   }else Root(0);
  }
  void MakeShell(){
   canvas=gameObject.AddComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay;
   var scaler=gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
   scaler.referenceResolution=new Vector2(840,1640);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;scaler.matchWidthOrHeight=.12f;
   gameObject.AddComponent<GraphicRaycaster>();
   if(FindFirstObjectByType<EventSystem>()==null)new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
   var bg=Box(transform,"밤 하늘"); Stretch(bg);
   var backing=bg.gameObject.AddComponent<RawImage>();backing.texture=Resources.Load<Texture2D>("Art/Night");backing.raycastTarget=false;
   FitArt(backing,false);
   var sky=Box(transform,"신당 반딧불");Stretch(sky);
   lights=sky.gameObject.AddComponent<ShrineLights>();lights.raycastTarget=false;lights.moving=!reduced;
   safe=Box(transform,"안전 영역");
   var bar=Box(safe,"신당 제목");bar.anchorMin=new Vector2(0,1);bar.anchorMax=Vector2.one;bar.pivot=new Vector2(.5f,1);
   bar.sizeDelta=new Vector2(0,106); bar.anchoredPosition=Vector2.zero; Fill(bar,C(0x111e27),false);
   var brand=Box(bar,"첫신당 브랜드");Anchor(brand,0,0,.7f,1,32,9,-10,-6);
   journeyHud=TextAt(brand,"",30,Gold,true,TextAnchor.MiddleLeft); UpdateHud();
   var settings=Box(bar,"설정 버튼");Anchor(settings,.70f,0,1,1,2,16,-24,-16);
   var settingsBg=Fill(settings,Slate);
   Hook(settings,settingsBg,()=>Push(Settings));TextAt(settings,"소리·설정",26,Sand,true,TextAnchor.MiddleCenter);
   body=Box(safe,"본문");Anchor(body,0,0,1,1,0,108,0,-106);
   scroller=body.gameObject.AddComponent<ScrollRect>();scroller.horizontal=false;scroller.vertical=true;scroller.movementType=ScrollRect.MovementType.Clamped;scroller.scrollSensitivity=36;
   view=Box(body,"본문 보기");Stretch(view);view.gameObject.AddComponent<RectMask2D>();Fill(view,Color.clear,false).raycastTarget=true;
   scroller.viewport=view;
   nav=Box(safe,"하단 퀘스트 탭");nav.anchorMin=Vector2.zero;nav.anchorMax=new Vector2(1,0);nav.pivot=new Vector2(.5f,0);nav.sizeDelta=new Vector2(0,108);
   Fill(nav,C(0x121f28),false);
   sky.SetAsLastSibling();
   ApplySafe();
  }
  void ApplySafe(){
   dims=new Vector2Int(Screen.width,Screen.height); lastSafe=Screen.safeArea;
   if(dims.x<1||dims.y<1)return;
   safe.anchorMin=new Vector2(lastSafe.xMin/dims.x,lastSafe.yMin/dims.y);
   safe.anchorMax=new Vector2(lastSafe.xMax/dims.x,lastSafe.yMax/dims.y);safe.offsetMin=safe.offsetMax=Vector2.zero;
   float scale=Mathf.Pow(dims.x/840f,.88f)*Mathf.Pow(dims.y/1640f,.12f);
   float width=lastSafe.width/Mathf.Max(.001f,scale);
   viewportWidth=Mathf.Clamp(width-52,200,1100);
  }
  void Update(){
   if(Input.GetKeyDown(KeyCode.Escape)){
    if(history.Count>0)Back();else if(tab!=0)Root(0);
   }
   if(!layoutBusy&&(dims.x!=Screen.width||dims.y!=Screen.height||lastSafe!=Screen.safeArea))StartCoroutine(Resize());
  }
  IEnumerator Resize(){
   layoutBusy=true; yield return null; var location=scroller.verticalNormalizedPosition; ApplySafe();
   Render(location,false); layoutBusy=false;
  }
  void Root(int i){
   if(archive?.cards==null)return;
   tab=i;history.Clear();
   current=i==0?(Action)Home:i==1?Today:i==2?Saju:i==3?Portraits:Notebook;
   Render();
  }
  void Push(Action screen,bool quiet=false){
   if(current==null)return;
   if(!quiet)sound.Tap();
   history.Push((current,scroller.verticalNormalizedPosition));current=screen; Render();
  }
  void Replace(Action screen){sound.Tap();current=screen;Render();}
  void Back(){
   if(history.Count==0){Root(0);return;}
   sound.Tap();var prior=history.Pop();current=prior.Item1;Render(prior.Item2);
  }
  void Render(float y=1,bool stopVoice=true){
   chapterToken++;
   if(stopVoice)sound.StopVoice();
   status=null;
   if(main!=null){main.gameObject.SetActive(false);Destroy(main.gameObject);}
   main=Box(view,"현재 장면");
   main.anchorMin=main.anchorMax=new Vector2(.5f,1);main.pivot=new Vector2(.5f,1);
   main.sizeDelta=new Vector2(viewportWidth,0); main.anchoredPosition=Vector2.zero;
   Layout(main,0,20,26,28,12,true);
   scroller.content=main;
   var old=nav.Find("TabRow");if(old!=null){old.gameObject.SetActive(false);Destroy(old.gameObject);}
   var row=Box(nav,"TabRow");Anchor(row,0,0,1,1,13,10,-13,-10);
   var line=row.gameObject.AddComponent<HorizontalLayoutGroup>();line.spacing=8;line.childControlWidth=true;line.childControlHeight=true;line.childForceExpandWidth=true;line.childForceExpandHeight=true;
   for(int i=0;i<Tabs.Length;i++){
    int n=i;bool active=n==tab;
    var button=Button(row,Tabs[i],()=>{sound.Tap();Root(n);},78,active?Jade:Slate,active?Gold:Muted,27);
    button.GetComponent<LayoutElement>().flexibleWidth=1;
   }
   current?.Invoke();
   if(!reduced && stopVoice)StartCoroutine(RevealMotion(main.gameObject.AddComponent<CanvasGroup>(),chapterToken));
   Canvas.ForceUpdateCanvases();LayoutRebuilder.ForceRebuildLayoutImmediate(main);Canvas.ForceUpdateCanvases();
   scroller.velocity=Vector2.zero;scroller.verticalNormalizedPosition=Mathf.Clamp01(y);
  }
  void Home(){
   MapRoom();
  }
  void Today(){
   Heading("첫신당","오늘의 운세","태어난 날과 오늘의 일진으로 총운과 분야별 운세를 살펴보세요.");
   Button(main,"생년월일로 오늘의 운세 보기  ›",()=>Root(2),84,Gold,Ink,34);
   var options=archive.cards.Where(x=>x.kind=="today_reading").GroupBy(x=>x.topic_id).Select(g=>g.First()).ToArray();
   Label(main,"오늘의 운 패 뽑기",31,Gold,true);
   Button(main,"전체 주제에서 패 고르기  ›",()=>Push(()=>Draw("", "전체 운")),84,Gold,Ink,34);
   Label(main,"어떤 이야기가 필요해요?",31,Gold,true);
   for(int i=0;i<options.Length;i+=2){
    var row=Row(main);
    foreach(var a in options.Skip(i).Take(2))Button(row,a.topic_label,()=>Push(()=>Draw(a.topic_id,a.topic_label)),80,Slate,Sand,28).GetComponent<LayoutElement>().flexibleWidth=1;
   }
   Button(main,"오늘의 운 120편 모두 보기",()=>Push(()=>Library(1,0)),76,Jade,Gold,29);
  }
  void Draw(string topic,string topicLabel){
   Heading("PICK A CARD   /   세 장의 패",topicLabel+" 패 뽑기","세 장 중 마음이 끌리는 패 하나를 눌러요. 무료이며 다시 볼 수 있어요.");
   var names=new[]{"달","등불","연꽃"};
   var spread=Row(main);
   for(int i=0;i<3;i++){
    var n=i;
    var shell=Panel(spread,i==1?Jade:i==2?Plum:Slate);
    var h=shell.gameObject.AddComponent<LayoutElement>();h.flexibleWidth=1;h.minHeight=300;
    Label(shell,"0"+(i+1),25,Gold,true,TextAnchor.MiddleCenter);
    Label(shell,"◇",63,Gold,true,TextAnchor.MiddleCenter);
    Label(shell,names[i],36,Sand,true,TextAnchor.MiddleCenter);
    Button(shell,"열기",()=>StartCoroutine(FlipCard(spread,shell,topic,n)),69,Gold,Ink,29);
   }
   Label(main,"패는 정해진 날짜와 주제 안에서 달라져요. 실제 미래를 예측하지 않습니다.",25,Muted);
  }
  IEnumerator FlipCard(RectTransform spread,RectTransform card,string topic,int choice){
   var reading=Almanac.Daily(archive,Almanac.Today,topic,choice);
   if(reduced){Open(reading,true);yield break;}
   int token=chapterToken;
   foreach(var button in spread.GetComponentsInChildren<Button>())button.interactable=false;
   sound.Tap();
   for(float t=0;t<.21f;t+=Time.unscaledDeltaTime){
    if(card==null||token!=chapterToken)yield break;
    card.localScale=new Vector3(Mathf.SmoothStep(1,.04f,t/.21f),1,1);yield return null;
   }
   if(token==chapterToken)Open(reading,true);
  }
  void Saju(){
   Heading("CHAPTER 02  /  SAJU","나의 오늘 운세","생년월일을 입력하면 오늘의 총운과 분야별 운세, 태어난 날의 일주를 볼 수 있어요.");
   var p=Panel(main,Slate);
   Label(p,"날짜 입력",30,Gold,true);
   var mode=Row(p);bool lunar=false,leap=false;
   Text modeInfo=null; Text leapText=null;
   Button(mode,"양력",()=>{lunar=false;leap=false;modeInfo.text="양력 · 1900~2050년";leapText.text="윤달 아님";},70,Jade,Sand,30).GetComponent<LayoutElement>().flexibleWidth=1;
   Button(mode,"음력",()=>{lunar=true;modeInfo.text="음력 · 2025~2026년 자료 범위";},70,Plum,Sand,30).GetComponent<LayoutElement>().flexibleWidth=1;
   modeInfo=Label(p,"양력 · 1900~2050년",26,Muted);
   var date=InputLine(p);
   var leapButton=Button(p,"윤달 아님",()=>{
    if(!lunar){modeInfo.text="먼저 음력 버튼을 선택해 주세요.";return;}
    leap=!leap;leapText.text=leap?"윤달 맞음":"윤달 아님";
   },65,Slate,Mist,26);
   leapText=leapButton.GetComponentInChildren<Text>();
   var error=Label(p,"생년월일은 기기에 저장하지 않아요.",24,Mist);
   Button(p,"오행 성단에 입장  ›",()=>{
    DateTime solar;
    if(!(lunar?Almanac.TryLunar(archive,DateKey(date.text),leap,out solar):Almanac.Parse(DateKey(date.text),out solar))){
     error.text=lunar?"지원 범위 밖이거나 없는 음력 날짜예요.":"생년월일 8자리와 실제 날짜인지 확인해 주세요.";return;
    }
    if(solar>Almanac.Today){error.text="미래 날짜는 생년월일로 입력할 수 없어요.";return;}
    var card=archive.cards.FirstOrDefault(x=>x.kind=="day_pillar"&&x.ganzhi_index==Almanac.Index(solar));
    if(card==null){error.text="이 날짜에 해당하는 풀이가 없어요.";return;}
    var day=Almanac.Today;
    BeginRitual(solar,day,card);
   },82,Gold,Ink,32);
   Label(main,"이 버전은 일주만 풀이합니다. 년주·월주·시주 및 자시 경계는 계산하지 않아요.",26,Muted);
   Button(main,"60개 일주 둘러보기",()=>Push(()=>Library(2,0)),69,Jade,Sand,28);
   Button(main,"40개 일간 주제 보기",()=>Push(()=>Library(5,0)),69,Slate,Sand,28);
  }
  void PersonalFortune(DateTime birth,DateTime day,Reading pillar){
   var reading=DailyFortune.Readings[DailyFortune.Theme(birth,day)];
   Heading("오늘의 운세",day.ToString("yyyy년 M월 d일"),DailyFortune.Profile(birth));
   Label(main,reading[0],36,Gold,true);
   var dayIndex=Almanac.Index(day);
   Label(main,$"나의 일주 {pillar.symbolic_ko} · 오늘의 일진 {"갑을병정무기경신임계"[dayIndex%10]}{"자축인묘진사오미신유술해"[dayIndex%12]}",26,Mist);
   var labels=new[]{"총운","금전·재물운","직장·학업운","대인·애정운","건강운"};
   var page=Panel(main,Jade);
   var caption=Label(page,labels[0],32,Gold,true);
   var passage=Label(page,reading[1],34,Sand);
   var pageNumber=Label(page,"두루마리 1 / 5",24,Mist);
   int leaf=0;
   Action<int> turn=offset=>{
    leaf=Almanac.Mod(leaf+offset,labels.Length);
    caption.text=labels[leaf];passage.text=reading[leaf+1];
    pageNumber.text=$"두루마리 {leaf+1} / 5";sound.Tap();
    if(!reduced)StartCoroutine(RevealMotion(page.GetComponent<CanvasGroup>()??page.gameObject.AddComponent<CanvasGroup>(),chapterToken));
   };
   var ends=Row(main);
   Button(ends,"‹ 이전 장",()=>turn(-1),70,Slate,Sand,28);
   Button(ends,"다음 장 ›",()=>turn(1),70,Jade,Gold,28);
   var lucky=Almanac.Mod(dayIndex+pillar.ganzhi_index+1,9)+1;
   Label(main,$"오늘의 행운 포인트\n{reading[6]}  /  숫자 {lucky}, {(lucky+3)%9+1}",30,Gold,true);
   Button(main,"내 일주 자세히 보기  ›",()=>Open(pillar,false,Almanac.Key(birth)),78,Jade,Sand,30);
   Label(main,"띠는 음력 설 기준입니다. 운세는 일간의 오행 관계를 바탕으로 구성한 창작 풀이입니다.",24,Muted);
  }
  void Portraits(){
   Label(main,"초상 화랑",44,Gold,true);
   Label(main,"그림에 걸린 세 봉인을 눌러 오늘 전시된 이야기를 발견하세요.",28,Sand);
   var exhibit=Stage("초상 전시",Mathf.Min(viewportWidth*.8f,480));
   var frame=Box(exhibit,"초상화"); Stretch(frame);
   var picture=frame.gameObject.AddComponent<RawImage>();
   picture.texture=Resources.Load<Texture2D>("Art/Portrait");picture.raycastTarget=false;
   FitArt(picture,!reduced);
   var works=archive.cards.Where(x=>x.kind=="portrait_motif").ToArray();
   int offset=Almanac.Mod((Almanac.Today-new DateTime(2026,1,1)).Days*3,works.Length);
   for(int i=0;i<3;i++){
    var entry=works[(offset+i)%works.Length];
    bool discovered=read.Contains(entry.card_id);
    var seal=Box(exhibit,entry.title_ko);
    Place(seal,new Vector2(.2f+i*.30f,i==1?.69f:.29f),96,74);
    Hook(seal,Fill(seal,discovered?Jade:Plum),()=>Open(entry));
    TextAt(seal,discovered?"열림":"봉인",26,Gold,true,TextAnchor.MiddleCenter);
   }
   Button(main,"관상 풀이 36편 보기",()=>Push(()=>Library(3,0)),79,Gold,Ink,31);
  }
  void Notebook(){
   Heading("COLLECTION  /  나의 기록","신당 수첩","열어본 풀이와 마음에 담은 패를 기기에만 남겨요.");
   SealShelf();
   var count=Panel(main,Jade);
   Label(count,"수집한 패",27,Gold,true);
   Label(count,read.Count+"  /  "+archive.cards.Length,48,Sand,true);
   Label(count,"오늘의 등불  "+(PlayerPrefs.GetString("last-lantern","")==Almanac.Key(Almanac.Today)?"밝힘":"아직")+
    "    ·    밝힌 날 "+PlayerPrefs.GetInt("lantern-total",0)+"일",26,Sand);
   Button(main,"마음에 담은 풀이  "+saved.Count,()=>Push(()=>Library(0,0,true)),80,Gold,Ink,31);
   Button(main,"모든 풀이 도감",()=>Push(()=>Library(0,0)),80,Slate,Sand,31);
  }
  void Library(int filter,int page,bool favorites=false){
   Heading("ARCHIVE  /  "+(favorites?"BOOKMARKS":"280 CARDS"),favorites?"마음에 담은 풀이":chapterLabels[filter]+" 도감",
    favorites?"풀이 화면에서 ‘수첩에 담기’를 누르면 여기에 모여요.":"궁금한 패를 직접 열고 해온의 질문까지 읽어보세요.");
   if(!favorites){
    for(int start=0;start<6;start+=3){
     var rr=Row(main);
     for(int i=start;i<start+3;i++){int next=i;
      Button(rr,chapterLabels[i],()=>Replace(()=>Library(next,0)),59,i==filter?Jade:Slate,i==filter?Gold:Muted,26).GetComponent<LayoutElement>().flexibleWidth=1;
     }
    }
   }
   var content=archive.cards.Where(x=>(!favorites||saved.Contains(x.card_id))&&(filter==0||x.kind==kinds[filter])).ToArray();
   int pages=Mathf.Max(1,Mathf.CeilToInt((float)content.Length/LibraryPageSize));
   page=Mathf.Clamp(page,0,pages-1);
   Label(main,"총 "+content.Length+"편   ·   "+(page+1)+" / "+pages,25,Mist,true);
   foreach(var r in content.Skip(page*LibraryPageSize).Take(LibraryPageSize)){
    var mark=read.Contains(r.card_id)?"   확인":"";
    var b=Button(main,r.title_ko+mark,()=>Open(r),73,Slate,Sand,29);
    var txt=b.GetComponentInChildren<Text>();txt.alignment=TextAnchor.MiddleLeft;txt.rectTransform.offsetMin=new Vector2(19,6);
   }
   if(content.Length==0)Label(main,"수첩이 아직 비어 있어요.",32,Muted);
   if(pages>1){
    var p=page;
    var r=Row(main);
    var prev=Button(r,"‹ 이전",()=>Replace(()=>Library(filter,p-1,favorites)),68,Slate,Sand,27);prev.interactable=p>0;prev.GetComponent<LayoutElement>().flexibleWidth=1;
    var next=Button(r,"다음 ›",()=>Replace(()=>Library(filter,p+1,favorites)),68,Jade,Sand,27);next.interactable=p<pages-1;next.GetComponent<LayoutElement>().flexibleWidth=1;
   }
  }
  void Open(Reading r,bool lantern=false,string date=null){
   if(r==null)return;
   if(read.Add(r.card_id))Persist("read",read);
   bool first=lantern&&PlayerPrefs.GetString("last-lantern","")!=Almanac.Key(Almanac.Today);
   if(first){
    PlayerPrefs.SetString("last-lantern",Almanac.Key(Almanac.Today));PlayerPrefs.SetInt("lantern-total",PlayerPrefs.GetInt("lantern-total",0)+1);PlayerPrefs.Save();
   }
   sound.Reveal();Push(()=>Read(r,first,date),true);
  }
  void Read(Reading r,bool first,string date){
   string title=r.kind=="day_pillar"?"사주  /  일주":r.kind=="portrait_motif"?"관상의 방":r.kind=="today_reading"?"오늘의 운":r.kind=="stem_topic"?"사주  /  일간":"절기의 길";
   string picture=r.kind=="portrait_motif"?"Portrait":r.kind=="solar_term_card"?"Season":"Reading";
   Heading("THE READING  /  "+title,r.title_ko,date!=null?"양력 "+date+"  ·  일주 "+r.symbolic_ko+" "+r.symbolic_hanja:null);
   if(r.kind=="day_pillar")ShowDayPillar(r);
   if(first){var win=Panel(main,Jade);Label(win,"◇   오늘의 등불을 밝혔어요",30,Gold,true);}
   Hero(main,picture,"해온   /   가상 인물",r.topic_label??title,"",244);
   var voiceRow=Row(main);
   Button(voiceRow,"해온 낭독",()=>sound.Speak(r),74,Gold,Ink,30).GetComponent<LayoutElement>().flexibleWidth=2;
   Button(voiceRow,"정지",()=>{sound.StopVoice();if(status!=null)status.text="낭독을 멈췄어요.";},74,Slate,Muted,29).GetComponent<LayoutElement>().flexibleWidth=1;
   status=Label(main,"한국어 음성이 없으면 풀이와 낭독 대본을 글로 볼 수 있어요.",24,Mist);
   if(r.parts!=null)foreach(var part in r.parts){
    var segment=Panel(main,part.label.Contains("해보")||part.label=="작은 행동"?Jade:Slate);
    Label(segment,part.label,28,Gold,true);Label(segment,part.copy,33,Sand);
   }
   var notebook=Button(main,saved.Contains(r.card_id)?"수첩에서 빼기":"수첩에 담기",()=>{
    var label=main.Find("SaveReading")?.GetComponentInChildren<Text>();
    if(!saved.Add(r.card_id))saved.Remove(r.card_id);else sound.Seal();
    Persist("saved",saved);if(label!=null)label.text=saved.Contains(r.card_id)?"수첩에서 빼기":"수첩에 담기";
   },78,Plum,Gold,29);notebook.name="SaveReading";
   var script=Panel(main,Slate);Label(script,"낭독 대본",27,Gold,true);Label(script,r.voice_script_ko,28,Muted);
   if(r.kind=="day_pillar"&&!string.IsNullOrEmpty(r.stem_ko)){
    var related=archive.cards.Where(x=>x.kind=="stem_topic"&&x.stem_ko==r.stem_ko).ToArray();
    if(related.Length>0){
     Label(main,r.stem_ko+" 일간에서 이어 읽기",30,Gold,true);
     foreach(var item in related)Button(main,item.title_ko,()=>Open(item),73,Slate,Sand,27);
    }
   }
   Label(main,"전통 문화와 마음 돌아보기를 위한 창작 풀이입니다. 중요한 결정의 근거로 쓰지 마세요.",24,Muted);

  }
  void ShowDayPillar(Reading reading){
   var panel=Panel(main,Jade);
   Label(panel,"일주의 음양오행",30,Gold,true);
   string polarity=reading.ganzhi_index%2==0?"양":"음";
   Label(panel,"천간 "+reading.stem_ko+" · "+polarity+reading.stem_element_ko+
    "   /   지지 "+reading.branch_ko+" · "+polarity+reading.branch_element_ko,29,Sand);
   Label(panel,Almanac.DescribeDayPillar(reading),30,Sand);
  }
  IEnumerator RevealMotion(CanvasGroup group,int token){
   for(float t=0;t<.33f;t+=Time.unscaledDeltaTime){
    if(token!=chapterToken||group==null)yield break;group.alpha=Mathf.SmoothStep(.42f,1,t/.33f);
    yield return null;
   }
   if(group!=null)group.alpha=1;
  }
  void Settings(){
   Heading("SETTINGS  /  FREE OFFLINE","소리와 화면","광고·가입·결제 없이 이용하는 무료 앱입니다.");
   Button b=null; b=Button(main,"효과음  "+(sound.Effects?"켜짐":"꺼짐"),()=>{sound.ToggleEffects();b.GetComponentInChildren<Text>().text="효과음  "+(sound.Effects?"켜짐":"꺼짐");},76,Slate,Sand,31);
   Button m=null;m=Button(main,"밤의 배경음  "+(sound.Music?"켜짐":"꺼짐"),()=>{sound.ToggleMusic();m.GetComponentInChildren<Text>().text="밤의 배경음  "+(sound.Music?"켜짐":"꺼짐");},76,Jade,Sand,31);
   Button a=null;a=Button(main,"움직임 줄이기  "+(reduced?"켜짐":"꺼짐"),()=>{reduced=!reduced;lights.moving=!reduced;PlayerPrefs.SetInt("reduced",reduced?1:0);PlayerPrefs.Save();a.GetComponentInChildren<Text>().text="움직임 줄이기  "+(reduced?"켜짐":"꺼짐");},76,Slate,Sand,31);
   var p=Panel(main,Plum);
   Label(p,"한국어 낭독이 나오지 않을 때",31,Gold,true);
   Label(p,"휴대전화의 텍스트 음성 변환 설정에서 한국어 음성을 설치해 주세요. 배경음과 효과음은 앱에 따로 들어 있어 음성 설정 없이 들을 수 있어요.",28,Sand);
   Label(main,"이 앱은 옛 사주·관상 문화를 소개하며 실제 인물을 평가하거나 미래를 단정하지 않습니다.",25,Muted);
  }
  void Persist(string key,HashSet<string> values){PlayerPrefs.SetString(key,string.Join("|",values.OrderBy(x=>x)));PlayerPrefs.Save();}
  void Heading(string kicker,string title,string desc){
   if(history.Count>0)Button(main,"‹ 돌아가기",Back,61,Slate,Muted,27);
   Hero(main,RoomArt[tab],tab==0?"달빛 군도":Places[tab-1],title,"",220);
   if(!string.IsNullOrEmpty(desc))Label(main,desc,30,Muted);
  }
  RectTransform Box(Transform parent,string label){
   var g=new GameObject(label,typeof(RectTransform));g.layer=5;g.transform.SetParent(parent,false);return (RectTransform)g.transform;
  }
  static void Stretch(RectTransform rt){Anchor(rt,0,0,1,1,0,0,0,0);}
  static void Anchor(RectTransform rt,float minX,float minY,float maxX,float maxY,float x0,float y0,float x1,float y1){
   rt.anchorMin=new Vector2(minX,minY);rt.anchorMax=new Vector2(maxX,maxY);rt.offsetMin=new Vector2(x0,y0);rt.offsetMax=new Vector2(x1,y1);
  }
  Image Fill(RectTransform p,Color color,bool rounded=true){
   var a=p.gameObject.AddComponent<Image>();a.color=color;a.raycastTarget=false;
   if(rounded&&round!=null){a.sprite=round;a.type=Image.Type.Sliced;}
   return a;
  }
  Text TextAt(RectTransform parent,string str,int px,Color c,bool strong,TextAnchor align){
   var rt=Box(parent,"Text"); Anchor(rt,0,0,1,1,10,4,-10,-4);
   var t=rt.gameObject.AddComponent<Text>();t.text=str;t.font=strong?bold:regular;t.fontSize=px;t.color=c;t.alignment=align;
   t.raycastTarget=false;t.supportRichText=false;t.lineSpacing=1.13f;t.horizontalOverflow=HorizontalWrapMode.Wrap;
   return t;
  }
  Text Label(RectTransform parent,string str,int px,Color c,bool strong=false,TextAnchor align=TextAnchor.UpperLeft){
   var rt=Box(parent,"Label");var t=rt.gameObject.AddComponent<Text>();
   t.text=str;t.font=strong?bold:regular;t.fontSize=px;t.color=c;t.alignment=align;t.raycastTarget=false;t.supportRichText=false;
   t.lineSpacing=1.16f;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;
   return t;
  }
  VerticalLayoutGroup Layout(RectTransform rt,int left,int right,int top,int bottom,int gap,bool fit=false){
   var v=rt.gameObject.AddComponent<VerticalLayoutGroup>();v.padding=new RectOffset(left,right,top,bottom);v.spacing=gap;
   v.childControlHeight=true;v.childControlWidth=true;v.childForceExpandHeight=false;v.childForceExpandWidth=true;
   if(fit){var f=rt.gameObject.AddComponent<ContentSizeFitter>();f.verticalFit=ContentSizeFitter.FitMode.PreferredSize;}
   return v;
  }
  RectTransform Panel(RectTransform parent,Color color){
   var p=Box(parent,"Panel");Fill(p,color);Layout(p,22,22,19,21,8);return p;
  }
  RectTransform Row(RectTransform parent){
   var r=Box(parent,"Row");
   var h=r.gameObject.AddComponent<HorizontalLayoutGroup>();h.spacing=12;h.childControlHeight=true;h.childControlWidth=true;
   h.childForceExpandHeight=false;h.childForceExpandWidth=true;return r;
  }
  Button Hook(RectTransform rt,Image a,Action action){
   var b=rt.gameObject.AddComponent<Button>();b.targetGraphic=a;a.raycastTarget=true;b.onClick.AddListener(()=>{
    if(!reduced && lights!=null)lights.Burst(rt.TransformPoint(rt.rect.center));
    action();
   });
   var c=ColorBlock.defaultColorBlock;c.normalColor=Color.white;c.highlightedColor=C(0xfff2d4);c.pressedColor=C(0xc4bbac);
   c.selectedColor=Color.white;c.disabledColor=C(0x737778);c.fadeDuration=.11f;b.colors=c;
   var n=b.navigation;n.mode=Navigation.Mode.None;b.navigation=n;return b;
  }
  Button Button(RectTransform parent,string title,Action action,float h,Color color,Color text,int px){
   var r=Box(parent,title);var a=Fill(r,color);
   var le=r.gameObject.AddComponent<LayoutElement>();le.minHeight=h;le.preferredHeight=h;le.minWidth=0;
   var b=Hook(r,a,action);var caption=TextAt(r,title,px,text,true,TextAnchor.MiddleCenter);
   caption.resizeTextForBestFit=true;caption.resizeTextMinSize=Mathf.Min(20,px);caption.resizeTextMaxSize=px;return b;
  }
  void Hero(RectTransform parent,string asset,string kicker,string title,string sub,int height){
   var p=Box(parent,"해온 삽화");Fill(p,Jade);
   p.gameObject.AddComponent<RectMask2D>();
   var le=p.gameObject.AddComponent<LayoutElement>();le.minHeight=height;le.preferredHeight=height;
   var art=Box(p,"Illustration");Stretch(art);
   var a=art.gameObject.AddComponent<RawImage>();a.texture=Resources.Load<Texture2D>("Art/"+asset);a.raycastTarget=false;
   FitArt(a,!reduced);
   var ink=Box(p,"삽화 자막");Anchor(ink,0,0,1,0,0,0,0,sub.Length>0?142:106);
   Fill(ink,new Color(.04f,.07f,.09f,.8f),false);
   var l=Box(ink,"Chapter label");Anchor(l,0,1,1,1,20,-46,-14,-9);TextAt(l,kicker,23,Gold,true,TextAnchor.MiddleLeft);
   var t=Box(ink,"Chapter name");Anchor(t,0,1,1,1,20,-101,-14,-40);TextAt(t,title,39,Sand,true,TextAnchor.MiddleLeft);
   if(sub.Length>0){
    var d=Box(ink,"Chapter copy");Anchor(d,0,0,1,0,20,10,-13,46);TextAt(d,sub,26,Muted,false,TextAnchor.MiddleLeft);
   }
  }
  static void FitArt(RawImage image,bool animate){
   if(image.texture==null)return;
   var motion=image.gameObject.AddComponent<IllustrationMotion>();
   motion.image=image;
   motion.textureSize=new Vector2(image.texture.width,image.texture.height);
   motion.activeMotion=animate;
  }
  static string DateKey(string input){
   var value=input.Trim();
   if(value.Length==8&&value.All(c=>c>='0'&&c<='9'))return value.Insert(6,"-").Insert(4,"-");
   return value;
  }
  InputField InputLine(RectTransform parent){
   var p=Box(parent,"생년월일");var img=Fill(p,Ink);img.raycastTarget=true;
   var l=p.gameObject.AddComponent<LayoutElement>();l.minHeight=76;l.preferredHeight=76;
   var t=TextAt(p,"",35,Sand,true,TextAnchor.MiddleLeft);
   var placeholder=TextAt(p,"예: 19950618",29,Mist,false,TextAnchor.MiddleLeft);
   t.rectTransform.offsetMin=new Vector2(20,8);placeholder.rectTransform.offsetMin=new Vector2(20,8);
   var input=p.gameObject.AddComponent<InputField>();input.targetGraphic=img;input.textComponent=t;input.placeholder=placeholder;
   input.contentType=InputField.ContentType.Standard;input.lineType=InputField.LineType.SingleLine;input.keyboardType=TouchScreenKeyboardType.NumberPad;
   input.characterLimit=10;input.onValidateInput=(text,pos,ch)=>(ch>='0'&&ch<='9')||ch=='-'?ch:'\0';
   return input;
  }
 }
 public sealed class IllustrationMotion : MonoBehaviour {
  public RawImage image;
  public Vector2 textureSize;
  public bool activeMotion;
  public void LateUpdate(){
   if(image==null||textureSize.y<=0)return;
   var r=image.rectTransform.rect; if(r.height<=0||r.width<=0)return;
   var content=r.width/r.height;var original=textureSize.x/textureSize.y;
   float w=Mathf.Min(1,content/original),h=Mathf.Min(1,original/content);
   var drift=activeMotion?(1+Mathf.Sin(Time.unscaledTime*.65f))*.014f:0;
   w*=1-drift;h*=1-drift;
   image.uvRect=new Rect((1-w)*.5f,(1-h)*.70f,w,h);
  }
 }
}
