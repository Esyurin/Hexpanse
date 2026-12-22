# DesignData Spec

## Status

Approved

사용자가 결정을 맡겨 에이전트의 추천안으로 확정했다. 결정과 이유는 노션 「HEX-5 결정 기록」에 있다.

## References

- 노션 작업 보드 HEX-5 「기획 데이터 서버 연동 (Network)」: https://app.notion.com/p/43df21fbd9ae81f3b18deb1f3b92a4e3
- 노션 「서버·데이터 설계서」(확정) — 기획 데이터 스키마, API, 연동 흐름: https://app.notion.com/p/43df21fbd9ae81cbb95ee1775b798660
- 노션 「경제·성장 밸런스 설계서」(확정) — 수치의 원본: https://app.notion.com/p/43df21fbd9ae8178b3e4ce5372c4dc03
- 서버 저장소: https://github.com/Esyurin/hexpanse-server
- `Docs/Specs/HexMapSpec.md` (Approved) — 시작 반지름과 자원 등장 규칙의 검증(EC-011)
- `Docs/Specs/HexMapViewSpec.md` (Approved) — 씬의 기본 기획 데이터(FR-018)
- `Docs/Specs/EconomySpec.md` (Approved) — 경제 수치(FR-005)
- `Docs/Specs/ExpansionSpec.md` (Approved) — 확장 기준 인구 수치(FR-002)
- `Docs/Specs/PlayerDataSpec.md` (Approved) — 불러오기 실패 화면(FR-003, FR-004)
- `Docs/ADR/PlayerData/001-LoadInGameScene.md`, `Docs/ADR/Auth/004-ErrorResponseContract.md` (Accepted)

## 1. Overview

게임의 밸런스 수치를 서버에서 받아 쓴다. 빌드를 다시 올리지 않고 수치를 바꿀 수 있고, 게임잼 필수 요구사항인 기획 데이터 서버 연동을 채운다.

## 2. Goals

- 지도, 경제, 확장 수치의 원본을 서버 한곳에 둔다.
- 자원 개발과 시설 작업이 쓸 수치를 서버에서 미리 제공한다.
- 수치를 받지 못하거나 잘못됐을 때 다른 수치로 몰래 진행하지 않는다.

## 3. Scope

### In Scope

- 서버: 기획 테이블 4개(`constants`, `facilities`, `resource_levels`, `resource_spawns`)와 확정 수치, `GET /tables` 연결
- 게임을 시작할 때 기획 데이터를 받아 지도, 경제, 확장 수치로 쓰기
- 받지 못하거나 쓸 수 없을 때의 안내와 다시 시도
- 새 계정의 시작 반지름을 기획 데이터와 맞추기

### Out of Scope

- `resource_levels`를 게임에서 쓰기 — HEX-6
- `facilities`를 게임에서 쓰기 — HEX-7
- 오프라인 상한 시간과 효율을 게임에서 쓰기 — HEX-16
- 마일스톤 타일 수를 게임에서 쓰기 — HEX-12
- 플레이 중 수치 갱신, 기기에 저장해 두는 캐시 — 만들지 않는다
- 기획 데이터를 고치는 관리 화면 — 만들지 않는다. Supabase에서 고친다

## 4. Functional Requirements

| ID | 요구사항 | 우선순위 |
| --- | --- | --- |
| FR-001 | `GET /tables`는 네 테이블의 모든 줄과 `version`을 한 번에 돌려준다. 로그인하지 않아도 받을 수 있다. | Must |
| FR-002 | 테이블의 수치는 5.2와 같다. | Must |
| FR-003 | 게임을 시작할 때마다 유저 데이터보다 먼저 기획 데이터를 받아, 지도(시작 반지름, 자원 등장 규칙), 경제(클릭당 인구, 인구당 수입), 확장(기준 인구 계수, 지수)에 쓴다. | Must |
| FR-004 | 일시 오류로 받지 못하면 약 90초 동안 자동으로 재시도한다. 그래도 실패하거나 다른 오류면 안내와 "다시 시도", "로그아웃" 버튼을 보여 준다. | Must |
| FR-005 | 받은 데이터를 쓸 수 없으면(5.3) 자동으로 재시도하지 않고 바로 안내와 FR-004의 버튼을 보여 준다. | Must |
| FR-006 | 받지 못했거나 쓸 수 없을 때 클라이언트에 있는 수치로 대신 시작하지 않는다. | Must |
| FR-007 | 안내 문구는 저장 데이터의 실패와 구분한다. | Must |
| FR-008 | 에디터에서 로그인을 생략하면 씬의 개발용 수치로 시작하고 서버에 요청하지 않는다. | Must |
| FR-009 | 새 계정의 초기 데이터는 기획 데이터의 시작 반지름을 쓴다. | Must |
| FR-010 | 서버는 `/tables`를 처리하다 데이터베이스 오류가 나면 `/player`와 같은 상태 코드와 형식으로 응답한다. | Must |

