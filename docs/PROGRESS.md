# 현재 상태

v1.1.0 Windows x64 배포본은 build/Debugger-1.1.0-win-x64.zip에 있다. 앱과 확장을 함께 업데이트한다. 실행 파일은 build/v1.1/win-x64/Debugger.exe, VSIX는 build/v1.1/debugger-companion-1.1.0.vsix다. 이전 파일과 사용자의 설치는 그대로 두었다.

Python, Node.js 기반 JS·TS 런타임 나방을 실제 디버거로 검증했다. C# 67개와 Node 15개 테스트가 통과했다. 거미 및 트레이 우클릭은 5개 기능만 표시하며 상세 설정에 상태 · 기록, 돌봄 · 놀이, 환경설정, 촬영을 모았다. 계획과 한계는 RUNTIME_PLAN.md, TESTING.md 및 KNOWN_ISSUES.md를 참고한다.

## 이전 버전

v1.0.0 로컬 배포본을 build/Debugger-1.0.0-win-x64.zip에 만들었다. build/v1.0/win-x64/Debugger.exe와 선택 설치용 build/v1.0/debugger-companion-1.0.0.vsix가 있다. 이전 버전 폴더도 유지했다.

v0.8의 상태·설정·촬영 패널, 성장·통계 저장, 색상과 장식 변경을 구현했다. v0.9에서 대기 시 렌더링과 창 검사 빈도를 줄이고 24시간 가상 실행과 별도 실제 창 측정을 진행했다. v1.0은 Windows x64 자체 포함 Release, 확장, 사용 설명서, 런타임 라이선스와 SHA256을 준비했다.

남은 확인은 실제 수시간 이상 연속 실행, 서로 다른 Windows 배율을 설정한 모니터, Windows 10, 전체화면 게임, 로그인 자동 시작, 사용자 프로필 초기화와 실제 소리다. TESTING.md와 KNOWN_ISSUES.md에 범위를 구분했다. 이후 공개 배포 여부와 자체 코드 라이선스는 정해지지 않았다.
