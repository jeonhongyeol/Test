# 첫신당: 달빛 신당 0.3.0 — Unity 프로젝트

무료 2D Unity uGUI 게임형 사주 앱입니다. HTML·WebView·이전 Android 래퍼는 사용하지 않습니다. 300쪽 자료집의 앱용 콘텐츠 280편이 이미 들어 있습니다. 결제·광고·로그인·카메라가 없습니다.

## 직접 켜보기 및 APK 생성
1. Unity Hub에서 Unity **6000.3.19f1**과 **Android Build Support / Android SDK & NDK Tools / OpenJDK**를 설치하고 사용 가능한 Unity 라이선스를 활성화합니다.
2. ZIP을 PC에서 풀고 `Assets`·`Packages`·`ProjectSettings`가 있는 폴더를 Hub의 Add project from disk로 엽니다. 프로젝트 초기 가져오기를 기다립니다.
3. `Assets/Scenes/FirstShrine.unity`를 열고 Play를 누르면 C#에서 Unity 씬 UI를 구성합니다. 리소스 확인은 상단 **첫신당 → 풀이 자료 검사**.
4. **첫신당 → Android 테스트 APK 빌드**를 누릅니다. 플랫폼 전환을 요구하면 Build Profiles에서 Android를 활성화한 다음 다시 누르세요. 출력: `Build/FirstShrine-Unity-0.3.0.apk`. 테스트 서명·ARM64·Android 8.0 이상 설정입니다. 이전 앱과 별도 설치 ID `kr.firstshrine.unity`.
5. Linux/macOS 또는 Bash + PC에서 `UNITY_EDITOR="/path/to/Unity" ./Build-Android.sh`. Windows는 위 에디터 메뉴를 사용하거나 아래 Codex 지시문으로 에디터를 실행합니다.
6. 빌드 후 `apksigner verify --verbose`로 검증하고 Android 실기기에서 설치·테스트합니다. Play 스토어 배포는 테스트 APK와 별도로 출시 서명·AAB·대상 수준 검증이 필요합니다.