## 5. Behavior Rules

### 5.1 시작 흐름

```mermaid
flowchart TD
    A[로그인 또는 자동 로그인 성공] --> T[기획 데이터 받기]
    T -->|성공| P[유저 데이터 불러오기]
    P -->|성공| G[복원하고 게임 시작]
    T -->|받지 못함| E[안내, 다시 시도·로그아웃 버튼]
    T -->|쓸 수 없음| E
    P -->|실패| E
    E -->|다시 시도| T
    E -->|로그아웃| L[로그인 화면]
```

- "다시 시도"는 어느 단계에서 실패했든 기획 데이터부터 다시 받는다.
- 자동 재시도 시간은 기획 데이터와 유저 데이터에 따로 적용한다.
- 받는 동안 지도 조작과 수입 계산은 시작되지 않는다.

### 5.2 기획 데이터

`constants`:

| `key` | `value` | 의미 | 쓰는 작업 |
| --- | --- | --- | --- |
| `start_radius` | 4 | 시작 반지름 | HEX-5 |
| `population_per_click` | 1 | 클릭당 인구 | HEX-5 |
| `income_per_population` | 0.02 | 인구 1의 초당 돈 수입 | HEX-5 |
| `expansion_population_base` | 20 | 확장 기준 인구 계수 | HEX-5 |
| `expansion_population_exponent` | 1.9 | 확장 기준 인구 지수 | HEX-5 |
| `offline_max_hours` | 8 | 오프라인 수익 상한 시간 | HEX-16 |
| `offline_efficiency` | 1 | 오프라인 수익 효율 | HEX-16 |
| `milestone_tiles_1` / `_2` / `_3` | 25 / 50 / 100 | 축하 연출을 보여 줄 타일 수 | HEX-12 |

`resource_spawns`:

| `min_ring` | `max_ring` | `tier` | `chance` | `guaranteed` |
| --- | --- | --- | --- | --- |
| 1 | 1 | 1 | 0.15 | 1 |
| 2 | 3 | 1 | 0.15 | 0 |
| 3 | 3 | 2 | 0.10 | 0 |
| 4 | null | 1 | 0.14 | 0 |
| 4 | null | 2 | 0.10 | 0 |
| 4 | null | 3 | 0.05 | 0 |

`max_ring`이 null이면 상한이 없다.

`resource_levels`(`cost` / `income`):

| `tier` | `level` 1 | `level` 2 | `level` 3 |
| --- | --- | --- | --- |
| 1 | 80 / 1 | 320 / 3 | 1280 / 9 |
| 2 | 320 / 4 | 1280 / 12 | 5120 / 36 |
| 3 | 1200 / 15 | 4800 / 45 | 19200 / 135 |

`facilities`:

| `id` | `base_cost` | `cost_rate` | `effect_value` | `adj_value` |
| --- | --- | --- | --- | --- |
| `farm` | 100 | 1.5 | 1 (초당 인구) | 0.25 (인접 농장 1개당 자기 효과에 더하는 비율) |
| `temple` | 200 | 1.5 | 1 (클릭당 인구) | 2 (수도에 인접하면 효과에 곱하는 배수) |
| `market` | 400 | 1.5 | 0.25 (돈 수입에 더하는 비율) | 0.05 (인접한 개발된 자원 1개당 효과에 더하는 값) |
| `mine` | 600 | 1.5 | 0.5 (이웃 자원 수입에 더하는 비율) | 0 (쓰지 않음) |

- 시설 수치는 `facilities`에만 둔다. `constants`에 같은 값을 두지 않는다.
- 클라이언트는 자기가 쓰지 않는 키와 테이블을 무시한다.

### 5.3 쓸 수 없는 데이터

- 읽을 수 없는 형식이거나 HEX-5가 쓰는 테이블, 필드, `constants` 키가 없음
- `resource_spawns`가 비어 있음
- `start_radius`가 정수가 아님
- HexMap, Economy, Expansion의 수치 검증이 거부함
- (HEX-6에서 `resource_levels`의 조건을 더한다. `ResourceDevelopmentSpec.md` 5.4)

## 6. Edge Cases

