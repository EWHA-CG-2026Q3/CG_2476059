# 12/11 기말 장면 보완 결과

작업 장면: `Assets/Final/Scenes/Final_WindPavilion.unity`

## 평가 항목 보완

- 풍향판: Y 회전 부모 `Mid_WindVane` → 바람 세기에 따라 Z축으로 약하게 기울어지는 `Final_VanePitchPivot` → Beam/Tail/Pointer. 두 단계의 변환을 각 자식이 상속한다. 고정 받침대는 움직이지 않는다.
- 기록침: 기존 `Matrix4x4.Translate * Matrix4x4.Rotate`를 유지한다. 풍향판과 다른 움직임이며 공통 바람 세기에 반응한다.
- 수집구: panels 8/16/12일 때 삼각형 64/128/96개. 정점·UV·법선·접선 개수가 일치하고 Inspector Material이 유지됨을 재확인했다. Base/Normal/AO 세 Map 연결 유지.
- ProBuilder 보관함: 원래의 ProBuilderMesh 40정점·10면을 보존한다. 새 작업등과 황동 장식은 보조 소품이며 별도 평가 항목으로 세지 않는다.
- 조명: Blinn+림 / 단계 명암의 서로 다른 계산 유지. 실제 추가 광원 방향과 거리 감쇠 계산을 더했고 금속 Normal Map의 과한 요철을 줄였다. 두 Shader 오류 없음.
- 곡면: 곡선 Sweep 계산 유지. 수집구와 유도관을 조금 높이고 유도관의 제어점 높이를 바꾸어 기록통 뒤 가림을 줄였다.
- 카메라: 기존 cubic Bézier를 유지하되 경로를 뒤로 물려 시작·중간·끝에서 수집구가 잘리지 않도록 했다. 기본 확인 시간 30초와 이동 시간 55초 유지. 동작 검사에서만 임시로 시간을 단축했고 저장값은 변경하지 않았다.
- 심화: 실제 데칼, ColorAdjustments/Vignette, 별도 VFX Graph 유지. VFX의 큰 조각을 줄이고 바람 곡선은 위쪽으로 정리했다. LineRenderer 바람 선은 VFX Graph 요구의 근거로 세지 않는다.
- 이름표: 교수 배포 FinalLabel.cs 원문 보존. 시작 구도에서 12개를 좌우에 분산했다. Play 중 L 키로 표시/숨김. 투어 감상 구간에는 이름표를 끄는 것을 권장한다.

## 검증

- 연속 Play 검사 298회 샘플: 풍향 -18.19~66.57도, 세기 0.315~0.687, 기록침 local Y 0.090~0.434, 카메라 최대 변위 2.954.
- Console Error/Warning 0/0. Missing Script 0, Invalid Material 0. VFX 생존 입자 10개, culled=False.
- 별도로 시작·중간·끝 Game View를 렌더링해 구도와 가림을 확인했다.
- Final 외 기존 Assets/Packages/ProjectSettings 파일 711개를 작업 전 SHA256과 비교하여 변경 없음.
- 기존 과제와 Mid 원본, 공용 URP 설정, Recordings, 기존 제출 영상/PDF는 변경하지 않았다. Git stage/commit/push 없음.

## 이번 작업의 파일

기존 파일 수정:

- `Scenes/Final_WindPavilion.unity`
- `Scripts/Final_VaneMotion.cs`
- `Shaders/Final_BlinnRim.shader`, `Shaders/Final_FacetedToon.shader`
- `VFX/Final_WindDust.vfx`
- `Rendering/Final_ColorGrade.asset`
- `Materials/Mat_Final_WindVane.mat`, `Mat_Final_WindRecordDrum.mat`, `Mat_Final_FlowRibbon.mat`
- `Documentation/Final_Readme.md`, `Final_RequirementsAndFeedback.md`, `Final_PlayVerification.txt`

새 파일 (모두 Assets/Final 아래, Unity가 생성한 .meta 포함):

- `Editor/Final_SubmissionPolish.cs`
- `Materials/Mat_Final_BrassDetail.mat`, `Mat_Final_LampBody.mat`, `Mat_Final_LampGlow.mat`, `Mat_Final_WarmPaper.mat`
- `Documentation/Final_GameView_Polished_20261211.png`, `Final_GameView_Labels_20261211.png`
- 이 보완 결과 문서

## 아직 별도로 할 제출 작업

최종 약 2분 영상(앞 30초 이름표), 공식 발표자료 6쪽 작성, GitHub 업로드, 공식 양식 보고서는 별도 작업이다. 이번 작업은 장면과 검증 자료의 보완이며 제출 완료를 뜻하지 않는다.
