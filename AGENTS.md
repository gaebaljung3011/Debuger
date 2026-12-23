# 개발 지침
docs/PROGRESS.md와 docs/PROJECT.md 26절부터 읽는다. 한국어 UI와 문서, 영어 식별자를 사용한다.
.NET 10 WPF와 Win32, 순수 C# Core, xUnit을 유지한다. ./dev.ps1 build Debugger.slnx 및 ./dev.ps1 test 후 실제 창을 확인하고 문서를 갱신한다.
캐릭터 외형과 행동을 분리하고 투명 영역 입력을 차단하지 않는다. 사용자 파일과 설정을 보존한다. 초기화는 확인 후 진행한다. 진단 원문 수집과 외부 전송을 금지한다.

v0.6부터 extensions/vscode 변경 시 ./extensions/vscode/package.ps1 과 node --test extensions/vscode/test/tracker.cjs도 실행한다. 개발자 모드의 보상은 포획과 편집 후 해결 확인이 모두 필요하다. 연결 종료, 문서 닫기, 모드 변경을 해결로 처리하지 않는다. 실제 사용자 프로필과 테스트용 VS Code 프로필을 분리한다.

런타임 변경 시 node --test extensions/vscode/test/runtime.cjs도 실행한다. 실제 디버거 검토 절차는 docs/TESTING.md의 1.1.0 항목에 있다.

1.1 배포는 README.md와 package-release.ps1을 참고한다. 검토 실행은 --panel-review, --soak-review 등 별도 검토 옵션으로 하고 기존 사용자 저장 및 로그인 설정을 변경하지 않는다. 검토용 뮤텍스는 하나이므로 창 검증은 순서대로 실행한다.
