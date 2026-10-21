# SUH 전투 구현

## 스토리 학습 퀴즈

MainScene에서 도입 대사 → 충전·방전 퀴즈 → 1웨이브 → 정전용량 퀴즈 → 2웨이브 → 전압·전하량 퀴즈 → 3웨이브 → 결과·복습 대사 순서로 진행합니다.

- 퀴즈에서는 기존 하단 대화창에 질문을 표시하고 화면 중앙에 답변 버튼 **세 개만** 나타납니다. 마우스로 클릭해 답합니다.
- 오답이면 같은 대화창에 힌트가 나오고 고른 오답 버튼만 비활성화됩니다. 남은 버튼으로 재도전합니다. 첫 정답은 10점, 힌트 후 정답은 5점이며 중복 클릭으로 점수가 늘지 않습니다.
- 정답 후 버튼은 사라지고 해설이 나옵니다. 대화창 클릭 또는 Space/Enter로 다음 대사나 전투로 넘어갑니다. Skip은 일반 대사만 건너뛰며, 미응답 퀴즈나 정답 해설을 건너뛰지 못합니다.
- 대사와 퀴즈 중에는 전투·에너지 소비가 멈춥니다. 웨이브 마지막 처치로 업그레이드 창이 열리면 업그레이드를 먼저 고른 뒤 정비 대사를 표시합니다.
- 1웨이브 후 퀴즈를 완료하면 최대 에너지 +30 및 완충, 2웨이브 후에는 완충을 받습니다. 세 웨이브를 마치면 학습 점수, 첫 시도 정답 수, 힌트를 본 문제 수, 실제 진행 시간을 보여 주고 핵심 개념을 복습합니다. 마지막 대화창을 누르면 로비로 돌아갑니다.
- 약 5분을 목표로 한 3웨이브 구성입니다. 강제 시간제한은 없으며 실제 소요 시간은 읽기·전투 속도에 따라 달라집니다.
- `_GameModule/SO/Story/LearningOpening.asset`, `LearningCapacity.asset`, `LearningVoltage.asset`의 `lines`에서 대사·문제·보기 세 개·정답 인덱스(0~2)·힌트·해설을 편집합니다. 기존 `MainIntroduction.asset`은 보존했습니다.
- MainScene의 `Story Canvas/Quiz Choices/Answer 1~3`에서 버튼 배치와 스타일을 편집합니다. `Game Flow/GameIntroduction`의 `Lesson Chapters`에는 웨이브 사이에 보여 줄 두 정비 이야기가 연결되어 있습니다.
- `SUH > Apply Story Learning Quizzes`는 연결과 버튼 기본 배치를 재적용합니다. 기존 학습 대사 에셋 내용은 덮어쓰지 않습니다. 예전 `Apply Gameplay Progression Setup`을 재실행했다면 이 메뉴도 다시 실행하세요.
- `SUH > Validate Story Quizzes (Play Mode)`로 클릭·힌트·중복 점수·일시정지·보상·세 웨이브·결과·재시작·로비 복귀를 검증합니다. 결과는 `.Validation~/quiz-test-result.txt`에 기록합니다.

적용 씬: `Assets/09.Scenes/MainScene.unity`.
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
- 현재 SlimeMonster 컨트롤러는 정수 `State`(Walk=0, Attack=1, Hit=2, Dead=3)를 사용합니다. 기존 bool 파라미터 컨트롤러도 FSM에서 지원합니다.
- Attack 클립은 반복하지 않으며, 시작 프레임의 `PlayAttack` 애니메이션 이벤트를 제거했습니다. 이 이벤트를 다시 추가하면 재생을 계속 처음으로 되돌립니다. 공격 중 피격 애니메이션은 공격을 덮어쓰지 않습니다.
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