| ID | 상황 | 기대 동작 |
| --- | --- | --- |
| EC-001 | 플레이 중에 서버의 수치가 바뀜 | 진행 중인 게임에는 적용하지 않는다. 다음에 게임을 시작할 때 적용된다 |
| EC-002 | `start_radius`가 커진 뒤 기존 계정이 접속함 | 저장된 반지름이 더 작으면 새 시작 반지름까지 지도를 넓힌다. 소유 타일은 그대로다(HexMap EC-008) |
| EC-003 | `resource_spawns`가 바뀐 뒤 기존 계정이 접속함 | 같은 시드라도 자원 위치가 달라질 수 있다. 막지 않는다. 심사가 시작된 뒤에는 이 표를 바꾸지 않는 운영 규칙으로 피한다 |
| EC-004 | 기획 데이터는 받았지만 유저 데이터를 받지 못함 | PlayerData의 안내가 나온다. "다시 시도"는 기획 데이터부터 다시 받는다 |
| EC-005 | 받는 동안 씬을 떠남 | 응답을 버린다 |
| EC-006 | 새 계정을 만들 때 `start_radius`가 없거나 1 이상의 정수가 아님 | 초기 데이터를 저장하지 않고 500 `database_error`로 응답한다 |

## 7. Dependencies

- hexpanse-server와 Supabase: 테이블을 만든 뒤에 서버를 배포해야 한다. 순서가 바뀌면 `/tables`가 500이 된다. `main`에 push하면 바로 배포된다. 새 클라이언트는 배포된 `/tables`를 확인한 뒤에 공개한다.
- Auth: 공통 통신과 시작할 때의 재시도를 쓴다. 규칙은 바꾸지 않는다.
- PlayerData: 불러오기 화면과 버튼을 함께 쓴다. 불러오기 앞에 단계가 하나 늘어난다.
- HexMap, Economy, Expansion: 수치 검증과 규칙을 그대로 쓴다.
- HUD 폰트: 새 문구에 필요한 글자를 더해야 한다.
- HEX-6, HEX-7, HEX-12, HEX-16: 서버가 주는 나머지 수치를 쓴다.

## 8. Non-Functional Requirements

| ID | 요구사항 | 검증 기준 |
| --- | --- | --- |
| NFR-001 | 읽기, 검증, 재시도 규칙은 실제 서버 없이 검증할 수 있다. | EditMode 테스트와 서버 테스트가 네트워크 없이 통과한다 |
| NFR-002 | Web 빌드에서 동작한다. | Web 빌드에서 `/tables`를 받아 게임이 시작된다 |

## 9. Acceptance Criteria

| ID | 관련 요구사항 | 완료 조건 |
| --- | --- | --- |
| AC-001 | FR-001, FR-002 | 토큰 없이 배포된 `GET /tables`를 요청하면 200이고, 네 테이블의 줄과 값이 5.2와 같다 |
| AC-002 | FR-003 | 서버의 시작 반지름, 등장 규칙, 클릭당 인구, 인구당 수입, 확장 계수와 지수를 바꾸면 다음에 시작한 게임이 각각 바뀐 값을 따른다. 요청 순서는 `/tables`, `/player`다 |
| AC-003 | FR-004 | 서버가 503을 주면 약 90초 뒤 안내와 두 버튼이 나온다. 돌아온 뒤 "다시 시도"를 누르면 게임이 시작되고, "로그아웃"을 누르면 로그인 화면이 나온다. 500이면 재시도 없이 바로 안내된다 |
| AC-004 | FR-005, FR-006 | 5.3의 데이터는 각각 재시도 없이 안내되고 게임이 시작되지 않는다. `/player` 요청은 0회다 |
| AC-005 | FR-007 | 기획 데이터의 실패 안내에 저장 데이터라는 말이 없고, 저장 데이터의 실패 안내는 그대로다 |
| AC-006 | FR-008 | 로그인을 생략하면 씬의 수치로 시작하고 요청이 0회다 |
| AC-007 | FR-009, EC-006 | 시작 반지름이 5면 새 계정의 `map.radius`가 5다. 저장된 계정은 바뀌지 않는다. 값이 없거나 잘못되면 500이고 저장되지 않는다 |
| AC-008 | FR-010 | 데이터베이스의 일시 오류는 503 `database_unavailable`, 나머지는 500 `database_error`로 응답한다 |
| AC-009 | EC-002 | 반지름 4로 저장한 계정이 시작 반지름 5에서 시작하면 지도 반지름이 5고 소유 타일이 같다 |

## 10. Open Questions

없음
