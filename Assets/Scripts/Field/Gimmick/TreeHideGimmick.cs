using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '나무에 숨어 쏘기' (드라이어드): 숲의 나무에 깃들어 있다가(꽃이 핌), 싸움이 시작되면 겨누기(꽃이 부풂, 준비) → 가시 쏘기(때리기) → 숨 고르기(후딜) → 꽃잎이 되어 다른 나무로 옮기기를 되풀이함. 나무에 숨은 동안은 아무도 못 겨누고 상처가 아묾. 옮길 나무가 없으면 그 나무에 그대로 있고, 숨을 나무가 하나도 없으면 땅에 내려서서 그냥 덤빔. 싸움이 끝나면 처음 깃들었던 나무로 돌아감. 숲 밖에서 태어났으면 안 함</summary>
    public sealed partial class TreeHideGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum HideStep
        {
            /// <summary>꽃잎이 되어 나무로 옮기기</summary>
            Move,

            /// <summary>깃들어 있기 (싸우지 않음)</summary>
            Dwell,

            /// <summary>겨누기 (준비)</summary>
            Aim,

            /// <summary>가시를 쏜 뒤 숨 고르기 (후딜)</summary>
            Rest,

            /// <summary>숨을 나무가 없어 땅에 내려서기</summary>
            Down,
        }

        /// <summary>나무 가운데에서 가시와 몸이 나오는 곳까지 (m)</summary>
        const float RimDistance = 0.9f;

        /// <summary>나무 밖으로 나올 때의 빠르기 (m/s, 바로 나옴)</summary>
        const float StepOutSpeed = 1000f;

        /// <summary>나무 밖으로 나올 때 줄기 쪽으로 도는 속도 (도/초, 바로 돎)</summary>
        const float StepOutTurn = 360f;

        /// <summary>다 겨눴을 때 꽃 크기 배율</summary>
        const float SwollenBloom = 1.6f;

        /// <summary>가시가 날아가는 최대 시간 (초)</summary>
        const float ThornLifeSeconds = 1.5f;

        /// <summary>가시 색</summary>
        static readonly Color ThornColor = new(0.3f, 0.5f, 0.2f);

        /// <summary>옮겨 가는 동안 보이는 꽃잎 (도형 묶음 밖. 인스펙터에서만 연결)</summary>
        [SerializeField] GameObject _petals;

        /// <summary>가시 프리팹 (인스펙터에서만 연결)</summary>
        [SerializeField] SpellProjectileController _thornPrefab;

        /// <summary>숨는 높이 (m)</summary>
        [SerializeField, Min(0f)] float _height = 2.2f;

        /// <summary>꽃잎이 날아가는 속도 (m/s)</summary>
        [SerializeField, Min(0.1f)] float _petalSpeed = 9f;

        /// <summary>쏘는 거리 (m)</summary>
        [SerializeField, Min(0f)] float _range = 13f;

        /// <summary>겨누는 시간 (초, 준비)</summary>
        [SerializeField, Min(0.01f)] float _windSeconds = 0.7f;

        /// <summary>쏜 뒤 숨 고르는 시간 (초, 후딜)</summary>
        [SerializeField, Min(0f)] float _restSeconds = 1f;

        /// <summary>가시가 날아가는 속도 (m/s)</summary>
        [SerializeField, Min(1f)] float _thornSpeed = 20f;

        /// <summary>가시의 피해 (몬스터 데이터의 피해는 숨을 나무가 없어 덤빌 때의 것)</summary>
        [SerializeField, Min(0f)] float _damage = 12f;

        /// <summary>좌우·위아래로 빗나가는 각도의 끝 (도)</summary>
        [SerializeField, Min(0f)] float _missAngle = 2f;

        /// <summary>숨은 동안 1초에 아무는 체력 (전체 체력 대비)</summary>
        [SerializeField, Range(0f, 1f)] float _healRatio = 0.02f;

        /// <summary>쏘는 거리 안의 사람을 담는 목록 (다시 씀)</summary>
        readonly List<FieldUnitController> _people = new();

        /// <summary>사는 숲 (숲 밖에서 태어났으면 null)</summary>
        GroveController _grove;

        /// <summary>깃들었거나 옮겨 가는 나무 (숨어 있지 않으면 null)</summary>
        GroveTreeController _tree;

        /// <summary>처음 깃든 나무 (싸움이 끝나면 돌아갈 곳. 아직 안 깃들었으면 null)</summary>
        GroveTreeController _home;

        /// <summary>겨누는 사람</summary>
        FieldUnitController _mark;

        /// <summary>지금 단계</summary>
        HideStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>누가 숲을 해치기 전에는 싸우는 것이 아님</summary>
        public override bool Fights => _grove.IsHarmed;

        /// <summary>나무 안에서 몸이 있는 곳</summary>
        Vector3 Nest => _tree.transform.position + Vector3.up * _height;

        #region Bind - 태어난 자리가 든 숲을 찾아 거기 사는 몬스터가 됨
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            base.Bind(body, field);
            _grove = field.GroveAt(body.transform.position);
            if (_grove != null) _grove.Join(body);
        }
        #endregion

        #region CanStart - 숨을 빈 나무가 있는지
        public override bool CanStart() => _grove != null && _grove.HasFreeTree;
        #endregion

        #region Enter - 싸우는 중이면 쏠 사람이 보이는 나무로, 아니면 처음 깃들었던 나무로(아직 없거나 못 가면 가장 가까운 나무로) 옮김
        public override void Enter()
        {
            Body.SetCover(FieldCover.Inside);
            if (_grove.IsHarmed) Go(_grove.NextTree(_range, _height));
            else Go(_home != null && _home.IsFree ? _home : _grove.NearestFree(Body.transform.position));
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">단계</param>
        /// <param name="seconds">남은 시간 (초)</param>
        void Begin(HideStep step, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(EnemyPose.Stand);
        }
        #endregion

        #region Go - 있던 나무를 떠나 꽃잎이 되어 그 나무로 옮기기 시작함
        /// <param name="tree">옮겨 갈 빈 나무</param>
        void Go(GroveTreeController tree)
        {
            if (_tree != null) _tree.Leave();
            _tree = tree;
            tree.Reserve(Body.Unit);
            _petals.SetActive(true);
            Begin(HideStep.Move, 0f);
        }
        #endregion

        #region Next - 싸우는 중이거나 있던 나무가 없어졌으면 다른 나무로 옮김. 갈 나무가 없으면 그 나무에 그대로 있고, 그 나무마저 없어졌으면 땅에 내려섬
        void Next()
        {
            // 옮겨 갈 나무
            GroveTreeController next = _grove.IsHarmed || !_tree.IsStanding ? _grove.NextTree(_range, _height) : null;
            if (next != null)
            {
                Go(next);
                return;
            }
            if (_tree.IsStanding)
            {
                Settle();
                return;
            }
            Body.SetCover(FieldCover.Open);
            _petals.SetActive(false);
            Begin(HideStep.Down, 0f);
        }
        #endregion

        #region Settle - 나무에 깃들어 꽃이 핌. 싸우는 중이면 보이는 사람을 겨누고(없으면 숨만 고름), 아니면 가만히 있음. 싸움이 끝났는데 처음 깃들었던 나무가 비어 있으면 안 깃들고 그리로 감
        void Settle()
        {
            if (!_grove.IsHarmed && _home != null && _home.IsFree)
            {
                Go(_home);
                return;
            }
            _petals.SetActive(false);
            _tree.Bloom(1f);
            if (!_grove.IsHarmed)
            {
                if (_home == null) _home = _tree;
                Begin(HideStep.Dwell, 0f);
                return;
            }
            _mark = FindMark();
            if (_mark != null) Begin(HideStep.Aim, _windSeconds);
            else Begin(HideStep.Rest, _restSeconds);
        }
        #endregion

        #region FindMark - 이 나무에서 쏘는 거리 안에 보이는 가장 가까운 사람 (없으면 null)
        FieldUnitController FindMark()
        {
            // 찾은 사람과 거리
            FieldUnitController best = null;
            float bestDistance = float.MaxValue;
            Field.FindInRadius(FieldTeam.Party, Body.transform.position, _range, _people);
            foreach (FieldUnitController person in _people)
            {
                // 그 사람까지 거리
                float distance = Body.DistanceTo(person.transform.position);
                if (distance >= bestDistance || Field.IsBlocked(Rim(person.transform.position), person.AimPoint)) continue;
                best = person;
                bestDistance = distance;
            }
            return best;
        }
        #endregion

        #region Rim - 나무 줄기에서 그쪽으로 조금 나온 곳 (가시와 몸이 나오는 곳)
        /// <param name="toward">볼 자리</param>
        Vector3 Rim(Vector3 toward) => Nest + Vector3.ProjectOnPlane(toward - Nest, Vector3.up).normalized * RimDistance;
        #endregion

        #region Tick - 상처가 아물고 지금 단계를 돌림. 숲을 해친 줄 이제 알았으면 무리를 깨움 (더 위의 숲 닫기로 넘어갈 수 있음)
        /// <param name="dt">이번 프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            if (_step == HideStep.Down) return !Body.Drop(dt);
            Body.Unit.Heal(Body.Unit.MaxHp * _healRatio * dt);
            if (_grove.IsHarmed && Body.Noticed == null)
            {
                // 가장 가까운 사람
                FieldUnitController person = Field.Nearest(FieldTeam.Party, Body.transform.position, EnemyController.GiveUpDistance);
                if (person != null) Body.Spot(person);
                return true;
            }
            _left -= dt * Body.Unit.AttackRate;
            switch (_step)
            {
                case HideStep.Move:
                    if (!Body.Fly(Nest, _petalSpeed, dt)) break;
                    if (_tree.IsStanding) Settle();
                    else Next();
                    break;
                case HideStep.Dwell:
                    if (_grove.IsHarmed) Settle();
                    break;
                case HideStep.Aim:
                    _tree.Bloom(Mathf.Lerp(SwollenBloom, 1f, _left / _windSeconds));
                    if (_left <= 0f) Shoot();
                    break;
                default:
                    if (_left <= 0f) Next();
                    break;
            }
            return true;
        }
        #endregion

        #region Shoot - 겨눈 사람에게 가시를 쏘고 숨을 고름 (그사이 쓰러졌으면 안 쏨. 빗나가는 각도만큼 틀어짐)
        void Shoot()
        {
            _tree.Bloom(1f);
            Begin(HideStep.Rest, _restSeconds);
            if (_mark == null || !_mark.IsAlive) return;
            // 가시가 나갈 곳, 틀어진 방향
            Vector3 from = Rim(_mark.transform.position);
            Vector3 direction = Quaternion.LookRotation(_mark.AimPoint - from) * Quaternion.Euler(Random.Range(-_missAngle, _missAngle), Random.Range(-_missAngle, _missAngle), 0f) * Vector3.forward;
            // 쏜 가시
            SpellProjectileController thorn = Instantiate(_thornPrefab, from, Quaternion.LookRotation(direction));
            thorn.Launch(direction, _thornSpeed, ThornLifeSeconds, _damage, 0f, 0f, FieldTeam.Party, Body.Unit, Field, ThornColor);
        }
        #endregion

        #region Exit - 드러남: 나무에 있었으면 알아챈 사람 쪽으로 나와 하늘에 뜸 (다음 기믹이나 시체가 땅까지 떨어짐). 줄기를 보며 나와서, 뒤로 넘어져도 몸이 줄기에 안 묻힘. 꽃이 짐
        public override void Exit()
        {
            _petals.SetActive(false);
            if (_step is HideStep.Dwell or HideStep.Aim or HideStep.Rest)
            {
                Body.Fly(Rim(Body.Noticed != null ? Body.Noticed.transform.position : Nest + Body.transform.forward), StepOutSpeed, 1f);
                Body.Turn(Nest - Body.transform.position, StepOutTurn, 1f);
            }
            Body.SetCover(FieldCover.Open);
            _tree.Leave();
            _tree = null;
        }
        #endregion

        #region OnDestroy - 파티가 멀어져 치워짐: 깃들었던 나무의 꽃이 짐
        void OnDestroy()
        {
            if (_tree != null) _tree.Leave();
        }
        #endregion
    }
}
