# 4-3C · 첫 번째 모델링 작업

[작업 현황](../TASKS.md) · [폴리싱 순서](../POLISH.md) · [강변 원화](../Lantern/River.png)

![실제 Unity 근접 촬영](Cradle.png)

[게임 시점](Play.png) · [부두 사선 시점](Pier.png) · [자동 발사대가 늘어난 장면](Fleet.png)

## 모델과 재질

- [수동 발사대](../../FireworksGame/Assets/Scripts/World/Launcher.cs)는 낮은 목재 받침에 두 지지대를 세웠다. 남색 포신의 안쪽 벽과 황동 테두리를 한 단면에서 회전시켜 만들었다. 포신 표면에는 불꽃 문양을, 받침 앞에는 물결을 새겼다. 심지와 불씨는 반동을 따라 움직인다.
- [나무 부두](../../FireworksGame/Assets/Scripts/World/TimberPier.cs)는 강 쪽으로 판재를 40줄 깔고 이음매를 다르게 배치한다. 말뚝 하나마다 밧줄이 세 바퀴 감기고 두 말뚝 사이에서 늘어진다. 발사대 옆의 작은 등롱은 부두 양쪽 바닥등으로 옮겼다.
- [표면 셰이더](../../FireworksGame/Assets/Resources/Shaders/FWCedar.shader)는 나뭇결과 옹이, 등불 아래의 빛과 접촉 음영을 계산한다. 바닥등의 빛과 그림자는 고정 위치를 기준으로 한다. 등불이나 말뚝을 움직이면 셰이더의 위치도 맞춰야 한다.
- 프로젝트의 런타임 메시 제작 방식을 유지했다. 별도 FBX나 외부 모델링 서비스가 필요 없다. 강변과 호수는 같은 부두와 수동 발사대를 쓴다. 자동 발사대와 인물은 기존 모델이다.

## 다시 확인하기

Windows 빌드에 다음 인수를 붙이면 별도 테스트 저장에서 조준, 발사, 개화, 근접 촬영을 실행한다. 마지막 두 장만 검토용으로 카메라를 옮긴다. 일반 플레이의 시야각과 좌표 변환은 유지했다.

```text
-batchmode -fwplaytest -fwdemo -fwpier -fwshots Logs/Pier
```

[검사 코드](../../FireworksGame/Assets/Scripts/Game/DemoDirector.cs)에서 포신 축부터 발사점까지의 길이 0.56과 발사 후 환호 증가를 확인한다. 실제 사용자의 선호와 장시간 플레이는 별도 검토 대상이다.
