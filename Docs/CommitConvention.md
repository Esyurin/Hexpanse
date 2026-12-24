# 커밋 컨벤션

이 저장소는 [Conventional Commits 1.0.0](https://www.conventionalcommits.org/ko/v1.0.0/) 형식을 따른다. 표준 타입에 더해, Unity 에셋 폴더마다 대응하는 Unity 타입을 쓴다. 규칙은 commit-msg 훅([.husky/csx/commit-lint.csx](../.husky/csx/commit-lint.csx))이 커밋할 때 자동으로 검사한다.

## 메시지 형식

```
<type>[(scope)][!]: <description>

[body]

[footer]
```

- **type**: 아래 표의 타입 중 하나다. 대소문자를 구분하지 않지만 소문자로 쓴다.
- **scope** (선택): 변경 범위를 괄호 안에 쓴다. 예: `feat(animal)`, `art(forest)`
- **!** (선택): 하위 호환이 깨지는 변경이면 콜론 앞에 붙인다. 예: `refactor(save)!: ...`
- **description**: 한국어로 쓰고 「추가」, 「수정」, 「삭제」처럼 명사형으로 끝내며, 끝에 마침표를 찍지 않는다. 예: `탭 보너스 추가`
- **body** (선택): 헤더 다음에 빈 줄 하나를 두고 한국어로 쓴다. 무엇을 왜 바꿨는지 적는다.
- **footer** (선택): 하위 호환이 깨지는 변경은 `BREAKING CHANGE: <설명>`처럼 대문자로 쓴다.

커밋 메시지는 한국어로 작성한다. type, scope, `BREAKING CHANGE` 같은 토큰과 코드 식별자, 파일 경로, 에셋 이름은 원문 그대로 쓴다.

`Merge `, `Revert "`, `fixup! `, `squash! `, `amend! `로 시작하는 git 자동 생성 메시지는 검사하지 않는다.

## 표준 타입

| 타입 | 해당하는 변경 | 예시 |
|---|---|---|
| `feat` | 새 기능이나 게임플레이 동작 추가. 스크립트와 함께 프리팹·씬·데이터가 바뀌어도 기능 하나를 이루면 `feat`으로 묶는다 | `feat(zone): 구역 복원도 계산 추가` |
| `fix` | 버그 수정. 잘못된 동작, 예외, 잘못 연결된 참조 등 | `fix(offline): 오프라인 보상 중복 지급 수정` |
| `docs` | 문서만 변경. `Docs/`, README, `CLAUDE.md`, 코드 주석만 고친 경우 | `docs: 커밋 컨벤션 문서 추가` |
| `style` | 동작이 바뀌지 않는 코드 서식 변경. 들여쓰기, 공백, 줄바꿈, `dotnet format` 결과 | `style: 동물 스크립트에 dotnet format 적용` |
| `refactor` | 동작을 바꾸지 않는 코드 구조 변경. 이름 변경, 클래스 분리, 중복 제거 | `refactor(economy): 생기 계산을 서비스로 분리` |
| `perf` | 성능 개선이 목적인 코드 변경 | `perf(animal): 배회 경로 계산 결과 캐시` |
| `test` | 테스트 코드 추가·수정 | `test(economy): 생기 생산량 테스트 추가` |
| `build` | 빌드와 의존성 변경. `Packages/manifest.json`·`packages-lock.json`의 패키지 추가·제거·버전 변경, 에셋 스토어 패키지 목록(`Docs/AssetPackages.md`)과 그 `.gitignore` 항목 변경, 빌드 프로필 | `build: Low Poly Animated Animals 추가` |
| `ci` | CI 설정 변경. GitHub Actions 워크플로 등 | `ci: 빌드 워크플로 추가` |
| `chore` | 위 어디에도 속하지 않는 저장소 관리. `.gitignore`, `.gitattributes`, `.editorconfig`, `.husky/`, `dotnet-tools.json` 등 | `chore: Husky.Net 커밋 검사 추가` |
| `revert` | 이전 커밋 되돌리기. git이 만든 `Revert "..."` 메시지를 그대로 써도 된다 | `revert: 탭 보너스 제거` |

## Unity 타입

에셋만 바뀐 커밋은 바뀐 폴더에 대응하는 타입을 쓴다.

| 타입 | 폴더 | 해당하는 변경 | 예시 |
|---|---|---|---|
| `scene` | `Assets/_Project/00_Scenes` | 씬 추가·수정. 배치, 조명, 씬 설정 | `scene: 첫 구역 테스트 씬 추가` |
| `prefab` | `Assets/_Project/02_Prefabs` | 프리팹 추가·수정. 구성, 컴포넌트 값, 변형(variant) | `prefab(decor): 연못 프리팹 추가` |
| `art` | `Assets/_Project/03_Art` | 텍스처, 모델, 머티리얼, 셰이더 | `art(forest): 황폐한 땅 머티리얼 추가` |
| `anim` | `Assets/_Project/04_Animations` | 애니메이션 클립, 애니메이터 컨트롤러 | `anim(animal): 사슴 애니메이터 추가` |
| `vfx` | `Assets/_Project/05_VFX` | 파티클, VFX 그래프, 이펙트용 셰이더 | `vfx: 생기 수집 이펙트 추가` |
| `audio` | `Assets/_Project/06_Audio` | 음악, 효과음, 오디오 믹서 | `audio: 숲 환경음 추가` |
| `ui` | `Assets/_Project/07_UI` | UI 스프라이트, 폰트, UI 프리팹, UI Toolkit 문서 | `ui(hud): 생기 표시 추가` |
| `data` | `Assets/_Project/08_Data` | ScriptableObject, 데이터 테이블, 수치 조정 | `data(zone): 숲 해금 비용 조정` |
| `settings` | `Assets/_Project/09_Settings`, `ProjectSettings/` | 렌더 파이프라인 에셋, 품질·입력·태그·레이어 등 프로젝트 설정 | `settings: 모바일 URP 그림자 거리 조정` |

## 판단이 애매한 경우

- **에셋 스토어 패키지**: 가져온 위치(`Assets/<패키지명>/`)에 그대로 둔다. 저장소가 공개라 패키지 파일은 커밋하지 않는다. 추가·업데이트·제거하면 `.gitignore`와 [AssetPackages.md](AssetPackages.md)를 고치고 `build`를 쓴다.
- **에셋 스토어 에셋을 프로젝트 폴더로 복사해 고친 경우**: 원본은 두고 `_Project/03_Art` 등에 복사해 수정하면, 그 커밋은 바뀐 폴더의 타입(`art` 등)을 쓴다. 복사본도 공개 저장소에 올리면 재배포가 될 수 있으므로, 커밋하기 전에 라이선스를 확인한다.
- **직접 관리하는 외부 파일 (`Assets/_Project/ThirdParty`)**: 업데이트 경로가 없는 외부 파일(직접 받은 모델, 폰트 등)의 추가·변경은 `build`를 쓴다.
- **여러 폴더가 함께 바뀐 경우**: 서로 관련 없는 변경이면 커밋을 나눈다. 기능 하나를 이루는 변경이면 그 목적에 맞는 표준 타입(`feat`, `fix` 등) 하나로 묶는다.
- **스크립트 (`Assets/_Project/01_Scripts`)**: Unity 타입이 따로 없다. 변경 목적에 따라 `feat`, `fix`, `refactor`, `perf`, `style`, `test`를 쓴다.

## 훅 설치

클론한 뒤 한 번 실행한다.

```bash
dotnet tool restore
dotnet husky install
```

설치하면 커밋할 때 두 가지를 검사한다.

- **pre-commit**: 스테이징된 `Assets/_Project/01_Scripts/**/*.cs`에 `dotnet format --verify-no-changes`를 실행한다.
- **commit-msg**: 이 문서의 메시지 형식과 타입을 검사한다.