## 포탈 웨이브
- MainScene의 `Wave Manager`에서 `Enemy Prefab` / `Portal Prefab`에 원하는 프리팹을 넣습니다. 기본값은 `Assets/02.Prefabs/SlimeEnemy.prefab`과 기존 `PortalVFX.prefab`입니다.
- `Portal Points`에 포탈 위치 Transform을 추가하면 순서대로 번갈아 소환합니다. 기본 `Portal Point 1`은 Door 앞, 포탈의 실제 효과 중심이 월드 Z=170이 되도록 배치했습니다.
- `Enemy Spawn Offset`은 포탈 프리팹 로컬 좌표 기준입니다. 현재 PortalVFX는 효과 중심이 원점과 달라 `(35.73, 3.04, 0)`을 사용합니다. 프리팹을 교체할 때 새 포탈 중심에 맞추세요. Wave Manager 선택 시 청록색 기즈모가 소환 위치입니다. 포탈의 장식용 Collider는 실행 시 끕니다.
- 기본값: 첫 웨이브 5마리, 웨이브마다 2마리 증가, 포탈 준비 1초, 소환 간격 1초, 전멸 후 대기 3초. 모두 Inspector에서 변경할 수 있습니다.
- **다음 웨이브 조건은 모든 소환 완료 + 해당 적 전부 처치**입니다. 남은 적은 살아 있는 적과 아직 소환되지 않은 적의 합계입니다. 사망 즉시 감소하며 시체가 사라질 때까지 기다리지 않습니다. 단순 비활성화/삭제는 처치로 계산하지 않습니다.
- `Round Infomation`의 `WaveHUD`가 기존 `Wave Frame/Text (TMP)`와 `Enemy Frame/Text (TMP)`를 갱신합니다. 플레이어나 코어가 사망하면 추가 소환을 중단합니다.
- 원래 씬의 `SlimeEnemy`는 설정 참고용으로 비활성화해 보존했습니다. 실제 소환되는 적을 수정하려면 `SlimeEnemy.prefab`을 수정하세요. 씬 적을 다시 활성화하면 1웨이브 추가 적으로 집계됩니다.
- `SUH > Apply Wave Scene Setup`으로 기본 연결을 다시 적용할 수 있습니다. 기존 프리팹과 웨이브 수치/포탈 위치는 유지합니다.
- `SUH > Validate Waves (Play Mode)`는 저장된 MainScene에서 실제 Animator 프레임 진행, 연속 피격 중 Attack 유지, 포탈 소환 좌표, 소환 대기 수 집계, 마지막 적 조건, 중복 사망 방지, 다음 웨이브/HUD, 게임 오버 시 소환 중지를 검사합니다. 검사 종료 후 이전 편집 씬을 복원합니다. 먼저 편집 중인 씬을 저장하세요. 결과: `.Validation~/waves-test-result.txt`.

## 스토리 · 성장 · HUD
- `_GameModule/SO/Story/MainIntroduction.asset`에서 대사, 화자, 카메라 대상(Turret/Core/Portal), 글자 출력 속도를 편집합니다. MainScene 진입 시 스토리를 표시하고, Space/Enter 또는 대화창 클릭으로 진행합니다. Skip으로 종료해도 웨이브가 시작됩니다.
- `_GameModule/SO/UpgradeCatalog.asset`은 선택지 목록입니다. `SO/Upgrades`의 21개 업그레이드는 이름, 설명, 효과 종류, 수치와 단위를 개별 편집할 수 있습니다. 첫 획득은 기본 효과의 100%, 같은 SO의 두 번째 이후 획득은 매번 기본 효과의 50%를 더합니다.
- 적 처치 경험치 기본값은 20, 첫 레벨 필요 경험치는 60이며 다음 레벨마다 30씩 증가합니다. 넘친 경험치는 이월하고 여러 레벨이 오르면 선택창을 순서대로 표시합니다. 서로 다른 선택지 4개 중 클릭 또는 숫자 1~4로 선택합니다.
- Selection 카드의 기존 `Title Text`와 `Desc Text`를 사용하며 런타임에는 텍스트 내용만 교체합니다. 폰트, 색상, 앵커는 씬에서 편집합니다.
- Selection/Story의 Upper Visual과 Down Visual은 Canvas 직속으로 화면 위/아래에 고정합니다. Context의 `LaneScroll`이 오른쪽에서 왼쪽으로 이동하며, 열릴 때 0.35초 주기 2회 후 8초 주기로 반복합니다. Time Scale이 0이어도 연출은 계속됩니다. 마스크가 뒤집히지 않도록 Upper Visual을 180도 회전시키지 않습니다.
- `HealthBar Slider`는 플레이어 체력, `Target HealthBar Slider`는 마지막으로 공격한 적의 체력을 나타냅니다. 적이 죽거나 타겟이 없으면 0입니다. `Level Slider`는 현재 레벨 경험치입니다.
- Died Canvas의 돌아가기는 MainScene을 새로 시작하고, 로비로 돌아가기는 TitleScene으로 이동합니다. 씬 전환 전에 일시정지를 해제합니다.
- 포탈 출구에 살아 있는 캐릭터가 있으면 소환을 잠시 미루며, Enemy 레이어끼리의 물리 충돌을 무시해 서로 밀려 위로 튀는 현상을 막습니다.
- `SUH > Apply Gameplay Progression Setup`으로 기본 연결을 적용할 수 있습니다. `SUH > Validate Gameplay Progression (Play Mode)`는 저장된 MainScene에서 도입부, 경험치/선택, 효과 중첩, HUD, 포탈과 씬 이동을 검사합니다. 결과는 `.Validation~/gameplay-test-result.txt`에 기록됩니다.

- 충전에 성공한 뒤 기본 5초 동안 다시 충전할 수 없습니다. 코어 근처 안내에 남은 시간이 표시되고, 스토리/선택창 일시정지 중에는 시간이 흐르지 않습니다. 가득 찼거나 거리가 멀어 충전에 실패한 경우 쿨타임이 시작/갱신되지 않습니다.
- `SO/Upgrades/RechargeCooldown.asset`의 **급속 충전 회로**는 첫 획득 시 충전 쿨타임을 1초, 중복 획득 시 0.5초씩 줄입니다(5 → 4 → 3.5 → 3초, 최소 1초). 진행 중인 쿨타임에도 감소가 즉시 반영됩니다. 기본값은 LaserEnergy의 Recharge Cooldown, 감소량은 SO의 Mutiply에서 조정합니다.
