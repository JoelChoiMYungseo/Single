# mod.io 등록 문구 및 미디어

기존 비공개 맵 10개의 Summary, Description, 대표 이미지를 업데이트했다. 소개는 활성 버전 1.2.0 기준이다. 모든 맵은 솔로 CUSTOM 모드로 플레이한다. Tower는 시작 발판을 밟고, 나머지는 입구의 초록색 바닥 화살표를 따라 시작하거나 재도전한다. 클리어하면 맵에 표시된 다음 라운드 판을 친다.

| 맵 | 한 줄 요약 | 상세 설명의 핵심 | 대표 이미지 |
| --- | --- | --- | --- |
| Tower Climb | Climb three towers with increasingly narrow steps. | 20·24·28단을 오르고 각 정상의 초록색 판으로 이동한다. 낙하하면 코스의 시작점으로 돌아간다. | [Tower](Covers/Tower-key-art.jpg) |
| Cart Downhill | Ride a hoverboard through three timed gates. | 보드를 타고 체크포인트 1·2·3을 순서대로 통과한다. 제한 시간은 90·65·45초다. | [Cart](Covers/Cart-key-art.jpg) |
| Magnetic Run | Pull and push through magnetic gates. | 금속을 향해 손을 당기면 끌려가고 앞으로 밀면 밀려난다. 매 라운드 1·2·3개의 서로 다른 게이트를 쓴다. | [Magnetic](Covers/Magnetic-key-art.jpg) |
| Survivor Arena | Dodge a swarm while your attacks aim themselves. | 접촉을 피하며 가까운 적에게 자동 공격을 가한다. 4·6·8마리를 처치한다. | [Survivor](Covers/Survivor-key-art.jpg) |
| Samurai Bamboo | Cut five bamboo stalks with your right-hand katana and race to the exit across three solo trials. | 오른손 검으로 대나무 5개를 베고 초록색 출구로 간다. 이후 라운드는 더 빠른 휘두르기를 요구한다. | [Samurai](Samurai-Bamboo-1.3.0-test/media/01-logo.png) |
| Echo Escape | Reveal cover with a pulse and dodge the hunter. | 천천히 움직이고, 오른손을 휘둘러 엄폐물을 드러낸다. 빠른 움직임과 펄스는 추적자를 끌어들인다. | [Echo](Covers/Echo-key-art.jpg) |
| Hose Cleaner | Sweep your hand to spray five dirty plates clean. | 오염판에 오른손을 겨누고 휘둘러 분사한다. 손을 멈추면 물이 차고, 다섯 판을 닦으면 출구로 간다. | [Hose Cleaner](Covers/HoseCleaner-key-art.jpg) |
| Plunger Launch | Flick, latch, and pull to launch down the course. | 주황색 고정점에 손을 튕겨 흡착한 뒤 당겨 발사한다. 라운드마다 서로 다른 고정점 2·3·4개를 쓴다. | [Plunger](Covers/Plunger-key-art.jpg) |
| Squishy Squad | Stretch a tiny ally and toss it into battle. | 오른손으로 아군을 건드려 들고 왼손으로 볼을 당긴 뒤 초록색 전장에 던진다. | [Squishy](Covers/Squishy-key-art.jpg) |
| Fighting Training | Counter the dummy and block with both hands. | 더미가 빨갛게 변할 때 카운터를 넣고 두 손을 앞으로 들어 방어한다. | [Fighting](Covers/Fighting-key-art.jpg) |

사무라이 갤러리 3장은 개발 중인 1.3.0-test의 Unity 에디터 캡처다. 입구, 웨이브 전투, 강화 선택 순서로 배치했고 상세 설명에 개발 중인 빌드라고 표기했다. [사무라이 테스트 빌드의 소개와 갤러리](Samurai-Bamboo-1.3.0-test/MODIO.md)

## 레퍼런스와 이미지 제작

- CRATES!의 소개는 피해야 할 대상과 행동을 첫 문장에 제시한다. 각 맵의 Summary도 가장 먼저 할 동작과 목표를 짧게 보여준다. [CRATES!](https://mod.io/g/gorilla-tag/m/crates)
- CrystalDepths는 거대한 수정으로 장소를 기억하게 한다. 대표 이미지에 맵마다 탑, 호버보드, 자력 게이트처럼 다른 실루엣을 배치했다. [CrystalDepths](https://mod.io/g/gorilla-tag/m/crystaldepths)
- Stranger Gorilla Tag는 분위기와 탈출 목표를 함께 설명한다. Echo도 엄폐물을 드러내면 추적자에게 단서를 준다는 규칙을 앞에 배치했다. [Stranger Gorilla Tag](https://mod.io/g/gorilla-tag/m/stranger-things)

ImageGen 내장 도구로 각 맵의 핵심 행동 한 가지를 보여주는 오리지널 저폴리곤 일러스트를 생성했다. 16:9 가로형, 작은 썸네일에서도 읽히는 실루엣, 글자·UI·워터마크·공식 로고 없는 구성을 공통 지시했다. 결과는 1600×900 JPEG로 저장했다. 사무라이는 테스트 패키지의 별도 대표 이미지를 사용했다.

### 맵별 생성 프롬프트의 장면

- Tower — Ancient stone spiral climbing towers and a long-armed cartoon climber reaching upward over a misty ravine, warm sandstone
- Cart — A cartoon ape banks a futuristic hoverboard down a rocky mountain raceway under a golden checkpoint arch, dust and cyan board light
- Magnetic — First person long cartoon forearms pushing and pulling at red and cyan magnet gates in an industrial test chamber, clear near/far silhouettes
- Survivor — One agile original cartoon ape circling four small horned red monsters in a forest arena, amber boundary lanterns, clear action
- Echo — First-person cartoon hand sends a ring of light through a violet crystal cave, a lurking shadow hunter far away and a crystal as cover
- HoseCleaner — First-person cartoon hand sweeps a stream of water across round dirty plates in a turquoise industrial wash bay, half clean surface, sparkling droplets
- Plunger — First-person long cartoon arm snaps a rubber plunger tether onto a vivid orange anchor in an industrial tunnel, kinetic perspective
- Squishy — A small soft pastel bunny-like creature with round stretchy cheeks being tossed into a green battle zone of a candy-colored arena, adorable expressive features
- Fighting — A cartoon gorilla trainee makes a punch toward a spring-mounted boxing dummy with red windup glow in a dark arena, other fist raised defensively

