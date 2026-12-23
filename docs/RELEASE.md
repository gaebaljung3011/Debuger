# Debugger 1.1.0 · Windows x64

배포물은 포터블 ZIP이다. win-x64에 자체 포함 WPF 앱과 리소스가 있고 루트에 별도 설치하는 VSIX와 사용 설명서가 있다. 코드 서명과 온라인 게시는 진행하지 않았다.

런타임 감지는 앱과 확장 1.1을 함께 사용한다. 이전 앱의 자동 실행이 설정되어 있다면 이전 앱에서 해제하고 새 앱에서 다시 설정한다. 저장 경로는 기존과 같다.

## 의존성과 권리

- 프로젝트 고유 코드, 그림과 효과음에 대해 별도의 공개 라이선스를 지정하지 않았다. 공개 재배포 조건은 프로젝트 소유자가 정해야 한다.
- Microsoft.NETCore.App.Runtime.win-x64 및 Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.16을 포함한다. 각 패키지의 라이선스와 .NET 제3자 고지문은 licenses 폴더에 있다.
- 확장은 VS Code API와 내장 Node 모듈을 사용한다. VS Code, .NET SDK, npm 개발 패키지와 xUnit은 포함하지 않는다.
- ZIP 외부의 .sha256 파일로 파일 손상을 확인할 수 있다. PowerShell에서 Get-FileHash 명령의 SHA256 결과와 대조한다.
