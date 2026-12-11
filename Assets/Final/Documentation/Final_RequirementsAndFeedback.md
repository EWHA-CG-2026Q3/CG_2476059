# 바람의 문장 — 기말 구현 점검 및 코멘트 반영

기준 자료: CG_기말안내.pptx 2–17쪽. 원본 중간 장면은 보존하고 Assets/Final/Scenes/Final_WindPavilion.unity에서 확장한다.
이 문서는 제작 중 점검표이며, 실제 검증 전 항목을 완료로 주장하지 않는다. 최종 보고서는 사이버캠퍼스 공식 양식으로 별도 작성한다.

## 평가 항목과 구현 근거

| 항목 | 대상 | 파일 / 설명 | 상태 |
|---|---|---|---|
| 중간 반복문 메시 | 12각 기록통 | 기존 자체 제작 sin/cos 둘레·캡 메시 보존 | Final 사본 검사 통과 |
| 중간 변환 | 풍향판 | Y 회전 Pivot → Final_VanePitchPivot의 약한 Z 기울임 → Beam/Tail/Pointer. 두 단계의 변환을 자식이 상속 | 12/11 계층 구조 검사 통과 |
| 중간 추가 변환 | 기록침 | Final_NeedleMotion.cs / Final_WindMechanism.cs: Matrix4x4.Translate * Rotate, 이동과 회전 결합 | 1차 편집·Play 검사 통과 |
| 기말 코드 메시 | 다각형 바람 수집구 | Final_CodeCollector.cs: 중공 원뿔대, 면별 정점 분할, 반복문 UV, 12면 기본 삼각형 96개, Inspector panels, Normal/Tangent 재계산 | 1차 편집·Play 검사 통과 |
| 기말 ProBuilder 메시 | 관측 보관함 | Native ProBuilder Cube에서 윗면 내부로 Extrude 및 상단 정점 이동. 실제 ProBuilderMesh 보존 | 1차 편집·Play 검사 통과 |
| 조명 1 | 수집구·풍향판 | Final_BlinnRim.shader: half vector 정반사 + 시선에 따른 rim | 1차 편집·Play 검사 통과 |
| 조명 2 | 기록통 | Final_FacetedToon.shader: N·L을 단계화하는 명암 + 윤곽 보정 | 1차 편집·Play 검사 통과 |
| 곡선 카메라 | 메인 카메라 | Final_CameraTour.cs: 3차 Bézier, 30초 확인 구간 뒤 투어, C 고정/투어, R 재시작 | 1차 편집·Play 검사 통과 |
| 별도 곡면 메시 | 곡면 유도관 | Final_CurveSurface.cs: Bézier 중심선의 접선 프레임에 반원 단면을 sweep. 수업 bilinear patch와 다른 계산 | 1차 편집·Play 검사 통과 |
| 심화 데칼 | 관측 잉크 자국 | Final 전용 DecalProjector·Material·RendererFeature (S25 Graph 설정 활용) | 1차 편집·Play 검사 통과 |
| 심화 후처리 | 장면 색감 | ColorAdjustments + 약한 Vignette. Bloom으로 대체하지 않음 | 1차 편집·Play 검사 통과 |
| 심화 VFX | 흐르는 먼지 | S27 기반 방향성 생성 영역·속도 속성 블록으로 구성 변경, 풍향에 따라 local simulation 회전 | 1차 편집·Play 검사 통과 |

기말 핵심 오브젝트는 기존 3개 + 코드 수집구 + ProBuilder 보관함 = 5개. 곡면 유도관은 별도로 센다. 기존 바람 장미판과 두루마리 거치대는 보조 소품이다.

## 중간 코멘트와 반영 판단

| 코멘트 | 반영 | 이유 |
|---|---|---|
| C-561, C-193: 바람 자체를 파티클·곡선으로 표현 | 방향성 먼지 VFX와 바람 리본 | 장치가 왜 움직이는지 공간에서 읽을 수 있음 |
| C-644, C-698: 일정한 움직임, 속도·폭 변화 필요 | Perlin noise와 저주파 세기 변화, 잔잔함/돌풍 혼합 | 과도한 물리 엔진 없이 반복성을 줄임 |
| C-698, C-219: 리본·풍향판·기록침을 같은 바람 값에 연결 | Final_WindField가 방향과 세기를 한 곳에서 생성 | 풍향 각도를 세기로 오해하지 않게 서로 다른 물리량을 공유 모델로 전달 |
| C-793, C-100: 주변에서도 바람이 느껴지도록 | 작업대 뒤 작은 리본, 주변의 흐르는 먼지 | 핵심 장치를 가리지 않고 여백 보완 |
| C-219: 실제 관측 기록 누적 | 시간별 세기를 직선 길이로 저장, 24개 제한 후 순환 | 긴 선=센 바람, 짧은 선=약한 바람. 필수 심화 요건과 별개 기능 |
| C-219: 날씨별 분위기 | 잔잔한 바람과 돌풍 단계에 따라 조명·색감 점진 변화 | 현재 실제 비·기상 데이터·유체 시뮬레이션은 구현하지 않음 |

## 재사용 및 출처

