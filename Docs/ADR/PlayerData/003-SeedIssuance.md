# ADR-003. SeedIssuance

## Status

Accepted

## References

- Spec: `Docs/Specs/PlayerDataSpec.md`
- 요구사항: FR-001, FR-012, EC-001
- 기존 ADR: `Docs/ADR/Auth/004-ErrorResponseContract.md`
- 서버 저장소: https://github.com/Esyurin/hexpanse-server

## Context

저장 데이터가 없는 계정이 처음 요청하면 서버가 시드를 발급한다. 두 요청이 동시에 와도 시드는 하나여야 한다.

- `player_data`의 기본 키는 `user_id`라 한 계정에 한 줄만 있다.
- `data`의 기본값은 `{}`이고, 내용이 `{}`인 줄도 저장 데이터가 없는 것으로 본다.

## Alternatives

| 대안 | 장점 | 단점 |
| --- | --- | --- |
| A. 없을 때만 넣고 다시 읽기 | 지금의 Supabase 클라이언트만으로 된다. 데이터베이스에 배포할 것이 없다 | 첫 접속 때만 데이터베이스 요청이 늘어난다 |
| B. 데이터베이스 함수로 한 번에 처리 | 요청이 한 번이다 | SQL을 따로 배포하고 서버 코드와 버전을 맞춰야 한다 |

## Decision

A를 쓴다.

- 데이터가 없으면 "이미 있으면 무시"로 초기 데이터를 넣는다. 내용이 `{}`이면 "아직 `{}`일 때만" 초기 데이터로 바꾼다.
- 그 뒤 저장된 값을 다시 읽어 돌려준다. 자신이 만든 값을 바로 돌려주지 않는다.
- 이미 데이터가 있으면 한 번만 읽는다.

## Rationale

- 어느 요청의 값이 저장되든 두 응답이 같은 값을 돌려준다.

## Consequences

- 기대 효과: 접속이 겹쳐도 계정의 지도가 바뀌지 않는다.
- 감수할 점: 첫 접속이 조금 느리다.
- 영향: `GET /player`가 데이터를 쓸 수 있다. 데이터베이스의 일시 오류는 503으로 응답한다.
