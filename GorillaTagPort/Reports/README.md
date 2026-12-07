# 멀티플레이 작업 공유

사용자가 2026-11-18 게임별 코드 채팅에 멀티플레이 구현을 분담하고, 작업 내역을 총괄 채팅에 공유하도록 요청했다. 각 게임의 STATUS.md가 이어서 작업할 때 읽는 최신 기록이다.

## 담당 채팅과 기록

| 게임 | 코드 채팅 ID | 진행 기록 |
| --- | --- | --- |
| Tower | 01a1e74e-6c4a-7ee1-b7ab-fd9262bec3c1 | Tower/STATUS.md |
| Cart | 01a1e74e-7212-7d02-b62f-f3790a095368 | Cart/STATUS.md |
| Magnetic | 01a1e74e-781b-7432-b661-4e1649c81bf2 | Magnetic/STATUS.md |
| Survivor | 01a1e74e-7f21-73e1-93b0-32a299b41559 | Survivor/STATUS.md |
| Samurai | 01a1e449-77ec-70d3-8a0c-24fbe5975ded | Samurai/STATUS.md |
| Echo | 01a1e74e-86b0-7930-9c93-d7e8cd65f388 | Echo/STATUS.md |
| HoseCleaner | 01a1e74e-8d92-7002-ba9e-9ccf6d11b3c4 | HoseCleaner/STATUS.md |
| Plunger | 01a1e74e-94e9-7c42-8080-f3cc44ecebfb | Plunger/STATUS.md |
| Squishy | 01a1e74e-9d58-7d51-af5b-000fecaa9bb6 | Squishy/STATUS.md |
| Fighting | 01a1e74e-a5f6-7402-ad8f-ec0bd7766cdb | Fighting/STATUS.md |

총괄 채팅 ID는 01a17bb2-fec7-7d70-a4dd-6de38eaa65ea다. 사용자는 이 채팅으로 작업 내역을 보고하는 메시지 전송도 승인했다. 완료·차단·공통 API 변경 시에 요약과 STATUS.md 경로를 전달한다. 중간 진행은 파일에 기록한다.

## 기록할 내용

- 갱신 시각과 현재 단계, 다음 행동
- 구현한 동작과 변경 파일
- 공통 코드 의존성 및 다른 맵에 영향을 주는 API
- 실제 실행한 검증 명령과 결과, 로그와 산출물 경로
- 모킹·SDK·실기기·업로드 각각의 확인 상태
- 발견한 문제와 총괄의 판단이 필요한 항목

재개 시 기존 코드와 이 기록을 먼저 대조한다. 에디터나 모킹 검사만으로 실기기 완료를 표시하지 않는다. 현재 mod.io의 비공개 활성 버전은 1.3.1-qa이며 로컬 멀티플레이 구현 상태와 구분해 기록한다.

## 공통 작업

Samurai 코드 채팅이 공통 네트워크 모듈과 API 문서의 첫 담당이다. 공통 API와 구성 순서는 Reports/MULTIPLAYER-CONTRACT.md에 기록하고 총괄에 보고한다. 다른 게임은 해당 게임의 입력·상태·룰·테스트를 담당한다. 공통 파일 수정이 필요한 경우 변경 지점을 기록해 총괄이 통합한다.

최초 구현 목표는 같은 맵에서 2~4명이 참여하는 시험판이다. 협동/경쟁 방식은 게임별 STATUS.md에 기록한다. 예외적으로 Fighting은 1대1과 대기·관전을 설계한다. 중도 입장, 이탈·호스트 변경, 중복·지연 이벤트, 재시작과 프레임·네트워크 제한을 검증한다.
