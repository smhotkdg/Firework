# 3단계 · 콘텐츠와 반복 플레이

**3-1 강변 피날레 구현과 자동 검증을 마쳤다.** [진행 현황](TASKS.md) · [황금 화원 영상](Finale-Gold.mp4) · [체험 실행](../Finale.cmd)

## 3-1 강변 피날레

열 번째 밤을 정산하면 비행 중인 불꽃을 먼저 계산하고 마지막 환호, 별가루와 주력을 저장한다. 공연은 10.5초간 15발로 구성한다. 첫 두 발은 강변의 두 아이를 표현한다. 가운데 불꽃은 도감의 첫 조합 또는 단독 모양이며, 도감이 비었으면 별을 그린다.

| 주력 | 일곱 발의 흐름 |
|---|---|
| 별의 궤도 | 청록색 고리가 하늘을 한 바퀴 돈다. |
| 비단 폭포 | 왼쪽 위에서 오른쪽 아래로 보라색 꼬리가 이어진다. |
| 황금 화원 | 양쪽에서 금빛 꽃들이 번갈아 피어나 중앙에 모인다. |
| 첫 불씨 | 주력을 장착하지 않았다면 붉은 꽃으로 중앙에 모인다. |

마지막 다섯 발은 양옆과 중앙에 주력을 배치하고 빨강과 청록을 한 번 더 보여 준다. [연출 코드](../FireworksGame/Assets/Scripts/Game/Finale.cs)는 게임의 점수 계산과 별도로 실행한다. 다시 보기 동안 새 환호와 금화는 생기지 않는다.

완주 화면에서 R로 공연을 다시 보거나 Esc로 자유 공연에 들어간다. 자유 공연에서 N으로 돌아온다. 1~3 또는 영구 능력 버튼으로 [새 축제](../FESTIVAL.md)를 즉시 시작한다. 기존 v1 저장에 마지막 밤 상세 내역이 없으면 현재 주력을 사용하며 점수 요약 대신 능력 선택 안내를 표시한다.

## 검증

- Unity 검사 119개와 Windows 빌드, 첫날부터 둘째 밤 진입 검사가 통과했다. 4가지 주력 상태에서 재정산 방지, 저장 후 복원, 새 축제의 초기화를 검사했다.
- 세 가지 주력별로 별도 임시 저장으로 실행했다. 공연 시작 시 저장된 파일을 다시 읽어 완주와 주력, 별가루를 확인했다. 공연 종료 후 다시 보기, 건너뛰기, 자유 공연, 보상창 복귀, 불꽃 기술자 선택과 장면 재시작까지 통과했다. 새 첫날에 도감과 자동 발사대 1대가 남았다. 일반 저장 해시는 유지됐다.
- 캡처는 1280×720, 30fps, 315프레임의 무음 영상이다. 게임은 기존 발사음과 환호를 사용한다. 빌드 종료 시 Unity 편집기 JobTempAlloc 경고는 남아 있다.
- 체험은 열 번째 밤부터 자원을 지정한다. 두 축제를 처음부터 끝까지 잇는 검사와 실제 참가자 관찰은 별도로 남긴다.

## 재현

[빌드 방법](../README.md)에 따라 Windows 빌드를 만든 뒤 저장소 루트에서 실행한다. 각 로그의 마지막 줄은 `FINALE PASS`여야 한다. 프레임을 저장하려면 실행 인수에 `-fwreel`을 추가한다.

```powershell
$root = Join-Path $PWD 'FireworksGame'
$exe = Join-Path $root 'Builds\Win64\FIREWORKS.exe'
foreach ($style in 'Orbit', 'Rain', 'Gold') {
    $out = Join-Path $root ("Logs\Show-$style-" + (Get-Date -Format yyyyMMdd-HHmmss))
    $flags = '-batchmode -fwplaytest -fwfinale {0} -fw720 -fwshots "{1}" -logFile "{1}.log"' -f $style, $out
    $run = Start-Process $exe -WindowStyle Hidden -ArgumentList $flags -Wait -PassThru
    if ($run.ExitCode -ne 0 -or (Get-Content "$out\demo_log.txt" -Tail 1) -ne 'FINALE PASS') {
        throw "피날레 검사 실패 $out"
    }
}
```
