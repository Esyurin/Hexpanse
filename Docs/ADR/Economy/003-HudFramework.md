# ADR-003. HudFramework

## Status

Accepted

## References

- Spec: `Docs/Specs/EconomySpec.md`
- 요구사항: FR-006~008, EC-008, NFR-002, NFR-003
- 기존 ADR: `Docs/ADR/HexMap/003-DomainEventNotification.md`
- `Docs/Specs/HexMapViewSpec.md` EC-009 (UI 위 입력 무시)

## Context

프로젝트의 첫 UI다. 여기서 고른 UI 방식은 이후 로그인, 자원·시설 화면에도 이어질 가능성이 높다.

- `com.unity.ugui` 2.0.0이 설치돼 있고 TextMeshPro가 들어 있다. TMP 기본 리소스는 아직 가져오지 않았다.
- `MapPointerInput`은 uGUI의 `EventSystem`으로 포인터가 UI 위인지 판정한다. 현재 씬에는 `EventSystem`이 없다.
- TMP 기본 폰트에는 한글이 없다. Web 빌드는 OS 폰트에 기댈 수 없으므로 한글 폰트를 빌드에 넣어야 한다.
- 저장소가 공개라 재배포할 수 있는 폰트만 커밋할 수 있다.

## Alternatives

| 대안 | 장점 | 단점 |
| --- | --- | --- |
| A. uGUI + TextMeshPro | 기존 입력 판정과 바로 맞는다. 패키지를 추가하지 않는다 | TMP 기본 리소스와 한글 폰트 에셋을 준비해야 한다 |
| B. UI Toolkit | 화면이 많아지면 스타일을 한곳에서 관리하기 쉽다 | 기존 입력 판정과의 연결을 다시 확인해야 한다. 한글 폰트는 똑같이 필요하다 |

## Decision

A를 쓴다.

- HUD는 Canvas와 TextMeshPro 텍스트로 만들고, 도메인 이벤트와 조회로 표시만 한다.
- 표시 전용 텍스트는 포인터 판정 대상에서 뺀다(EC-008).
- 폰트는 Noto Sans KR(SIL OFL 1.1)을 `Assets/_Project/ThirdParty/`에 라이선스 파일과 함께 둔다. 폰트 에셋은 실제로 쓰는 글자만 담은 정적 아틀라스로 만든다.
- `Hexpanse.Game`에 `Unity.TextMeshPro` 어셈블리 참조를 추가한다.

## Rationale

- 이미 설치된 패키지와 입력 코드를 그대로 쓸 수 있어 잼 일정에서 위험이 가장 작다.
- 정적 아틀라스에는 원본 폰트 전체가 빌드에 들어가지 않아 Web 용량을 줄인다.

## Consequences

- 기대 효과: 이후 버튼이 있는 UI를 추가해도 지도 입력 차단이 기존 코드로 동작한다.
- 감수할 점: 새 글자를 쓰는 작업마다 폰트 에셋을 다시 만들어야 한다. 빠진 글자는 네모로 보인다.
- 영향: TMP 기본 리소스가 `Assets/TextMesh Pro/`에 추가되고 커밋 대상이 된다.
- 향후: 닉네임처럼 글자를 미리 알 수 없는 텍스트가 생기면 글자 범위를 넓히거나 동적 폰트 에셋을 검토한다.
