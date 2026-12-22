# ADR-001. ExpansionDomainModel

## Status

Accepted

## References

- Spec: `Docs/Specs/ExpansionSpec.md`
- 요구사항: FR-001~007, FR-009, EC-001~005, EC-008, NFR-001, NFR-002
- 기존 ADR: `Docs/ADR/HexMap/002-HexMapDomainModel.md`, `Docs/ADR/HexMap/003-DomainEventNotification.md`, `Docs/ADR/Economy/001-EconomyDomainModel.md`

## Context

인구가 기준에 닿았는지 판정하고, 닿았을 때만 타일을 획득시키는 규칙을 맡을 곳이 필요하다.

- 판정에는 지도의 보유 타일 수와 경제의 인구가 모두 필요하다. 두 상태는 `HexWorld`와 `NationEconomy`가 따로 소유한다.
- Economy ADR-001은 경제가 지도의 소유 여부만 조회하고 상태를 바꾸지 않는다고 정했다.
- `HexWorld.TryClaim`은 인구를 모르며, 호출되면 확장 가능 타일을 획득시킨다(HexMap ADR-002).
- 지금은 `MapBootstrap`이 클릭을 받아 `TryClaim`을 바로 부른다(임시 연결).
- 조건은 인구가 늘 때와 영토가 넓어질 때 모두 바뀐다. 지도 강조와 HUD가 이 변화를 알아야 한다.
- 이후 자동 확장 작업이 같은 판정과 실행을 쓴다.

## Alternatives

| 대안 | 장점 | 단점 |
| --- | --- | --- |
| A. `NationEconomy`에 추가 | 타입이 늘지 않는다. 인구를 바로 읽는다 | 경제가 지도 상태를 바꾸게 되어 Economy ADR-001과 충돌한다. 자원·시설이 붙을 타입에 규칙이 더 쌓인다 |
| B. 두 집합체를 참조하는 별도 도메인 타입 | `HexWorld`와 `NationEconomy`를 고치지 않는다. 규칙 전체를 EditMode에서 테스트할 수 있다. 자동 확장이 그대로 쓴다 | 타입이 2개(규칙, 수치) 늘어난다 |
| C. `MapBootstrap`이 인구를 확인하고 `TryClaim`을 호출 | 코드가 가장 적다 | 게임 규칙이 Game 계층으로 새어 나가 NFR-001에 어긋난다. 자동 확장에서 판정이 반복된다 |

## Decision

B를 쓴다.

- 확장 규칙 타입이 지도와 경제를 참조한다. 기준 인구 계산, 조건 판정, 확장 실행을 맡고, 자기 상태는 두지 않는다.
- 조건을 채웠을 때만 `HexWorld.TryClaim`을 부른다. 확장 가능 타일인지는 지금처럼 `HexWorld`가 판정한다.
- 기준 인구와 조건은 저장해 두지 않고 조회할 때마다 현재 인구와 보유 타일 수로 계산한다.
- 인구나 영토가 바뀌면 C# 이벤트 하나로 알린다(HexMap ADR-003). 구독자는 값을 다시 조회한다. 생성할 때는 알리지 않는다.
- 계수와 지수는 별도 설정 타입이 담고 만들 때 검증한다. 잘못된 값은 예외로 거부하고, 조건 미달이나 확장할 수 없는 타일은 결과값으로 알린다. HexMap ADR-002의 오류 처리와 같다.

## Rationale

- 두 집합체를 함께 보는 규칙을 어느 한쪽에 넣지 않아 기존 의존 방향이 유지된다.
- 계산값을 저장하지 않으므로 이벤트를 받는 순서가 달라도 구독자가 옛 조건을 보지 않는다.

## Consequences

- 기대 효과: 확장 규칙을 화면 없이 테스트로 증명할 수 있다. 지도와 경제 코드가 바뀌지 않는다.
- 감수할 점: 인구가 바뀔 때마다 알림이 온다. 강조가 그대로인 경우도 있으므로 뷰는 바뀐 타일만 갱신한다.
- 영향: `MapBootstrap`의 임시 획득이 사라지고, `HexMapView`는 강조할 타일을 이 타입에 조회한다. `HexWorld.TryClaim`을 확장 규칙 밖에서 직접 부르면 조건을 건너뛰므로 플레이 코드에서는 쓰지 않는다.
- 향후: 자동 확장은 이 타입의 조건 판정과 실행을 쓴다. 기획 데이터 연동은 설정 타입의 공급원만 바꾼다. 농장으로 인구가 매 프레임 늘면 알림 빈도를 다시 확인한다.
