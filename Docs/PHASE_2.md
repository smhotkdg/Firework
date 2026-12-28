# 2단계 · 강변의 변화와 불꽃 세 가지

[9초 비교 영상](Firework-Phase2.mp4) · [작업 현황](TASKS.md) · [아트 방향](ART_DIRECTION.md)

## 게임에서 확인할 변화

영상은 Windows 빌드의 자동 연출로 촬영했다. 같은 위치와 크기 강화 4단계에서 각각 3초씩 비교한다. 촬영용으로 관객과 강화 상태를 지정했고 소리는 담지 않았다.

| 구간 | 주력 | 확인할 특징 |
|---|---|---|
| 0~3초 | 별의 궤도 | 청록색 불씨가 기울어진 타원을 이룬다. |
| 3~6초 | 비단 폭포 | 부채꼴로 퍼진 보라색 꼬리가 서로 다른 길이로 떨어진다. |
| 6~9초 | 황금 화원 | 작은 금빛 꽃 다섯 송이가 차례로 열린다. |

관객이 5명이면 첫 노점, 10명이면 두 번째 노점, 25명이면 나머지 두 노점에 등불이 켜지고 강에 등불 배가 나타난다. 입장과 수입 계산은 기존 규칙을 유지한다.

강화창에서는 마우스를 올린 칸의 선행 경로를 굵게 표시하고, 첫날에는 선택한 경로를 기본으로 강조한다. 가격과 잠금 문구를 키우고 조준점에는 어두운 외곽선을 추가했다. 자동 발사의 밝기와 밀도를 낮추고 조합 알림을 위로 옮겼다. 감상 모드에서는 새로 터지는 꽃에 연쇄 표시를 그리지 않는다.

## 초기화와 저장 보호

[초기화 및 복구 방법](../README.md)을 따른다. 초기화는 도감과 특전까지 지우므로 완주 후 새 축제 시작과 구분한다. 체험용 저장에서만 자동 초기화 검사를 허용한다.

## 검증 기록

- Unity 로직 검사 111개 통과. 초기화 백업이 다음 자동 저장 뒤에도 남고 저장 실패 시 원본이 유지되는지 확인했다.
- Windows 빌드 오류 0건. 1600×900 첫날 자동 검사가 둘째 밤까지 통과했다. 경제 시뮬레이션 30행이 기존 기준과 일치했다.
- 1280×720 배치 캡처에서 강화 트리, 세 주력과 관객 변화, 초기화 확인창을 점검했다. 취소 후 진행 유지, 확정 후 첫날과 오디오 재개, 일반 저장 해시 유지도 확인했다.
- 1단계 참가자 관찰은 보류했다. 빌드 종료 시 편집기의 JobTempAlloc 경고가 남았으며 성능과 메모리 측정은 제외했다.

## 재현

빌드 후 저장소 루트에서 PowerShell로 실행한다. 영상 인코딩에는 FFmpeg가 필요하다. 정지 화면만 필요하면 첫 명령의 실행 인수에서 `-fwreel`을 빼고 인코딩을 생략한다.

```powershell
$root = Join-Path $PWD 'FireworksGame'
$exe = Join-Path $root 'Builds\Win64\FIREWORKS.exe'
$out = Join-Path $root ('Logs\Review-' + (Get-Date -Format yyyyMMdd-HHmmss))
$flags = '-batchmode -fwdemo -fwfestival -fw720 -fwreel -fwshots "{0}"' -f $out
Start-Process $exe -ArgumentList $flags -WindowStyle Hidden -Wait
ffmpeg -framerate 30 -i "$out\frame_%04d.png" -c:v libx264 -crf 17 -pix_fmt yuv420p -movflags +faststart "$out\Firework.mp4"
$reset = '-batchmode -fwplaytest -fwresetcheck -fw720 -fwshots "{0}\Reset"' -f $out
Start-Process $exe -ArgumentList $reset -WindowStyle Hidden -Wait
Get-Content "$out\Reset\demo_log.txt"
```

## 2-3 · 화면 비율과 가림 검수

수동 조준점에 어두운 테두리와 네 방향 눈금을 추가하고 금화보다 앞에 그린다. 점수는 실제 글자 폭과 화면 배율을 기준으로 꽃의 좌우에 배치한다. 숫자가 떠오르는 범위가 겹치면 직접 발사와 대박 점수를 우선 표시한다. 환호와 수입 계산은 유지한다. 조준점에 닿는 동안만 점수를 숨기고, 왼쪽 위로 조준하면 관객과 환호 표시가 잠시 사라진다.

연쇄 알림과 일반 안내는 위쪽 중앙을 번갈아 사용한다. 정산 버튼은 오른쪽 위로 옮겼다. 강화창과 보상 카드 뒤에 점수와 정산 버튼이 비치지 않도록 처리하고 보상 선택 안내에는 어두운 배경을 넣었다.

### 확인 범위

| 창 크기 | 자동 발사대 | 조준 좌표 최대 오차 | 강화창 → 정산 → 카드 선택 |
|---|---|---|---|
| 1280×720 | 30대, 60대 | 0.002px | 통과 |
| 1920×1080 | 30대, 60대 | 0.003px | 통과 |
| 2560×1080 | 30대, 60대 | 0.003px | 통과 |

9번째 밤의 강화와 자원을 지정해 발사대 30대와 60대에서 각각 중앙, 왼쪽 위, 오른쪽 위, 위쪽 중앙으로 발사한다. 같은 조건에서 비교하기 위해 연쇄 알림과 일반 안내를 동시에 요청한다. 알림에 표시한 5연쇄는 검사용 예시다.

조준 오차는 일반 창 HUD에서 조준점 중심과 세 깊이의 개화 좌표를 화면에 투영한 위치 사이의 거리다. 화면 좌표에서 조준 좌표로 되돌리는 변환도 확인한다. 창별로 정산 버튼, 강화창, 카드 3장의 경계를 검사하고 UI 레이캐스트로 두 번째 카드를 선택해 10번째 밤 진입을 확인한다.

숨긴 Windows 창의 기본 캡처가 검게 나와 이미지 저장 시에만 같은 크기의 카메라 렌더 타깃을 사용한다. 좌표와 클릭은 원래 화면에서 검사한다. 물리 모니터나 실제 사용자 조작감 검증은 포함하지 않는다.

### Windows에서 다시 검사하기

[Windows 빌드](../README.md)를 만든 뒤 저장소 루트에서 실행한다. 창 크기가 달라지면 실제 로그의 첫 줄을 확인한다. 일반 저장은 사용하지 않는다.

```powershell
$root = Join-Path $PWD 'FireworksGame'
$exe = Join-Path $root 'Builds\Win64\FIREWORKS.exe'
foreach ($w in 1280, 1920, 2560) {
    $h = if ($w -eq 1280) { 720 } else { 1080 }
    $out = Join-Path $root ("Logs\Layout-$w-" + (Get-Date -Format yyyyMMdd-HHmmss))
    $flags = '-screen-fullscreen 0 -screen-width {0} -screen-height {1} -fwdemo -fwlayout -fwshots "{2}" -logFile "{2}.log"' -f $w, $h, $out
    $player = Start-Process $exe -WindowStyle Hidden -ArgumentList $flags -Wait -PassThru
    $result = Get-Content "$out\demo_log.txt"
    if ($player.ExitCode -ne 0 -or $result[-1] -ne 'LAYOUT PASS' -or $result[0] -ne "window ${w}x${h} Windowed") {
        throw "검사 실패 $out"
    }
    $result | Select-String 'window|auto=|LAYOUT'
}
```
