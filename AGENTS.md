# Hexpanse

## 코드 구조

- 스크립트는 `Assets/_Project/01_Scripts/` 아래 어셈블리에 둔다.

| 어셈블리 | 폴더 | 내용 |
|---|---|---|
| `Hexpanse.Domain` | `Domain/` | 육각 좌표, 맵, 경제 규칙. `noEngineReferences: true`라 `UnityEngine`을 쓸 수 없다. |
| `Hexpanse.Network` | `Network/` | 서버 API, 재시도, 서버 시각 |
| `Hexpanse.Game` | `Game/` | 뷰, MonoBehaviour, 씬 구성 |
| `Hexpanse.Tests.EditMode` | `Tests/EditMode/` | Domain 테스트 |

- 게임 규칙은 Domain에 두고 EditMode 테스트로 검증한다. 뷰는 도메인 이벤트를 구독해 화면만 갱신한다.
- 비용, 기준 인구 같은 수치는 코드에 고정하지 않고 서버 기획 데이터(`GET /tables`)로 받는다.
- 서버는 별도 저장소 `Esyurin/hexpanse-server`(FastAPI + Supabase)이고, https://hexpanse-server.onrender.com 에 배포돼 있다. 로컬 서버는 `http://127.0.0.1:8000`이다. 엔드포인트나 응답 JSON 키를 바꾸면 양쪽을 함께 고친다.

## 코드 리뷰

- 코드를 리뷰하기 전에 [Docs/UnityAICodeReviewGuidelines.md](Docs/UnityAICodeReviewGuidelines.md)를 읽고, 그 지침의 우선순위, 심각도 기준, 출력 형식을 따른다.
- 리뷰는 한국어로 작성한다. 코드, 식별자, 파일 경로, 심각도 표기(`P0`~`P3`)는 원문 그대로 쓴다.
