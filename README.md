# FIREWORKS · 불꽃이 머무는 밤

강가에서 두 아이를 위해 쏜 한 발이 관객을 모으고, 관객이 쓴 돈으로 다음 공연을 키우는 Windows용 Unity 게임입니다. Steam 유료 출시를 준비하고 있습니다.

**이어서 작업하려면 [진행 현황과 다음 작업](Docs/TASKS.md)을 먼저 확인하세요.** 현재 구현은 [강변 축제 가이드](FESTIVAL.md), 출시 방향은 [게임 기획서](Docs/GAME_DESIGN.md)에서 확인할 수 있습니다. [초기 기획](FIREWORKS.md)과 [개발 노트](FireworksGame/DEV_NOTES.md)에는 이전 버전의 수치가 남아 있습니다.

## 다른 PC에서 실행하기

1. Git과 Unity Hub를 설치하고 Hub에서 로그인합니다. [프로젝트 버전](FireworksGame/ProjectSettings/ProjectVersion.txt)과 같은 Unity **6000.6.12f1**을 설치합니다. 대상은 Windows x64입니다.
2. 새 작업 폴더에서 아래 명령을 실행합니다. 이미 복제한 곳에서는 작업 상태를 확인한 뒤 `git pull --ff-only origin main`으로 갱신합니다.

```powershell
git clone https://github.com/smhotkdg/Firework.git
Set-Location Firework
git status -sb
```

3. Unity Hub에서 **Add → Add project from disk**로 저장소 안의 `FireworksGame` 폴더를 선택합니다. 첫 실행은 패키지 다운로드와 임포트가 끝날 때까지 기다립니다.
4. `Assets/Scenes/Main.unity`를 열고 Play를 누릅니다. 마우스로 조준하고 클릭 또는 Space로 발사합니다. U 또는 Tab으로 강화하고 Enter로 밤을 정산합니다.
5. 에디터의 **FIREWORKS → Run Logic Tests**로 확인하고 **Build Windows**로 빌드합니다. 실행 파일은 `FireworksGame/Builds/Win64/FIREWORKS.exe`입니다. 빌드 시 Setup이 메인 장면을 다시 만드므로 수동으로 편집한 장면은 먼저 보존하세요. [빌드 코드](FireworksGame/Assets/Editor/ProjectSetup.cs)

Git에는 소스와 패키지 설정, 문서가 들어 있습니다. 빌드 출력, Library, 개인 저장 파일은 PC별로 관리합니다. 작업을 마칠 때 `git diff`로 자동 생성 변경을 구분하고, 자산 추가 시 대응하는 .meta 파일도 함께 관리하세요.

## 벚꽃 호수 시제품

Windows 빌드를 만든 뒤 [Lake.cmd](Lake.cmd)를 실행합니다. 하늘의 분홍색 원 안을 조준하고 **지금 발사!** 문구가 뜰 때 클릭하거나 Space를 누릅니다. 떨어지는 꽃과 불꽃이 겹치면 해당 발의 환호가 두 배가 됩니다. 매번 별도 임시 저장으로 시작하며 일반 실행 파일에서는 기존 강변을 이어갑니다. [시연 영상](Docs/CherryLake.mp4) · [판정과 검증 기록](Docs/PHASE_3.md)

## 피날레 바로 체험하기

최신 Windows 빌드를 만든 뒤 [Finale.cmd](Finale.cmd)를 실행합니다. 1은 별의 궤도, 2는 비단 폭포, 3은 황금 화원입니다. 매번 임시 저장에서 열 번째 밤을 준비하고 잠시 후 공연을 시작합니다. 체험을 끝내면 평소처럼 일반 실행 파일로 기존 게임을 이어갈 수 있습니다. [피날레 영상](Docs/Finale-Gold.mp4) · [검증 기록](Docs/PHASE_3.md)

## 이어하기와 저장 복구

