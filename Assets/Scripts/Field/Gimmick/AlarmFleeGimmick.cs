using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '알리고 달아나기' (사슴·토끼·산양·비버): 파티를 알아채거나 겁내는 몬스터를 보면 무리째 위험한 쪽을 봄. 스스로 알아챈 동물이 발을 구르거나 꼬리로 쳐서 알림(알리는 시간이 0이면 건너뜀). 그다음 다 같이 달아남. 숨는 곳이 있는 종은 거기로 가서 숨고, 둘레에 사람이 없어지면 나옴. 사람이 숨는 곳에 더 가까이 있거나 숨는 곳이 없으면 그냥 멀리 달아나고, 46m 벌어지면 멈춤. 둘레에 주문이 떨어져도 놀라는 종이 있음</summary>
    public sealed partial class AlarmFleeGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum AlarmStep
        {
            /// <summary>알리기</summary>
            Alarm,

            /// <summary>달아나기 (숨는 곳이 있으면 그 입구로)</summary>
            Run,

            /// <summary>들어가기 (굴·물속·절벽으로)</summary>
            GoIn,

            /// <summary>숨어 있기</summary>
            Hide,

            /// <summary>나오기</summary>
            ComeOut,
        }

        /// <summary>위험한 쪽으로 도는 속도 (도/초)</summary>
        const float TurnSpeed = 540f;

        /// <summary>숨는 곳 입구에 다 온 것으로 칠 거리 (m)</summary>
        const float ArriveDistance = 0.8f;

        /// <summary>알리는 시간 (초). 0이면 안 알리고 바로 달아남 (산양)</summary>
        [SerializeField, Min(0f)] float _alarmSeconds = 0.8f;

        /// <summary>숨는 곳의 종류 (없으면 달아나기만 함: 사슴)</summary>
        [SerializeField] HideoutKind _hideoutKind;

        /// <summary>이 안에 주문이 떨어지면 놀람 (m). 0이면 주문에 안 놀람</summary>
        [SerializeField, Min(0f)] float _frightDistance;

        /// <summary>굴·물속·절벽으로 드나드는 속도 (m/s, 상태 이상 배율 전)</summary>
        [SerializeField, Min(0.1f)] float _slipSpeed = 4f;

        /// <summary>숨는 곳 둘레(알아채는 거리 안)에 사람도 겁내는 몬스터도 없어지고 이만큼 지나면 나옴 (초)</summary>
        [SerializeField, Min(0f)] float _hideSeconds = 10f;

        /// <summary>지금 단계</summary>
        AlarmStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>숨으러 갈 곳 (숨지 않는 종이거나 없으면 null)</summary>
        HideoutView _hideout;

        /// <summary>숨는 곳의 입구 (길찾기 바닥 위)</summary>
        Vector3 _mouth;

        /// <summary>이 동물이 숨을 자리</summary>
        Vector3 _spot;

        /// <summary>드나들면서 다음에 닿을 곳의 번호 (-1 입구, 지나는 곳 차례, 그다음 번호가 숨을 자리)</summary>
        int _leg;

        /// <summary>싸우지 않음 (전투 상황과 노리는 적에 안 셈)</summary>
        public override bool Fights => false;

        #region Bind - 주문에 놀라는 종이면 주문이 떨어지는지 듣기 시작
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            Unlisten();
            base.Bind(body, field);
            if (_frightDistance > 0f) field.SpellLanded += OnSpellLanded;
        }
        #endregion

        #region CanStart - 파티를 알아챘거나 겁내는 몬스터를 봤는지 (무리의 하나가 알아채면 다 같이 알아챔)
        public override bool CanStart() => Body.Threat != null;
        #endregion

        #region Enter - 가까운 숨는 곳을 찾고 알리기부터. 스스로 알아챈 동물만 알리는 동작을 하고, 나머지는 위험한 쪽을 봄
        public override void Enter()
        {
            _hideout = _hideoutKind != HideoutKind.None ? Field.NearestHideout(_hideoutKind, Body.transform.position) : null;
            if (_hideout != null) _mouth = FieldService.Sample(_hideout.Mouth.position);
            if (_alarmSeconds > 0f) Begin(AlarmStep.Alarm, Body.Spotted ? EnemyPose.Alarm : EnemyPose.Stand, _alarmSeconds);
            else Begin(AlarmStep.Run, EnemyPose.Stand, 0f);
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">단계</param>
        /// <param name="pose">자세</param>
        /// <param name="seconds">남은 시간 (초)</param>
        void Begin(AlarmStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 지금 단계를 돌림. 숨기 전에 피할 것이 없어지면(46m 벌어짐) 끝, 숨었다가 다 나오면 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            switch (_step)
            {
                case AlarmStep.Alarm:
                    return Alarm(dt);
                case AlarmStep.Run:
                    return Run();
                case AlarmStep.GoIn:
                    if (Body.Slip(Leg(_leg), _slipSpeed, dt) && _leg++ >= _hideout.Path.Count) Hide();
                    return true;
                case AlarmStep.Hide:
                    if (Body.Sensing && (Field.Nearest(FieldTeam.Party, _mouth, Body.Monster.AggroRange) != null || (Body.Threat != null && FieldService.Distance(_mouth, Body.Threat.transform.position) <= Body.Monster.AggroRange))) _left = _hideSeconds;
                    _left -= dt;
                    if (_left <= 0f) BeginComeOut();
                    return true;
                default:
                    if (!Body.Slip(Leg(_leg), _slipSpeed, dt) || _leg-- >= 0) return true;
                    Body.Land();
                    Body.GiveUp();
                    return false;
            }
        }
        #endregion

        #region Alarm - 알리기: 서서 위험한 쪽을 봄. 시간이 다 되면 달아나기
        /// <param name="dt">프레임 시간 (초)</param>
        bool Alarm(float dt)
        {
            if (Body.Threat == null) return false;
            Body.Halt();
            Body.Turn(Body.Threat.transform.position - Body.transform.position, TurnSpeed, dt);
            _left -= dt * Body.Unit.AttackRate;
            if (_left <= 0f) Begin(AlarmStep.Run, EnemyPose.Stand, 0f);
            return true;
        }
        #endregion

        #region Run - 달아나기: 숨는 곳이 있고 피할 것이 그 입구에 더 가까이 있지 않으면 입구로 가서 들어감. 아니면 (사냥감으로 찍힌 하나는 늘) 무리가 한쪽으로 멀어짐
        bool Run()
        {
            if (Body.Threat == null) return false;
            // 피할 것의 자리
            Vector3 threat = Body.Threat.transform.position;
            // 입구까지 거리 (숨을 데가 없으면 안 씀)
            float gap = Body.FlatDistance(_mouth);
            if (_hideout != null && !Body.IsQuarry && gap < Vector3.ProjectOnPlane(threat - _mouth, Vector3.up).magnitude)
            {
                if (gap <= ArriveDistance) BeginGoIn();
                else Body.Walk(_mouth, Body.FleeSpeed);
                return true;
            }
            if (Body.WalkDue) Body.Walk(Body.Escape(threat, Field.PackOf(Body).Center - threat), Body.FleeSpeed);
            return true;
        }
        #endregion

        #region BeginGoIn - 들어가기 시작: 무리에서 몇 번째인지로 숨을 자리를 나눠 가짐. 이제부터 모험가가 상대하지 않음 (못 닿음)
        void BeginGoIn()
        {
            _spot = _hideout.Spots[Field.PackOf(Body).Rank % _hideout.Spots.Count].position;
            _leg = 0;
            Body.SetCover(FieldCover.Unnoticed);
            Begin(AlarmStep.GoIn, EnemyPose.Stand, 0f);
        }
        #endregion

        #region Leg - 드나들면서 닿을 곳 (-1 입구, 지나는 곳 차례, 그다음 번호가 숨을 자리)
        /// <param name="index">번호</param>
        Vector3 Leg(int index) => index < 0 ? _mouth : index < _hideout.Path.Count ? _hideout.Path[index].position : _spot;
        #endregion

        #region Hide - 숨어 있기 시작 (굴이나 물속이면 안 보이고 안 맞음)
        void Hide()
        {
            if (_hideout.Covers) Body.SetCover(FieldCover.Inside);
            Begin(AlarmStep.Hide, EnemyPose.Stand, _hideSeconds);
        }
        #endregion

        #region BeginComeOut - 들어간 길을 거꾸로 나오기 시작
        void BeginComeOut()
        {
            _leg = _hideout.Path.Count - 1;
            Body.SetCover(FieldCover.Unnoticed);
            Begin(AlarmStep.ComeOut, EnemyPose.Stand, 0f);
        }
        #endregion

        #region Exit - 다시 드러남. 굴이나 물속에서 쓰러졌으면 입구로 나옴 (시체가 안 보이는 데 남지 않게)
        public override void Exit()
        {
            if (Body.Unit.Cover == FieldCover.Inside) Body.transform.position = _mouth;
            if (Body.Unit.Cover != FieldCover.Open) Body.SetCover(FieldCover.Open);
        }
        #endregion

        #region OnSpellLanded - 주문이 가까이(같은 층) 떨어짐: 아직 못 알아챘고 플레이어가 쫓기를 그만두는 거리(46m) 안에 있으면, 놀라서 무리째 플레이어를 알아챔
        /// <param name="position">떨어진 자리</param>
        /// <param name="element">주문 원소 (안 가림)</param>
        void OnSpellLanded(Vector3 position, SpellElement element)
        {
            if (!Body.Unit.IsAlive || Body.Noticed != null || !FieldService.SameLevel(position, Body.transform.position) || Body.DistanceTo(position) > _frightDistance) return;
            if (Field.Player.IsAlive && Body.DistanceTo(Field.Player.transform.position) <= EnemyController.GiveUpDistance) Body.Spot(Field.Player);
        }
        #endregion

        #region Unlisten - 듣기를 그만둠 (안 듣고 있으면 아무 일 없음)
        void Unlisten()
        {
            if (Field != null) Field.SpellLanded -= OnSpellLanded;
        }
        #endregion

        #region OnDestroy - 듣기를 그만둠 (치운 몬스터가 현장 규칙에 안 남게)
        void OnDestroy() => Unlisten();
        #endregion
    }
}
