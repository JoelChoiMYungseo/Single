# Cart Downhill 아트 소스

`CartDownhill.blend`에서 협곡, 원경, 폭포, 호버보드 정비소, 입장 표지, 트랙 표식과 각 게이트를 개별 오브젝트로 열 수 있다. `build_cart.py`의 모델 좌표 단위는 Unity의 m이며 높이와 내리막 진행축을 명시적으로 Blender 좌표로 변환한다. 스크립트는 FBX, 저녁 하늘, 편집용 .blend를 함께 생성한다.

```powershell
& 'C:/Program Files/Blender Foundation/Blender 4.3/blender.exe' --background --python-exit-code 1 --python 'Tools/CartDownhill/build_cart.py'
```

Unity 6000.1.9f1의 Cart 전용 검증 프로젝트에서 `Assets/Scenes/CartPort.unity`를 연 뒤 **Tools > Cart Port > Apply Canyon Art to Cart Scene**을 실행한다. 적용하면 `Assets/Port/CartDownhill/CartDownhillScenery.prefab`을 다시 만들고 Cart 씬을 저장한다. 배포용 빌드와 별개로 작동하며 메뉴에서 이 씬만 대상으로 삼는다.

### 빌더 연결 위치

`Assets/Editor/CartPortBuilder.cs`의 `PortMapArt.DressCourse(content, "Cart");` 한 줄을 `CartDownhillArt.Apply(content);`로 교체했다. 호출은 기존 보드·게이트·튜토리얼 생성 이후, `AttachLuau` 이전이다. 이 연결은 Cart 전용 복사본에서 검증한 뒤 Cart 전용 빌더에 반영했다. 빌더 재실행 시 아트 프리팹도 다시 생성된다. 기존 Cart 씬에 아트만 갱신할 때는 위 Apply 메뉴를 사용한다.

### 배치 기준

- 보드 지급점 `(0, 8.7, 6)` 주변은 실내 중앙을 전체가 통하도록 비워 두었다. 지지대는 레일 밖에 둔다.
- 골드 팔각형 01, 청록 직선형 02, 코랄 지붕형 03. 표지 위치는 각 판정 중심의 X/Z 좌표 `(-1.4, 20)`, `(1.4, 40)`, `(-1.4, 60)`에 맞춘다.
- 조형 메시에는 콜라이더가 없다. 접촉면은 기존 입장 패드, 트랙, 양측 가드월과 피니시 패드의 BoxCollider에 의존한다. 색과 명암은 정점에 저장하고 씬에서는 SDK UberShader를 사용한다.
- 보드 모형은 SDK 에디터 프리뷰로 표시된다. Quest에서는 SDK가 보드 지급 오브젝트를 배치한다.

### 검증 재실행

프로젝트 루트인 GorillaTagPort에서 아래 스크립트를 실행한다. Unity 6000.1.9f1을 사용하며 기본 검증 위치는 사용자 로컬 Temp의 CartDownhill-ArtVerify다. 검증 프로세스의 TMP/TEMP는 그 아래 CartTemp로 지정하며 SDK ZIP 출력은 Exports/CartOutput-시각으로 지정한다.

```powershell
& 'Tools/CartDownhill/verify_cart.ps1'
```

`CartArtVerify.cs`는 검증 복사본의 Assets/Editor에 복사해 실행하는 검사 소스다. 빌더 연결과 SDK 출력 폴더 변경도 검증 복사본에 적용한다. 저장된 원본 비교 캡처는 `Exports/Cart-Downhill-art-local/media/before-*.png`에 있다. 원본 씬에 아트가 반영된 이후 재실행하면 before 캡처도 반영된 씬에서 생성된다.

게이트 번호와 정비소·FINISH의 고정 글자는 Blender 메시로 만든다. 입장 안내와 `CartStatus`는 기존 TextMesh를 사용한다. 아트 재생성 후 Apply 메뉴로 프리팹을 다시 생성한다.


`check_package.py`는 검증 프로젝트의 BundleInspect에 설치된 UnityPy 1.25.4로 두 번들을 다시 읽는다. `--verify-root`로 검증 프로젝트를 지정할 수 있으며 기본값은 verify_cart.ps1과 같다. 결과는 로컬 시험판의 package-validation.json에 저장한다.
