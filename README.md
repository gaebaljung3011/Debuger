# 까망이 · 버그를 먹는 바탕화면 거미

![웃고, 화내고, 졸고, 눈을 비비는 까망이](docs/emotions.png)

코드를 실행하다 오류가 나면 까망이가 나방을 잡아 둬요. 같은 파일을 고쳐 다시 실행하면 그제야 식사를 합니다. 코딩을 쉬는 날엔 직접 먹이를 주거나 거미줄을 흔들어 놀아 주세요.

**[Windows x64용 까망이 다운로드 ↓](https://github.com/gaebaljung3011/Debuger/raw/refs/heads/main/downloads/Debugger-1.1.0-win-x64.zip)**　·　v1.1.0　·　약 73 MB　·　[SHA-256](downloads/Debugger-1.1.0-win-x64.zip.sha256)

## 처음 키우는 분께

1. 위 ZIP 파일을 다운로드하고 원하는 폴더에 **압축을 모두 풀어 주세요.**
2. `win-x64` 폴더에서 **`Debugger.exe`** 를 실행하세요. 옆의 DLL과 `assets` 폴더도 함께 있어야 해요.
3. 화면 아래쪽에서 까망이를 찾아 머리를 문질러 보세요. 안 보이면 전체 화면을 종료하고 작업 표시줄 알림 영역의 거미 아이콘을 눌러 보세요.

일반 모드는 별도 .NET 설치나 VS Code 없이 바로 쓸 수 있어요. 이 배포본에는 코드 서명이 없습니다. [파일 확인 방법](docs/guide.md#파일-확인)

## 오늘은 뭘 해 볼까요?

까망이나 알림 영역의 거미 아이콘을 우클릭하고 **상세 설정**을 열어 주세요.

| 하고 싶은 일 | 찾아갈 곳 |
| --- | --- |
| 황금벌레 먹이기 | 일반 모드 → 돌봄 · 놀이 → 먹이와 고치 |
| 점프시키기, 몸단장, 낮잠 | 돌봄 · 놀이 |
| 배부른지 확인하기 | 상태 · 기록 |
| 털 색, 크기, 장식 바꾸기 | 환경설정 → 변경 사항 저장 |

## 영상처럼 버그 먹이기

ZIP에 들어 있는 VS Code 확장 `debugger-companion-1.1.0.vsix`를 설치한 뒤 **개발자 모드**와 **거미줄 사용**을 켜 주세요. 런타임 오류를 먹이려면 VS Code에서 **F5**로 디버깅해야 해요. 파일을 닫거나 디버깅을 중지하는 것만으로는 먹지 않아요.

**[Python · JavaScript · TypeScript 예제 따라 하기 →](docs/guide.md)**

---

개발중 EP.01 · 이 저장소는 Windows 배포본과 사용 안내를 제공합니다. 아래에서 소스 코드와 개발 자료도 확인할 수 있습니다.

## 개발 자료

[소스 빌드 및 테스트](docs/DEVELOPMENT.md) · [구조](docs/ARCHITECTURE.md) · [검증 기록](docs/TESTING.md) · [알려진 문제](docs/KNOWN_ISSUES.md)

[앱과 VS Code 확장 v1.1.0](https://github.com/gaebaljung3011/Debuger/releases/tag/v1.1.0)

## 라이선스

Copyright (c) 2026 개발중 (gaebaljung)

까망이의 앱, VS Code 확장, 문서 및 직접 제작한 리소스에는 [MIT 라이선스](LICENSE)를 적용합니다. 자유롭게 사용하고 수정하거나 상업적으로 배포할 수 있습니다. 복사본이나 상당 부분을 배포할 때는 저작권 표시와 라이선스 전문을 함께 포함해 주세요.

기존 v1.1.0 배포본에도 같은 조건이 적용됩니다. 재배포할 때는 [LICENSE](LICENSE)를 함께 제공해 주세요. .NET 런타임 등 제3자 구성 요소는 ZIP의 `licenses` 폴더에 있는 각 라이선스를 따릅니다.