일반 실행에서는 저장한 밤과 금화를 표시하고 자동으로 이어갑니다. 고르지 않은 정산과 진화 보상은 다시 나타납니다. 체험용 실행 파일은 매번 임시 저장을 새로 만듭니다.

- **복구 후 이어하기**가 보이면 표시된 시각, 밤, 금화와 보상 상태를 확인하세요. 기본 파일을 읽을 수 없을 때 이전 백업과 임시 저장 중 유효한 최신 기록을 제안합니다. 복구 시 기존 파일을 별도 보관합니다. 마지막 저장 이후의 진행은 빠질 수 있습니다.
- **저장 폴더**에서 다른 백업을 확인할 수 있습니다. 아래 초기화 백업을 복사한 뒤 **다시 읽기**를 누르세요. 사용할 기록이 전혀 없으면 두 번 확인한 후 첫날부터 시작할 수 있습니다. 버전이 맞지 않거나 접근 권한이 없을 때는 새 저장을 만들지 않습니다.
- **저장 실패**가 표시되면 종료 전에 저장 공간과 권한을 확인하고 화면 상단의 안내를 클릭해 다시 저장하세요. 강제 종료하면 저장되지 않은 진행을 잃을 수 있습니다.

[복구 기준과 검사 절차](Docs/PHASE_4.md)

## 테스트 중 진행 초기화

게임에서 **Esc → 진행 초기화 · 테스트 → 초기화하고 시작**을 선택하면 첫날로 돌아갑니다. 확인창에서 Esc를 누르면 취소합니다. 도감, 영구 특전, 보상, 금화, 강화까지 모두 초기화하며 화면과 소리 설정은 유지합니다. 일반 실행에서는 현재 진행을 먼저 별도 백업합니다. 저장을 읽지 못한 상태에서는 초기화가 비활성화됩니다.

- 일반 저장은 `%USERPROFILE%\AppData\LocalLow\FireworksStudio\FIREWORKS\festival.json`입니다. 초기화 백업은 같은 폴더의 `festival.json.reset-숫자`입니다. 숫자가 클수록 최근 백업입니다.
- 복구하려면 게임을 완전히 종료하고 현재 파일을 다른 이름으로 보관한 다음 원하는 백업을 복사해 `festival.json`으로 이름을 바꿉니다.
- 기존 진행을 보존하고 반복 테스트하려면 아래 체험 모드를 권장합니다. 체험 모드의 초기화는 해당 임시 저장에만 적용됩니다.

## 첫날을 새로 체험하기

현재 소스로 **FIREWORKS → Build Windows**를 실행한 뒤 저장소 루트의 [Playtest.cmd](Playtest.cmd)를 더블클릭합니다. 실행할 때마다 임시 파일을 새로 만들어 첫날부터 시작합니다. 이어서 플레이하려면 평소처럼 `FireworksGame/Builds/Win64/FIREWORKS.exe`를 실행하세요. [1단계 검증 기록](Docs/PHASE_1.md)과 [첫 사용자 관찰표](Docs/TASKS.md)에 비교 기준이 있습니다.

## 문서 지도

| 궁금한 내용 | 문서 |
|---|---|
| 현재 어디까지 왔나 | [작업 현황](Docs/TASKS.md) |
| 지금 게임의 강점과 결함 후보는 무엇인가 | [게임 분석](Docs/GAME_ANALYSIS.md) |
| 어떤 게임을 판매할 것인가 | [게임 기획](Docs/GAME_DESIGN.md) |
| 어떤 순서로 개발할 것인가 | [로드맵](Docs/ROADMAP.md) |
| 무엇이 화면에서 달라져야 하나 | [아트 방향](Docs/ART_DIRECTION.md) |
| 성장 속도를 어떻게 검증하나 | [경제와 밸런스](Docs/BALANCE.md) |
| 유료 출시 전에 무엇을 준비하나 | [Steam 출시](Docs/STEAM_RELEASE.md) |
