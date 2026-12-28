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
- 일반 창과 울트라와이드에서 자동 발사가 밀집했을 때의 가림 검수는 남아 있다. 1단계 참가자 관찰은 보류했다. 빌드 종료 시 편집기의 JobTempAlloc 경고가 남았으며 성능과 메모리 측정은 제외했다.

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
