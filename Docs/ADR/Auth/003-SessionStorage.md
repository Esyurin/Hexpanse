# ADR-003. SessionStorage

## Status

Accepted

## References

- Spec: `Docs/Specs/AuthSpec.md`
- 요구사항: FR-007, FR-008, FR-010, FR-011, EC-006, EC-011, NFR-001
- 관련 ADR: `Docs/ADR/Auth/002-NetworkLayerStructure.md`

## Context

다시 접속했을 때 자동 로그인하려면 refresh token을 기기에 남겨야 한다.

- 배포 환경은 itch.io의 Web 빌드다. 브라우저 설정에 따라 저장이 막힐 수 있다.
- Unity Web의 `PlayerPrefs`는 브라우저의 IndexedDB에 저장되고, 저장 위치가 페이지 주소에 묶이는 것으로 알려져 있다. itch.io에서 새 빌드를 올리면 값이 사라질 수 있지만 직접 확인하지는 않았다.
- Spec EC-011은 새 빌드를 올린 뒤의 자동 로그인을 보장하지 않는다.

## Alternatives

| 대안 | 장점 | 단점 |
| --- | --- | --- |
| A. `PlayerPrefs` | 에디터와 Web에서 같은 코드로 동작한다. 추가 구현이 없다 | 새 빌드를 올리면 세션이 사라질 수 있다 |
| B. JavaScript 플러그인으로 `localStorage` 사용 | 같은 출처라면 새 빌드 뒤에도 남을 가능성이 높다 | 플러그인과 에디터용 구현이 따로 필요하다. 브라우저가 막았을 때의 처리도 직접 만들어야 한다 |

## Decision

A를 쓴다.

- refresh token과 마지막에 로그인한 이메일만 저장한다. access token은 메모리에만 두고, 비밀번호는 어디에도 저장하지 않는다.
- 로그인과 갱신에 성공할 때마다 새 값으로 바꾸고 바로 저장을 요청한다. 로그아웃하거나 갱신이 거부되면 refresh token만 지운다. 이메일은 다음 로그인에서 채우려고 남긴다.
- 저장에 실패해도 메모리의 세션으로 계속 진행한다. 비어 있거나 읽을 수 없는 값은 세션이 없는 것으로 본다.

## Rationale

- Spec이 보장하는 범위에서 가장 단순하고, 에디터에서도 같은 경로를 확인할 수 있다.

## Consequences

- 기대 효과: 플랫폼별 코드가 없다.
- 감수할 점: refresh token과 이메일이 암호화되지 않은 채 브라우저에 남는다. 새 빌드 뒤에는 다시 로그인해야 할 수 있다.
- 영향: 저장소는 ADR-002의 인터페이스 뒤에 두어 테스트에서는 메모리 구현을 쓴다.
- 향후: 새 빌드 뒤에도 세션을 유지해야 하면 저장소 구현만 B로 바꾼다.
