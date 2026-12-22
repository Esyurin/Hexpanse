# 에셋 스토어 패키지

저장소가 공개라 에셋 스토어 패키지는 커밋하지 않는다(`.gitignore`). 저장소를 새로 받으면 Package Manager의 My Assets에서 아래 버전을 import한다.

| 패키지 | 버전 | 위치 |
| --- | --- | --- |
| [Feel](https://assetstore.unity.com/packages/slug/183370) | 5.9.1 | `Assets/Feel/` |
| [Odin Inspector and Serializer](https://assetstore.unity.com/packages/slug/89041) | 4.1.0.1 | `Assets/Plugins/Sirenix/` |
| [Low Poly Icon Pack](https://assetstore.unity.com/packages/slug/183824) | 3.2 | `Assets/polyperfect/` |
| [UI-KIT Fantasy-Nordic GUI](https://assetstore.unity.com/packages/slug/304113) | 1.04 | `Assets/UI-KIT Fantasy-Nordic GUI/` |

- 위치를 옮기지 않는다. `.gitignore`가 이 경로를 기준으로 제외한다.
- 패키지를 추가·업데이트·제거하면 이 표와 `.gitignore`를 함께 고친다.
- `Assets/_Project/`의 에셋이 패키지를 참조하면, 패키지를 import하기 전에는 그 참조가 깨져 보인다.
