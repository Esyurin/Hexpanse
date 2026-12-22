# ADR-002. WorldSpaceLabels

## Status

Accepted

## References

- Spec: `Docs/Specs/ResourceDevelopmentSpec.md`
- 요구사항: FR-010, FR-011, AC-011, AC-012, NFR-002
- 기존 ADR: `Docs/ADR/Economy/003-HudFramework.md`, `Docs/ADR/HexMapView/001-TileRendering.md`, `Docs/ADR/HexMapView/002-HexLayoutAndPicking.md`, `Docs/ADR/HexMapView/003-CameraRig.md`

## Context

소유한 자원 타일 위에 이름, 단계, 비용을 텍스트로 보여야 한다. HEX-11에서 아이콘으로 바뀔 임시 표시다.

- 80타일이면 자원 타일은 20개 남짓이다.
- 카메라는 이동과 줌만 하고 각도가 고정이다.
- 클릭 판정은 광선과 평면의 계산이고, 포인터가 UI 위인지는 `EventSystem`이 판정한다. 캔버스가 아닌 오브젝트는 클릭을 막지 않는다.

## Alternatives

| 대안 | 장점 | 단점 |
| --- | --- | --- |
| A. 타일 위에 3D TextMeshPro 오브젝트 | 카메라가 움직여도 따라다니는 코드가 없다. 클릭을 막지 않는다. 기존 폰트를 쓴다 | 줌 아웃하면 글자가 작아진다 |
| B. 화면 캔버스에 텍스트를 두고 매 프레임 타일 위치로 이동 | 글자 크기가 일정하다 | 매 프레임 좌표 변환이 필요하다. 줌 아웃하면 글자끼리 겹친다. 입력 차단을 텍스트마다 꺼야 한다 |
| C. 선택한 타일의 정보를 보여 주는 HUD 패널 | 지도가 깨끗하다 | 타일을 고르는 조작이 없다. 어느 타일을 개발할 수 있는지 한눈에 보이지 않는다 |

## Decision

A를 쓴다. 표시는 타일 뷰와 별도의 뷰가 만들고 관리한다. 소유한 자원 타일에만 만든다. 각도가 고정이므로 만들 때 한 번 카메라와 같은 각도로 눕힌다.

## Rationale

- 임시 표시라 코드가 가장 적은 방법이 맞다.
- 별도 뷰라서 HEX-11이 타일 뷰를 고치지 않고 통째로 바꿀 수 있다.

## Consequences

- 기대 효과: 카메라와 입력 코드를 바꾸지 않는다.
- 감수할 점: 최대로 줌 아웃하면 읽기 어려울 수 있다. 개발 가능 여부는 글자색으로도 구별된다.
- 향후: 카메라에 회전이 생기면 각도를 다시 맞춰야 한다. HEX-11에서 이 뷰를 바꾸면 이 ADR을 대체한다.
