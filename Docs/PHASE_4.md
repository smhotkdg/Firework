# 4단계 · 사용성과 사운드

## 4-1 이어하기와 저장 데이터 복구

[실행과 수동 복구 방법](../README.md) · [복구 화면](Recovery.png) · [현재 단계](TASKS.md)

일반 실행은 저장 형식 v1을 유지한다. 정상 파일은 자동으로 이어서 현재 밤과 보유 금화를 표시한다. 정산을 기다리는 경우 보상 화면으로 복귀한다. 대기 중인 진화 보상은 순서대로 다시 연다. 기록에 시간이 없는 구형 저장은 첫 복귀 때 자리 비움 수입을 계산하지 않는다.

| 시작 시 확인한 상태 | 처리 |
|---|---|
| 기본 파일과 후보 모두 없음 | 첫날 시작 |
| 기본 파일 정상 | 기본 기록 우선 |
| 기본 파일 누락 또는 손상 | 검증된 .bak과 .tmp 중 저장 시각이 최근인 기록 제안. 같은 시각이면 .bak 우선 |
| 검사 중 지원하지 않는 버전 또는 접근 오류 | 쓰기 중단. 저장 폴더 확인, 다시 읽기 또는 종료 |
| 읽은 기록 모두 손상 | 새 저장은 두 번 확인해야 생성 |

[복구 판정](../FireworksGame/Assets/Scripts/Game/SaveReview.cs)은 파일을 변경하지 않는다. [복구 창](../FireworksGame/Assets/Scripts/UI/HudSave.cs)이 열린 동안 플레이와 자동 저장을 멈춘다. 확정 직전에 파일 내용을 다시 대조하고 바뀌었다면 중단한다. 교체 전 기록은 같은 폴더의 `festival.json.damaged-식별자`와 그 뒤에 .bak, .tmp가 붙은 파일들로 남긴다. 초기화 백업과 이전 축제 기록은 직접 선택해 복사해야 한다.

플레이 중 저장 실패 시 화면 상단 버튼으로 재시도할 수 있다. 일반 공연 중 자동 저장 간격은 15초다. Esc 메뉴에서 Q로 종료할 때 저장에 실패하면 창을 유지한다. 운영체제에서 강제로 종료하거나 디스크에 쓸 수 없는 동안의 변경까지 보장하지는 않는다.

## 재현 절차

Unity의 Run Logic Tests와 Build Windows를 실행한 후 저장을 분리한 Windows 검사로 확인한다. 아래 검사는 고유 임시 파일에서만 손상과 쓰기 실패를 재현한다. 오류 처리 확인을 위해 임시 경로에 한 차례 접근 거부 로그가 발생한다.

```powershell
Set-Location FireworksGame
$flags = "-batchmode -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -fwplaytest -fwrecoverycheck -fw720 -fwshots `"$PWD\Logs\RestoreQA`" -logFile `"$PWD\Logs\RestoreQA.log`""
$run = Start-Process .\Builds\Win64\FIREWORKS.exe -WindowStyle Hidden -ArgumentList $flags -Wait -PassThru
if ($run.ExitCode -ne 0 -or !(Select-String 'RECOVERY PASS' Logs/RestoreQA/demo_log.txt -Quiet)) { throw '복구 검사 실패' }
```

## 4-1 결과

- Windows 빌드 오류 0건, 로직 검사 148개 통과. 손상, 누락, 잘못된 보상, 지원하지 않는 버전, 접근 오류, 복구 대기 중 파일 변경을 포함했다.
- 1280×720에서 잘린 JSON을 감지하고 둘째 밤 375금 백업을 선택했다. 정산 선택 직후 쓰기 실패를 유도하고 재시도했다. 장면을 다시 열어 남은 진화 보상을 선택하고 다시 불러와 도감 2개, 밤 완주 1회, 중복 선택창 없음을 확인했다.
- 별도 초기화 검사와 강변 첫날 검사가 통과했다. 일반 저장 파일의 해시는 유지됐다. 강제 전원 차단, 실제 디스크 용량 소진, 동시 실행 충돌은 시험하지 않았다. Unity 빌드 종료 시 기존 JobTempAlloc 경고가 남았다.