- Pavilion/기존 작업대: 기존 프로젝트의 배경 모델과 재질을 재사용. 본인 제작 평가 요소로 세지 않음. 기존 ThirdParty 경로를 유지.
- 기록통·풍향판·기록침·바람 장미판·두루마리: 본인의 Mid 프로젝트에서 이어 사용.
- 코드 메시: 수업의 반복문 Mesh/UV 개념 참고. 중공 다각 수집구의 면 구성과 UV 분할을 새로 작성.
- 곡면: 곡선·곡면 수업 개념 참고. 나뭇잎/캐노피의 bilinear 계산을 복제하지 않고 곡선 단면 sweep 사용.
- Shader: S19/S20의 조명 개념 참고. Blinn+Rim과 단계화한 Lambert 계산을 별도 구현. 수업 Shader에서 이름/색만 변경한 것으로 제시하지 않음.
- VFX: Assets/S27/S27_Dust.vfx 기반. 무작위 위쪽 속도 블록을 제거하고 방향성 velocity 속성 블록 추가, 발생 영역을 얇은 유입 면으로 변경. Final_WindField와 방향 연결.
- 데칼: S25 배포 Shader Graph를 복사하여 설정 기반 데칼에 사용. 해당 Graph를 자체 조명 Shader라고 주장하지 않음. 현재 데칼은 배포 Graph의 얼룩 형태를 설정으로 활용한다. 별도 방향 표식 이미지는 준비 파일이며 현재 데칼 입력으로 사용하지 않는다.
- 이름표: 교수 배포 Assets/S30_Final/FinalLabel.cs를 원문 그대로 Final/Scripts/FinalLabel.cs에 복사. 본인 제작으로 세지 않음.
- AI: OpenAI Codex를 요구사항 정리, C#·Shader·제작 도구 작성 보조와 오류 점검에 사용. 최종 보고서 5. 출처에 실제 사용 범위를 기재.

## 제출 전 남은 확인

- 공식 이름표 항목과 보고서 점검표 문구 통일. L키 표시 전환.
- 영상 약 2분, 첫 30초 이름표 확인 구간. 투어 중 충돌·가림·후면 텍스트 확인.
- 실제 shader 계산과 보고서 핵심 코드 일치 여부, 수업 대비 변경 근거 첨부.
- 12/13 23:59 장면·발표자료·영상·GitHub, 12/15 의무 갤러리워크, 12/16 코멘트, 12/20 공식 보고서 PDF.
- 공식 발표·보고서 양식은 별도로 내려받은 후 맞춘다. 아직 최종 제출물은 생성하지 않음.

## 1차 검증 결과

Final_EditVerification.txt: panels 8/16/12 변경에 따른 삼각형 64/128/96, UV·법선·접선 수 일치, Inspector Material 유지, 두 Shader 오류 없음, 3종 Texture Map 연결 확인. Native ProBuilder 40정점·10면.

Final_PlayVerification.txt: 287회 샘플, 풍향 -19.15~66.57도, 세기 0.315~0.687, 기록침 Y 0.090~0.433, 카메라 이동 2.549 단위. Missing Script·Invalid Material·Console Error/Warning 0. 바람 VFX 136개 생존·culled=False. 이는 1차 동작 검사이며 최종 영상 전체 촬영 검증과 제출 자료 완성을 의미하지 않는다.

수업 코드 및 기존 프로젝트 파일 692개를 작업 전 SHA256과 비교해 모두 일치함을 확인했다. Git stage/commit/push는 수행하지 않았다.

## 12/11 마감 전 보완

- 풍향판은 기존 Y축 회전을 유지하고, 그 아래 기울임 Pivot을 추가했다. 바람 세기에 따른 최대 3도 이내 기울임을 적용해 `Mid_WindVane → Final_VanePitchPivot → 방향판/지시부` 두 단계 변환을 명확하게 했다. 기록침의 이동·회전 행렬 결합은 유지했다.
- 곡면 유도관과 수집구를 조금 올리고 카메라의 끝 위치를 뒤로 물렸다. 시작·중간·끝 Game View를 확인해 수집구가 화면 가장자리에서 잘리던 문제를 보완했다.
- 황동색 세부 장식과 작은 관측 작업등을 추가했다. 이 소품은 추가 평가 오브젝트로 세지 않는다. 조명 Shader 두 개는 실제 추가 광원의 위치와 거리 감쇠를 계산하며, 서로 다른 Blinn+림 / 단계 명암 계산을 유지한다.
- 큰 VFX 조각을 줄이고 곡선 바람 선을 장치 위쪽으로 정리했다. LineRenderer 바람 선은 VFX Graph 평가 요소와 구분한다. VFX 평가는 별도의 Final_WindDust.vfx의 변경된 블록 구성을 근거로 한다.
- 이름표 12개는 시작 구도에서 양쪽에 분산했다. 교수 배포 FinalLabel.cs 원문과 L 키 토글은 변경하지 않았다. 감상 구간에서는 L 키로 끈다.
- Final 밖의 기존 Assets/Packages/ProjectSettings 파일 711개를 SHA256으로 비교해 모두 보존했음을 확인했다. Git 작업 및 공식 발표자료·영상 갱신은 이번 장면 보완에 포함하지 않았다.
