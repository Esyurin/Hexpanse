# ADR-002. NetworkLayerStructure

## Status

Accepted

## References

- Spec: `Docs/Specs/AuthSpec.md`
- 요구사항: FR-001, FR-002, FR-007~010, EC-002, EC-004, EC-005, EC-007, EC-008, NFR-001, NFR-002
- 관련 ADR: `Docs/ADR/Auth/001-LoginSceneSeparation.md`, `Docs/ADR/Auth/003-SessionStorage.md`

## Context

`Hexpanse.Network`는 아직 비어 있다. 이후 HEX-4와 HEX-5도 여기서 정한 통신 규칙을 쓴다.

- 동시에 401을 받아도 갱신은 한 번만 해야 하고, 로그아웃 뒤에 온 응답은 버려야 한다. 실제 서버로는 이런 상황을 재현하기 어렵다.
- 자동 재시도는 약 90초 동안 이어진다. 테스트가 실제로 그 시간을 기다릴 수는 없다.
- 비동기는 UniTask를 쓴다.
- 수업 프로젝트는 정적 클래스 `ServerApi`가 `UnityWebRequest`를 직접 부른다. 패턴은 참고하되 복사하지 않는다.

## Alternatives

| 대안 | 장점 | 단점 |
| --- | --- | --- |
| A. 전송을 바꿔 끼울 수 있는 일반 클래스 | 세션과 재시도 규칙을 서버와 실제 대기 없이 EditMode에서 테스트한다 | 전송 인터페이스와 조립 코드가 필요하다 |
| B. 정적 `ServerApi` | 코드가 가장 적고 어디서나 부를 수 있다 | 규칙을 테스트하려면 실제 서버가 필요하다. 정적 상태가 테스트와 Play 사이에 남는다 |

## Decision

A를 쓴다.

- 전송은 요청 하나를 보내고 상태 코드와 본문을 돌려준다. 연결 실패와 시간 초과도 예외 대신 결과로 알린다. 실제 구현만 `UnityWebRequest`를 쓴다.
- 인증 세션은 토큰을 소유하고 로그인, 가입, 갱신, 로그아웃과 인증이 필요한 요청을 맡는다. 토큰은 이 밖으로 내보내지 않는다.
- 진행 중인 갱신이 있으면 새로 보내지 않고 그 결과를 함께 기다린다.
- 세션이 바뀔 때마다 세대를 구분해, 이전 세대의 응답은 저장하거나 적용하지 않는다.
- 자동 재시도는 별도 규칙으로 두고 시작할 때만 쓴다. 시간과 대기는 밖에서 받는다.
- 인터페이스는 테스트에서 바꿔 끼우는 전송, 세션 저장소, 시간과 대기에만 둔다.

## Rationale

- 이 프로젝트의 메인 기술 목표인 테스트로 증명하는 설계와 맞는다.
- HEX-4와 HEX-5가 토큰 만료를 신경 쓰지 않고 요청만 보내면 된다.

## Consequences

- 기대 효과: 갱신과 재시도 규칙이 한곳에 모이고 빠르게 테스트된다.
- 감수할 점: 정적 클래스보다 타입이 늘어난다.
- 영향: `Hexpanse.Network`에 Newtonsoft를 쓰고, `Hexpanse.Tests.EditMode`에 `Hexpanse.Network`와 `UniTask` 참조를 추가한다. DTO는 IL2CPP stripping에서 지워지지 않게 보존한다.
- 향후: 서버 엔드포인트가 늘어도 전송과 인증 세션은 바꾸지 않는다.
