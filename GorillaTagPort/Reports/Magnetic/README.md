# Magnetic Run 협동 인계

2.0.0-coop-qa 로컬 패키지 준비 완료. 실제 Quest 두 대는 미검증이다.

최종 ZIP은 [MagneticPort.zip](../../Exports/Magnetic-2.0.0-coop-qa/MagneticPort.zip)이며 161,971 bytes, SHA256 `2757c089de2e87315d475abc7e6ceed335cf822913e91f42c297f6fdea82b21a`다. maxPlayers=2, 세 다리에서 유지/통과 역할을 교대하고 마지막 공동 출구와 재시작을 지원한다.

[플레이·재생성·검증 안내](../../Exports/Magnetic-2.0.0-coop-qa/README.md), [릴리스 명세](../../Exports/Magnetic-2.0.0-coop-qa/release-manifest.json), [번들 감사](../../Exports/Magnetic-2.0.0-coop-qa/package-audit.json), [상세 STATUS](STATUS.md)를 기준으로 인계한다. 두 플랫폼 report는 모두 Succeeded/errors0/warnings0이며 실제 번들 SHA256과 연결했다. SDK의 Build Finished Failure 로그 표기와 별도로 저장 report를 새 에디터에서 판독했다.

UnityPy 감사 실행 CWD는 C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Data/Resources다. 최종 ZIP 추출원문의 2VM5개 테스트와 공식 Luau 컴파일은 통과했다. 외부 업로드는 총괄 담당이다.
