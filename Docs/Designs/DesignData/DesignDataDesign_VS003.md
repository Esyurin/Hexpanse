# DesignData Design — VS-003 새 계정도 서버의 시작 반지름으로 시작하기

Level 2

공유 구조는 개요 문서 `DesignDataDesign.md`를 따른다. 바꾸는 코드는 모두 hexpanse-server 저장소에 있다.

## 1. 기능 개요 및 요구사항

서버가 새 계정의 초기 데이터를 만들 때 기획 데이터의 시작 반지름을 쓴다.

- 요구사항: FR-009 / EC-006
- 완료 조건: AC-007
- 제외: 저장된 계정의 변경

## 2. 기존 코드 분석 및 변경 범위

확인된 사실:

- 초기 데이터는 행이 없거나 내용이 `{}`일 때만 만든다. 시작 반지름 4가 코드에 고정돼 있다.
- 데이터베이스 오류는 `execute_query`가 503이나 500으로 바꾼다.

| 파일 | 구분 |
| --- | --- |
| `src/core/database_errors.py` | 수정 |
| `src/core/design_tables.py` | 수정 |
| `src/core/player_data.py` | 수정 |
| `tests/test_player.py` | 수정 |

## 3. 전체 실행 흐름 및 설계 구조

1. **시작 반지름 읽기** — `constants`의 `start_radius` 한 줄만 읽고 검증한다.
2. **초기 데이터** — 읽은 값으로 만들어 저장한다.

설계 결정:

- 저장된 데이터가 있으면 기획 데이터를 읽지 않는다. 기존 계정의 불러오기에는 요청이 늘지 않는다.
- 값을 쓸 수 없으면 4로 대신하지 않고 500 `database_error`로 응답한다. 잘못된 지도가 저장되는 일을 막는다.

## 4. 단계별 구현 가이드

### 4.1 시작 반지름 읽기 (흐름 1)

```python
def internal_error() -> HTTPException: ...            # database_errors.py. execute_query에서 분리
def fetch_start_radius(client) -> int: ...            # design_tables.py
```

`internal_error`는 500 `database_error` 응답을 만든다. `execute_query`도 이것을 쓴다.

`fetch_start_radius`: 키가 `start_radius`인 줄을 읽는다. 줄이 없거나 값이 1 이상의 정수가 아니면 로그를 남기고 오류로 응답한다(`internal_error`). 아니면 정수로 바꿔 돌려준다.

### 4.2 초기 데이터 (흐름 2)

```python
def create_initial_data(start_radius: int) -> dict: ...  # 수정
def load_or_create_player_row(client, user_id: str) -> dict: ...  # 수정
```

고정된 상수를 없애고, 초기 데이터를 만들 때만 시작 반지름을 읽어 넘긴다(`fetch_start_radius`).

## 5. 검증 기준 및 테스트 시나리오

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 시작 반지름이 5(정수, 실수 표기). 계정이 ① 없음 ② `{}` | `GET /player` | `map.radius`가 정수 5다(AC-007) | `uv run pytest` |
| S-02 | 저장된 계정 | `GET /player` | 데이터가 그대로고 `constants`를 읽지 않는다 | `uv run pytest` |
| S-03 | `start_radius`가 ① 없음 ② 4.5 ③ 0 ④ null | 새 계정으로 `GET /player` | 500 `database_error`고 저장되지 않는다(EC-006) | `uv run pytest` |
| S-04 | 구현 완료 | 전체 서버 테스트 | 시드 발급과 오류 응답의 기존 테스트가 모두 통과한다 | `uv run pytest` |
