[← 까망이 다운로드와 첫 실행](../README.md)

# 까망이에게 첫 버그 먹이기

## VS Code 연결

1. Windows에서 로컬 VS Code 1.96 이상을 열고 **Ctrl+Shift+P**를 누르세요.
2. **Extensions: Install from VSIX...** 를 찾아 압축을 푼 폴더의 `debugger-companion-1.1.0.vsix`를 선택하세요. 요청이 나오면 창을 다시 로드하세요.
3. 까망이를 우클릭한 뒤 **상세 설정 → 환경설정**에서 **개발자 모드**와 **거미줄 사용**을 켜고 저장하세요.
4. **연결됨 · 런타임 감지 켜짐**을 확인하세요. 한 번에 편집기 창 1개만 연결됩니다.

## Python으로 나방 잡기

Python과 VS Code의 Python Debugger 확장이 필요합니다. 연습용 폴더에 `bug.py`를 만들고 저장하세요.

```python
people = 0
print(10 / people)
```

1. **F5**로 현재 Python 파일을 디버깅하세요. 0으로 나누는 예외에서 멈추면 나방이 나와요. 멈추지 않으면 실행 및 디버그 패널에서 처리되지 않은 예외 중단을 켜 주세요.
2. 까망이가 나방을 거미줄로 감쌀 때까지 기다린 뒤 **Shift+F5**로 중지하세요.
3. 파일을 닫지 말고 `people = 1`로 바꿔 저장하세요.
4. 같은 파일을 **F5**로 다시 실행하세요. 정상 종료가 확인되면 까망이가 고치를 회수하고 10 XP를 받아요.

까망이는 디버거가 알려 주는 실행 결과로 식사 시점을 정합니다. 다른 입력에서도 코드가 올바르게 동작하는지까지 검사하지는 않아요.

## JavaScript와 TypeScript로 도전하기

Node.js가 필요합니다. TypeScript 예제는 `.ts` 파일을 직접 실행할 수 있는 Node.js 환경에서 진행하세요. 아래 설정은 새 연습용 폴더의 `.vscode/launch.json` 예시입니다.

```json
{
  "version": "0.2.0",
  "configurations": [
    {
      "type": "node",
      "request": "launch",
      "name": "까망이와 현재 파일 실행",
      "program": "${file}",
      "console": "internalConsole"
    }
  ]
}
```

**JavaScript** · `bug.js`에서 배열 길이를 `-1`로 실행한 다음 `3`으로 바꿔 보세요.

```js
const lengthWanted = -1;
console.log(new Array(lengthWanted));
```

**TypeScript** · `bug.ts`에서 JSON 문자열의 `5` 뒤에 있는 쉼표를 지우면 됩니다.

```ts
const payload: string = '{"score": 5,}';
console.log(JSON.parse(payload));
```

각 파일을 열고 위 실행 구성을 선택한 뒤 Python 예제와 같은 순서로 진행하세요. 오류로 멈춰 나방이 잡힌 뒤 디버깅을 중지하고 수정·저장한 다음 **F5**로 다시 실행합니다.

## 나방이 안 보일 때

- 터미널에서 직접 실행하거나 Ctrl+F5로 실행하면 런타임 나방이 나오지 않아요. 실행 환경이 없어서 시작하지 못하거나 빌드에 실패한 경우도 마찬가지예요.
- 앱과 확장이 모두 1.1.0인지, VS Code 설정에서 `kkamangi.runtime`이 켜져 있는지 확인하세요.
- Node.js에서는 표준 오류 출력이 남거나 정상 종료 신호가 불분명하면 식사가 보류될 수 있어요.
- 코딩 없이 먹이를 주려면 일반 모드로 돌아가 **돌봄 · 놀이 → 먹이와 고치**를 열어 주세요.

## 파일 확인

PowerShell에서 다운로드한 ZIP이 있는 폴더를 열어 다음 명령을 실행하세요.

```powershell
Get-FileHash .\Debugger-1.1.0-win-x64.zip -Algorithm SHA256
```

결과를 [배포본 체크섬](../downloads/Debugger-1.1.0-win-x64.zip.sha256)과 대조하세요. 값이 다르면 실행하지 말고 파일을 다시 받아 주세요.

## 저장과 업데이트

설정과 성장 기록은 `%LOCALAPPDATA%\Debugger.Companion`에 저장됩니다. 백업하려면 먼저 알림 영역에서 까망이를 종료한 다음 해당 폴더를 복사해 주세요. 업데이트할 때는 기존 버전을 종료하고 새 ZIP을 별도 폴더에 모두 푼 뒤 앱과 확장을 함께 업데이트하세요.