공식 문서: [6000.3.19f1](https://unity.com/releases/editor/whats-new/6000.3.19f1) · [Android 환경 설정](https://docs.unity.com/ko-kr/engine/6000.0/manual/platform-specific/android/getting-started/sdksetup).

## Unity Build Automation에서 APK 생성

1. Unity Dashboard의 Build Automation에서 GitHub 저장소와 `main` 브랜치를 연결합니다. 프로젝트 하위 폴더는 비워 둡니다.
2. Android 빌드 대상에서 Unity `6000.3.19f1`을 선택하고 Bundle ID에 `kr.firstshrine.unity`를 입력합니다. 설치 테스트용 서명은 **Auto-generated debug keystore**를 선택합니다.
3. Advanced Settings에서 **Build app bundles (.aab) instead of an APK**를 끄고 **Pre-export method**에 `FirstShrine.ShrineBuild.PrepareCloudAndroid`를 입력합니다.
4. 빌드를 실행하고 Build History에서 성공한 빌드의 APK 또는 APK가 들어 있는 아티팩트를 다운로드합니다.

## 게임과 콘텐츠
- 달빛 군도 지도에서 전각을 누르면 길잡이 등불이 이동합니다. 사주 성단에서 생년월일을 입력하고 상생 순서로 세 별을 밝히면 그날의 오행 인장이 서고에 기록됩니다. 의식은 건너뛸 수 있고 운세는 두루마리의 다섯 장을 넘겨 읽습니다.
- 오늘: 한국 시간 기준 주제 선택 → 달·등불·연꽃 중 한 장 열기 → 효과음·풀이·오늘 할 일 → 하루 첫 패에 등불 기록. 10개 주제, 120편.
- 사주: 생년월일 8자리 입력 → 일주 계산 → 천간·지지, 음양오행과 상생·상극 해설 → 60개 일주 본문과 관련 일간 40편. 양력은 1900~2050을 파싱하되 미래 출생일은 차단합니다. 음력은 테스트 자료가 있는 2025~2026년만 제공하고 윤달을 선택합니다. 년주·월주·시주·출생시각 경계는 구현하지 않았습니다. 해당 역법 표본은 검산용이며 출시 전 별도 역법 대조가 필요합니다.
- 관상: 36편의 옛 용어 및 가상 인물 해석. 실제 얼굴 평가·촬영·업로드 없음. 해온은 창작 가상 캐릭터입니다.
- 절기: 스물네 절기를 도감에서 각각 읽습니다. 당일 절기 시각은 표시하지 않습니다.
- 수첩: 읽은 풀이·즐겨찾기·등불 수를 기기 내부에 저장합니다. 생년월일 저장·전송 없음.
- 연출: 사진풍 캐릭터 일러스트, 천천히 움직이는 화면과 열기 애니메이션. 입 모양 합성 영상은 없습니다.
- 소리: 앱 내장 WAV 4개(탭, 공개, 수집, 배경). 배경음은 기본 꺼짐. 낭독 280편 대본을 모두 표시합니다. `Assets/Resources/Narration/<card_id>.ogg` 또는 WAV가 있으면 우선 사용하지만 **아직 내장 낭독 음원은 없습니다**. Android의 설치된 오프라인 한국어 음성이 있을 때만 TTS를 시도하고, 없거나 실패하면 안내와 대본을 표시합니다.
- 폰트: Noto Sans CJK KR 기반 파생 글꼴, 별첨 OFL 참고. 인물 이미지는 이 프로젝트용 생성 이미지의 리소스입니다.

## 이 전달에서 검증한 것과 미확인 사항
- `python3 Tests/verify_assets.py` : 카드 280편·유형별 수량·본문·대본 대조, 31개 일주/25개 음력 표본, 120편 오늘 패 접근, 오디오 샘플, 아트 및 글리프 자산을 검사합니다. 절기 시각 48행은 참고 QA CSV로만 별첨합니다.
- Unity Editor와 Android 모듈이 제공되지 않아 **Unity 실행·컴파일·APK·실기기 설치 및 실제 음성 재생은 미검증**입니다. 공식 에디터 다운로드가 실행 환경에서 403으로 제한되었습니다. 화면 시안은 Unity 런타임 캡처가 아닙니다.
- 실기기에서 확인: 첫 화면의 세 메뉴 진입, 화면 좁은 휴대폰과 가로 태블릿, Android 뒤로, 음력 윤달, 음성 없는 기기의 안내, 한국어 음성 있는 기기의 낭독·정지, 배경 중단, 앱 재시작 뒤 수첩.
- 원고는 출시 전 감수가 필요한 창작 풀이입니다. 사용자의 실제 운명·건강·재산을 판정하지 않습니다.

## Codex에 그대로 줄 작업 지시문
```
이 폴더는 첫신당 Unity 원본이다. WebView나 다른 엔진으로 대체하지 말 것.
Unity 6000.3.19f1의 Android Build Support/SDK/NDK/OpenJDK 가용성을 확인한다.
테스트는 python3 Tests/verify_assets.py 먼저, 그 다음 Unity의
FirstShrine.ShrineBuild.ValidateData와 FirstShrine.ShrineBuild.BuildAndroid를 실행한다.
에디터 오류가 있으면 수정하고, export된 APK에서 libunity.so·libil2cpp.so와
풀이 리소스를 검증한다. apksigner verify 및 ADB 설치를 실행 가능한 경우 수행한다.
폰과 태블릿에서 오늘/사주/관상 진입, 내장 효과음, 오프라인 한국어 음성 유무
분기, 날짜 입력과 즐겨찾기를 확인하고 APK·빌드 로그·미검증 사항을 제공한다.
광고, 결제, 로그인, 실제 얼굴 분석을 추가하지 않는다.
```
