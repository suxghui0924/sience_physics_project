# SUH 전투 구현

적용 씬: `Assets/09.Scenes/MainScene.unity` (사용자 승인 예외).
코드와 검증 도구는 모두 `Assets/WorkFolder/SUH` 안에 있습니다.

## 체력과 데미지
- `Health`는 추상 기반 클래스입니다. Inspector의 `maxHp`로 시작하며 실행 중 `currentHp`가 줄어듭니다.
- `TakeDamage(int)` / `Heal(int)`, `CurrentHp` / `MaxHp` / `IsDead`, `HealthChanged` / `Died`를 제공합니다.
- 음수 데미지는 무시하며, HP는 0 이하로 내려가지 않습니다. 죽은 대상은 추가 피격/회복을 무시합니다.
- `PlayerHealth`, `EnemyHealth`, `CoreHealth`가 각 대상의 체력을 담당합니다.
- 플레이어 무기의 기존 `WeaponFireEmitter.Fired`에 `PlayerWeaponDamage`를 연결했습니다. 기존 LaserBeam과 같은 발사 위치/방향/거리로 판정하며, 벽 뒤의 적과 자기 자신은 맞히지 않습니다.
- MainScene 기준 플레이어/슬라임 HP 100, 플레이어 발당 데미지 25, 슬라임 데미지 10입니다. Inspector에서 변경할 수 있습니다.

## 슬라임 FSM
- `MoveToCore`: 코어로 점프 이동. 범위 안의 살아 있는 플레이어를 발견하면 추적합니다.
- `ChasePlayer`: 추적 범위를 벗어나거나 플레이어가 죽으면 코어로 돌아갑니다.
- `AttackPlayer`: 플레이어 또는 코어에 공격 준비 시간 이후 한 번 데미지를 적용합니다. 공격 거리/장애물/사망을 다시 확인합니다. 애니메이션 이벤트가 없어도 시간으로 복귀합니다.
- `Dead`: 공격/이동/충돌을 중단하고 일정 시간 뒤 제거합니다. 강제 전환으로도 살아 있는 상태로 돌아갈 수 없습니다.
- `EnemyState`와 `EnemyStateMachine`은 일반 C# 객체입니다. GameObject에 붙이는 컴포넌트가 아닙니다.
- 애니메이션이 있으면 bool 파라미터 `MOVE`, `CHASE`, `ATTACK`, `DEAD`를 사용합니다. 없어도 FSM은 작동합니다.
- 애니메이션 이벤트가 필요하면 Animator 오브젝트에 `AnimationEndTrriger`를 붙이고 `AnimationEndTrigger`를 호출하면 됩니다.
- MainScene의 `Core`는 HP 300의 구형 임시 코어입니다. 실제 코어 모델로 교체할 때 `CoreHealth`와 Collider를 유지하고 SlimeEnemy의 core 참조를 연결합니다.

## 플레이어 사망 IK
- 이동, 조준, 발사, 레이저 표시 및 ProceduralLegController를 중단합니다.
- `PlayerDeathIK`가 0.7초 동안 네 다리 IK 가중치를 0으로 줄이면서 관절을 접습니다.
- Rigidbody의 회전 제한을 풀고 넘어지는 힘을 적용합니다. 완료 후 RigBuilder와 Animator를 꺼서 서 있는 기본 포즈로 되돌아가지 않게 합니다.
- 기존 Died Canvas를 표시합니다.
- 이것은 기존 IK 리그를 이용한 사망 표현입니다. 개별 다리 Rigidbody/Joint를 추가하는 전신 래그돌은 아닙니다.

## 확인
Unity 메뉴 `SUH > Validate MainScene Combat`은 저장된 MainScene의 별도 미리보기 씬에서 참조, FSM, HP 경계값, 사망 1회, 이동 정지, IK 해제를 검사합니다. 현재 편집 중인 씬은 변경하지 않습니다.
결과는 `.Validation~/result.txt`에 기록됩니다. 개발용 산출물은 Git에서 제외됩니다.

검증 완료: 런타임/에디터 C# 컴파일 및 Unity 미리보기 씬 검사.
남은 수동 확인: MainScene Play Mode에서 사격, 슬라임 추적/공격, 실제 다리 접힘과 몸체 쓰러짐의 시각적 품질.
