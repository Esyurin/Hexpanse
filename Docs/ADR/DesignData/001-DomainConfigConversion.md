# ADR-001. DomainConfigConversion

## Status

Accepted

## References

- Spec: `Docs/Specs/DesignDataSpec.md`
- 요구사항: FR-003, FR-005, FR-006, FR-008, NFR-001
- 기존 ADR: `Docs/ADR/Auth/002-NetworkLayerStructure.md`

## Context

`/tables`의 JSON을 도메인이 쓰는 수치로 바꿔야 한다. 도메인에는 이미 `MapConfig`, `EconomyConfig`, `ExpansionConfig`가 있고 만들 때 스스로 검증한다. 지금은 `MapBootstrap`이 씬의 값으로 만든다. `Hexpanse.Network`는 도메인을 참조한다.

## Alternatives

| 대안 | 장점 | 단점 |
| --- | --- | --- |
| A. Network가 읽어서 도메인 설정으로 바꾼다 | 형식 오류와 수치 오류를 한곳에서 같은 실패로 다룬다. JSON 키가 Network 밖으로 나가지 않는다. EditMode로 전체를 검증한다 | Network가 도메인 설정의 생성 방법을 안다 |
| B. Network는 원본 표만 돌려주고 Game이 바꾼다 | Network가 단순하다 | 키 이름과 변환이 씬 코드로 나오고, 실패를 두 곳에서 다룬다 |
| C. 키로 값을 꺼내는 범용 저장소를 전역에 둔다 | 새 수치를 더하기 쉽다 | 키 오타와 누락이 쓰는 순간에야 드러난다. 어디서 쓰는지 추적하기 어렵다 |

## Decision

A를 쓴다. 변환에 성공하면 세 도메인 설정을 묶은 값 하나를 돌려주고, 하나라도 만들 수 없으면 전체를 쓸 수 없는 데이터로 본다. 로그인을 생략하면 씬의 개발용 수치로 같은 묶음을 만든다.

## Rationale

- 저장 데이터를 Network에서 바꾸는 기존 방식(`PlayerDataSerializer`)과 같다.
- 검증 규칙을 도메인에만 두고 다시 쓰지 않는다.

## Consequences

- 기대 효과: 게임을 시작하기 전에 잘못된 수치가 모두 드러난다.
- 감수할 점: 도메인 설정이 늘면 변환도 함께 고친다.
- 향후: HEX-6, HEX-7, HEX-16은 자기 도메인 설정을 묶음에 더한다. 지금은 쓰지 않는 표를 읽지 않는다.
