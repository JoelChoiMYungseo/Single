# 동료 봇10종 로컬 QA 완료 — 2026-12-24

**10개 신규 bot-qa ZIP 모두 로컬 준비 완료.** 최종ZIP코드 입력66검사/공통5검사/컴파일10개/실양번들동료감사10개 PASS. 실제Quest기기0대이며 기존 비공개 맵10개 봇판 업로드·현재버전·비공개·봇판 설명 검증 완료.

전달파일·역할·혼자시작절차: [최종컬렉션](../../Exports/Solo-Bot-QA-20261224/README.md).

구체자료: Packaged/packaged-results.json, 각게임-companion-audit.json, independent-review.md, common-marker-check.log, common-companion.png. 각맵의SDK/독립native보고서정확범위는컬렉션Evidence/각게임/README.md.

원래협동판10ZIP해시불변확인. 과거중간상태/실패후수정로그는개별맵보고서에보존한다.

Plunger 손목 방향 회귀 수정: 사람 손목 down/back에서 봇 발사가 거절되던 문제를 독립 +Z 회전으로 수정했다. 새 ZIP 231808 bytes / SHA256 726d573e3ba07ec1c3e54bf8199beb49aba55ba5361870abc09e6e3cdd35a670. 총괄이 이 ZIP 추출8검사·공식Luau·실양번들 marker 감사를 재실행해 PASS했다. 나머지9개 ZIP은 변경하지 않았다. 구현 설명: ../../Design/COMPANION-IMPLEMENTATION.md.

사이트 확인: 업로드10/10, Private10/10, 현재 bot-qa 버전10/10, 한글 혼자시작 안내와 역할설명10/10. 파일 ID는 upload-status.json. 사용자 약관동의 수신 후 체크·업로드했다. 실제 Quest 플레이 검증은 별도 미실행.
