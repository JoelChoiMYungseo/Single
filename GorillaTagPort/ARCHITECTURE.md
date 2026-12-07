# Gorilla Tag 유즈맵 변환 구조와 실행 원리

## 두 Unity 프로젝트

- `../My project/`: 원본 독립 VR 게임 10개와 `START GameHub`. Unity 6000.2.6f2,
  XRPlayer, Auto Hand, GorillaLocomotion, 게임별 C# MonoBehaviour를 사용한다.
- `GorillaTagPort/`: 공식 `GT_CustomMapExample`을 기반으로 한 **별도** 맵 제작 프로젝트.
  Unity 6000.1.9f1. 원본 씬을 그대로 Export하지 않는다. 게임별 `*Port.unity`
  씬, SDK 컴포넌트, Luau 규칙으로 다시 만든다.

## 제작 흐름

```text
원본 씬·C# 분석
  → Assets/Editor/*Builder.cs 실행 (Unity Editor에서만 사용)
  → MinimalExample 복제 + MapRoot/입장 문 보존
  → MapRoot 아래 지형·콜라이더·공식 SDK 프리팹 생성
  → TrialCommon.txt + 게임별 *Run.txt → Unity TextAsset(*Run.asset) 동기화
  → MapDescriptor.CustomGamemode에 TextAsset 연결
  → SDK MapExportSettings에서 해당 씬과 CUSTOM 스크립트 선택
  → SDK 검증 → Windows·Android 번들 ZIP → mod.io → Quest CUSTOM 모드
```

`PortBuildCommon.cs`가 템플릿 복제, 공식 입장 문 확인, 콘텐츠 교체,
머티리얼/지형 생성, Luau 연결, 씬 저장과 Build Settings 선택을 공통 처리한다.
`PortSuiteBuilder.cs`는 10개 씬을 차례로 재생성하며 마지막 Tower를 선택한다.
**빌더 C#은 배포되는 게임 로직이 아니다.** Gorilla Tag 본체가 플레이어 이동과
손·보드 등 공식 상호작용을 실행한다. CUSTOM 모드의 Luau가 로컬 위치, 시간,
점수·목표, 복귀, 진동 등을 SDK가 허용한 범위에서 처리한다.

## 레벨과 좌표

Tower는 20·24·28단 코스의 위치가 각각 다르다. 나머지 9개 맵은 `TrialCommon.txt`의 준비·진행·실패·클리어 상태와 버튼 입력을 공유한다. 레벨마다 목표 수, 난이도 또는 시간이 달라진다. 조작과 남은 제약은 [업로드·플레이 안내](Exports/PLAY-AND-UPLOAD.md)를 따른다.

SDK는 입장 문이 Virtual Stump와 맞도록 Export 씬의 원점을 옮긴다. Luau는 씬의 `PortOrigin`을 읽어 시작점과 고정 판정 영역을 배치한다. 빌더와 스크립트의 좌표 계약은 회전 없는 기준점이다.

## 검증 구분

- **씬 생성 및 SDK 검사**는 컴포넌트와 맵 구성을 확인한다.
- **ZIP 검사**는 각 맵의 시작 씬, CUSTOM 스크립트, Android·Windows 번들과 압축 무결성을 확인한다.
- **Quest 실기기**에서는 시작, 손 조작, 다음 레벨, 실패 복귀, Virtual Stump 복귀를 맵마다 확인해야 한다. 구현은 싱글 시험용이다.

[검증 이력](PORT_LOG.md)
