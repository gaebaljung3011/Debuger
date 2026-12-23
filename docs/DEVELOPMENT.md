# Debugger · 까망이 1.1.0

Windows x64 바탕화면에서 사는 반려 거미입니다. 일반 모드만 사용하면 VS Code와 VSIX는 필요 없습니다.

- 바로 실행하려면 이전 버전을 트레이에서 종료한 뒤 **build/v1.1/win-x64/Debugger.exe**를 엽니다.
- 다른 컴퓨터로 가져갈 때는 **build/Debugger-1.1.0-win-x64.zip**을 복사하고 전체를 풉니다.
- 개발자 모드용 확장은 **build/v1.1/debugger-companion-1.1.0.vsix**입니다.

[조작과 설치](USER_GUIDE.md) · [현재 상태](PROGRESS.md) · [검증 기록](TESTING.md) · [제약](KNOWN_ISSUES.md) · [배포](RELEASE.md)

거미 또는 트레이에서 **상세 설정**을 열어 개발자 모드를 켭니다. 런타임 예외는 1.1 앱과 VSIX를 함께 사용해 F5로 테스트합니다. 조작은 **돌봄 · 놀이**에 모았습니다.

## 개발

src/Core는 행동과 물리, 저장 및 진단 로직입니다. src/App은 WPF 창과 렌더링, Win32 연동을 담당합니다. assets에 스킨, 대사, 효과음과 물리 설정이 있습니다. extensions/vscode는 TypeScript 확장입니다.

현재 PC에서는 .sdk와 .home/packages를 사용하는 dev.ps1을 제공합니다. 새 환경에서는 .NET 10 SDK, Node.js, PowerShell 7을 준비하고 extensions/vscode에서 npm install --ignore-scripts를 실행합니다. 패키징 스크립트가 참조하는 런타임 버전과 라이선스 경로도 확인합니다.

```powershell
./dev.ps1 restore Debugger.slnx -r win-x64 '/m:1'
./dev.ps1 build Debugger.slnx -c Release --no-restore '/m:1' '/p:UseSharedCompilation=false'
./dev.ps1 test tests -c Release --no-build
./extensions/vscode/package.ps1
node --test extensions/vscode/test/tracker.cjs extensions/vscode/test/runtime.cjs
./dev.ps1 publish src/App -c Release -r win-x64 --self-contained true --no-restore -o build/v1.1/win-x64 '/m:1' '/p:UseSharedCompilation=false'
./package-release.ps1
```

기존 배포본과 섞이지 않게 게시 출력 폴더는 빌드 전 확인합니다. package-release.ps1은 1.1.0 ZIP과 체크섬을 다시 만듭니다. 테스트 모드는 docs/TESTING.md를 참고하세요.
