using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Mage
{
    /// <summary>섬의 새 캡슐 (MonoBehaviour 아님. FieldState가 만들고 이음): 새 판 데이터와 씬 참조, 현장 규칙, 오늘과 지금 때와 비가 오는지 묻는 함수를 받아, 땅마다 앉는 새와 독수리, 맴도는 까마귀, 저녁 박쥐 떼를 파티 둘레에만 놓고 움직임. 맞은 새는 떨어져 고기가 됨</summary>
    public sealed partial class BirdService
    {
        /// <summary>파티와의 거리를 다시 재는 간격 (초)</summary>
        const float CheckSeconds = 0.25f;

        /// <summary>눈에 보이는 거리보다 이만큼 먼 데서부터 놓음 (m)</summary>
        const float Margin = 40f;

        /// <summary>놓는 거리보다 이만큼 더 멀어지면 치움 (m. 그 거리에 서 있을 때 나타났다 사라졌다 하지 않게)</summary>
        const float HideGap = 30f;

        /// <summary>한 떼에서 새마다 늦게 날아오르는 시간 (초)</summary>
        const float LeaveDelay = 0.06f;

        /// <summary>맴도는 새가 제자리를 놓쳤을 때 따라잡게 하는 빠르기 배율 (가장 빨리 도는 새보다 빠름)</summary>
        const float FollowPace = 1.4f;

        /// <summary>맴도는 새가 앞길의 땅을 내다보는 시간 (초)</summary>
        const float AheadSeconds = 5f;

        /// <summary>새 판 데이터</summary>
        readonly BirdEntry _data;

        /// <summary>씬 참조</summary>
        readonly BirdsView _view;

        /// <summary>현장 규칙</summary>
        readonly FieldService _field;

        /// <summary>오늘이 며칠째인지</summary>
        readonly Func<int> _today;

        /// <summary>지금 때</summary>
        readonly Func<DayPart> _part;

        /// <summary>비가 오는지</summary>
        readonly Func<bool> _isRaining;

        /// <summary>놀라서 날아가는 새 (다 날아가면 없어짐)</summary>
        readonly List<BirdController> _leaving = new();

        /// <summary>마지막으로 본 파티 자리</summary>
        Vector3 _party;

        /// <summary>마지막으로 본 때</summary>
        DayPart _hour;

        /// <summary>흐른 시간 (초. 맴도는 새가 씀), 다음에 거리를 잴 때까지 (초)</summary>
        float _time;
        float _wait;

        #region BirdService - 판 데이터, 씬 참조, 현장 규칙, 오늘과 지금 때와 비가 오는지 묻는 함수를 받고 앉는 자리와 둥지를 모음 (빈 칸은 경고 후 건너뜀). 주문이 떨어지면 둘레의 새가 놀람
        /// <param name="data">새 판 데이터</param>
        /// <param name="view">씬 참조</param>
        /// <param name="field">현장 규칙</param>
        /// <param name="today">오늘이 며칠째인지 묻는 함수</param>
        /// <param name="part">지금 때를 묻는 함수</param>
        /// <param name="isRaining">비가 오는지 묻는 함수</param>
        public BirdService(BirdEntry data, BirdsView view, FieldService field, Func<int> today, Func<DayPart> part, Func<bool> isRaining)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _view = view != null ? view : throw new ArgumentNullException(nameof(view));
            _field = field ?? throw new ArgumentNullException(nameof(field));
            _today = today ?? throw new ArgumentNullException(nameof(today));
            _part = part ?? throw new ArgumentNullException(nameof(part));
            _isRaining = isRaining ?? throw new ArgumentNullException(nameof(isRaining));
            FindPerches();
            FindEagles();
            _field.SpellLanded += OnSpellLanded;
        }
        #endregion

        #region Open - 파티 둘레의 새를 바로 다 놓음 (들어올 때, 파티가 옮겨졌을 때. 화면이 덮여 있는 동안). 날아가던 새와 떨어진 고기는 없앰
        /// <param name="party">파티 자리</param>
        public void Open(Vector3 party)
        {
            _party = party;
            _wait = CheckSeconds;
            foreach (BirdController bird in _leaving) Remove(bird);
            _leaving.Clear();
            ClearMeat();
            foreach (Perch perch in _perches) perch.HasLeft = false;
            foreach (CrowFlock flock in _crows) flock.IsScattered = false;
            Check(true);
        }
        #endregion

        #region Step - 매 프레임: 떠 있는 새와 떨어지는 새를 움직이고, 0.25초마다 거리를 재서 새를 놓고 치우고 놀라게 함. 파티가 바깥에 없으면 멈춤
        /// <param name="party">파티 자리</param>
        /// <param name="dt">프레임 시간 (초)</param>
        public void Step(Vector3 party, float dt)
        {
            if (!FieldService.IsOutside(party)) return;
            if (HerdCalculator.FlatDistance(party, _party) > HerdService.JumpDistance)
            {
                Open(party);
                return;
            }
            _party = party;
            _time += dt;
            for (_wait -= dt; _wait <= 0f; _wait += CheckSeconds) Check(false);
            for (int i = _leaving.Count - 1; i >= 0; i--)
            {
                if (_leaving[i].Leave(dt)) continue;
                Remove(_leaving[i]);
                _leaving.RemoveAt(i);
            }
            CircleCrows(dt);
            FlyBats(dt);
            Drop(dt);
        }
        #endregion

        #region Check - 때가 바뀌었는지 보고 새마다 할 일을 함
        /// <param name="arrived">파티가 막 들어왔거나 옮겨졌는지 (가까운 데에도 바로 놓음)</param>
        void Check(bool arrived)
        {
            // 새벽이 되면 날아갔던 새가 다 돌아옴
            DayPart hour = _part();
            if (_hour == DayPart.Night && hour != DayPart.Night)
                foreach (Perch perch in _perches) perch.HasLeft = false;
            _hour = hour;
            CheckPerches(arrived);
            CheckEagles(arrived);
            CheckCrows(arrived);
            CheckBats(arrived);
            CheckMeat();
        }
        #endregion

        #region CanPlace - 거기에 새를 놓아도 되는지: 막 들어왔으면 놓을 거리 안이면 되고, 아니면 놓는 순간이 안 보일 만큼 멀어야 함
        /// <param name="distance">파티까지 (m)</param>
        /// <param name="sight">눈에 보이는 거리 (m)</param>
        /// <param name="arrived">파티가 막 들어왔거나 옮겨졌는지</param>
        static bool CanPlace(float distance, float sight, bool arrived) => distance <= sight + Margin && (arrived || distance > sight);
        #endregion

        #region IsFar - 놓았던 새를 치울 만큼 먼지
        /// <param name="distance">파티까지 (m)</param>
        /// <param name="sight">눈에 보이는 거리 (m)</param>
        static bool IsFar(float distance, float sight) => distance > sight + Margin + HideGap;
        #endregion

        #region Spawn - 새 한 마리를 그 자리에 만듦
        /// <param name="bird">어떤 새인지</param>
        /// <param name="spot">앉는 자리 (떠돌아다니는 새면 null)</param>
        /// <param name="at">놓을 자리</param>
        BirdController Spawn(BirdSO bird, BirdSpotView spot, Vector3 at)
        {
            // 만든 새
            BirdController body = Object.Instantiate(bird.Prefab, at, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            body.Init(bird, spot, _field);
            body.Downed += OnDowned;
            return body;
        }
        #endregion

        #region EnlargeFar - 까마귀와 박쥐를 저마다 파티에게서 떨어진 만큼 부풀림 (멀리서도 떼가 보이게). 눈에 보이는 거리를 넘으면 제 크기로 돌아와서, 나타나고 사라지는 순간이 안 보임
        /// <param name="flock">떼</param>
        void EnlargeFar(List<BirdController> flock)
        {
            foreach (BirdController bird in flock)
            {
                // 파티까지 (m)
                float distance = HerdCalculator.FlatDistance(bird.transform.position, _party);
                bird.Enlarge(Mathf.Lerp(BirdCalculator.FarSize(distance), 1f, (distance - bird.Bird.Sight) / Margin));
            }
        }
        #endregion

        #region OverGround - 하늘의 그 자리 (땅에 묻히거나 너무 낮으면 땅 위로 올린 자리)
        /// <param name="at">하늘의 자리</param>
        static Vector3 OverGround(Vector3 at) => new(at.x, Mathf.Max(at.y, FieldService.GroundAt(at).y + BirdController.Clearance), at.z);
        #endregion

        #region Launch - 한 떼가 한꺼번에 날아오름 (조금씩 늦게, 조금씩 다른 쪽으로)
        /// <param name="flock">날아오를 새 (비움)</param>
        /// <param name="from">놀라게 한 것이 있는 곳 (그 반대쪽으로 날아감)</param>
        void Launch(List<BirdController> flock, Vector3 from)
        {
            if (flock.Count == 0) return;
            // 반대쪽 (바로 위에 있으면 아무 쪽이나)
            Vector3 away = Vector3.ProjectOnPlane(flock[0].transform.position - from, Vector3.up);
            away = away.sqrMagnitude > 1f ? away.normalized : Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            for (int i = 0; i < flock.Count; i++)
            {
                flock[i].TakeOff(BirdCalculator.LeaveWay(away, i), BirdCalculator.Pace(i), LeaveDelay * i);
                _leaving.Add(flock[i]);
            }
            flock.Clear();
        }
        #endregion

        #region Remove - 새 한 마리를 등록에서 빼고 없앰
        /// <param name="bird">없앨 새</param>
        void Remove(BirdController bird)
        {
            _field.Unregister(bird.Unit);
            Object.Destroy(bird.gameObject);
        }
        #endregion

        #region RemoveAll - 새를 다 없애고 목록을 비움
        /// <param name="flock">없앨 새</param>
        void RemoveAll(List<BirdController> flock)
        {
            foreach (BirdController bird in flock) Remove(bird);
            flock.Clear();
        }
        #endregion

        #region OnDowned - 새가 맞아 떨어짐 (새 알림): 그 떼에서 빼고, 앉아 있던 새와 까마귀는 나머지가 놀라 날아감. 자리에 앉던 새면 잡은 것으로 적음
        /// <param name="bird">맞은 새</param>
        void OnDowned(BirdController bird)
        {
            bird.Downed -= OnDowned;
            _falling.Add(bird);
            if (bird.Spot != null) _data.Caught.Add(new CaughtSpec(bird.Spot.transform.position, _today()));
            if (_leaving.Remove(bird)) return;
            LeavePerch(bird);
            LeaveCrows(bird);
            LeaveBats(bird);
        }
        #endregion

        #region OnSpellLanded - 주문이 떨어짐 (현장 규칙 알림): 그 자리에서 놀라는 거리 안에 앉아 있던 새가 날아감
        /// <param name="at">떨어진 자리</param>
        /// <param name="element">주문 원소 (안 봄)</param>
        void OnSpellLanded(Vector3 at, SpellElement element)
        {
            foreach (Perch perch in _perches)
                if (perch.Birds.Count > 0 && FieldService.Distance(perch.Spot.transform.position, at) <= perch.Spot.Bird.Startle) Flush(perch, at);
        }
        #endregion
    }
}
