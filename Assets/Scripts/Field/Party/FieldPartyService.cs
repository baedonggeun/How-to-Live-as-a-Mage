using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mage
{
    /// <summary>용병 파티 캡슐의 숲 쪽 (MonoBehaviour 아님. FieldState가 만들고 이음): 파티 판 데이터·용병 프리팹·현장 규칙·따라갈 마법사를 받아, 파티 용병을 자리 뒤 양옆에 놓고 따라오게 함. 마법사가 낮은 턱을 뛰어내리면 용병에게 알려 따라 뛰어내리게 하고, 살아 있는 용병을 한 자리로 옮기고(던전 드나들기), 마법사가 죽으면 숲 입구로 도망치게 해 쫓는 적 없이 3초면 무사로 정함. 용병이 죽으면 파티에서 빼고 Lost로 알리고, 들고 있던 횃불은 TorchDropped로 넘김. 숲을 나갈 때 산 용병이 든 횃불을 거둠. 거미굴에 묶인 채 두고 나간 용병은 다음에 들어오면 그대로 묶여 있음</summary>
    public sealed partial class FieldPartyService
    {
        /// <summary>용병을 자리 둘레에 놓는 간격 (m)</summary>
        const float Spread = 2f;

        /// <summary>쫓는 적 없이 이만큼 지나면 무사 (게임 초, 임시)</summary>
        const float SafeCalmSeconds = 3f;

        /// <summary>파티 판 데이터</summary>
        readonly PartyEntry _data;

        /// <summary>용병 프리팹</summary>
        readonly MercenaryController _prefab;

        /// <summary>묶인 용병의 몸에 감을 거미줄 프리팹</summary>
        readonly CocoonController _cocoon;

        /// <summary>현장 규칙 (놓은 용병이 씀, 노림 확인, 거미굴 찾기)</summary>
        readonly FieldService _field;

        /// <summary>따라갈 마법사</summary>
        readonly Transform _leader;

        /// <summary>놓은 용병 (파티 순서. 죽어도 남음)</summary>
        readonly List<MercenaryController> _mercs = new();

        /// <summary>마법사가 턱을 내려갔는지 봄</summary>
        readonly LedgeDetector _ledge = new();

        /// <summary>도망 중 용병마다 쫓는 적 없이 지난 시간 (게임 초)</summary>
        readonly Dictionary<MercenaryController, float> _calm = new();

        /// <summary>용병을 잃음 (잃은 용병 데이터. 파티에서는 이미 뺌)</summary>
        public event Action<MercenaryEntry> Lost;

        /// <summary>횃불을 든 용병이 쓰러지거나 몬스터에게 잡힘 (손에서 놓은 횃불, 그 자리)</summary>
        public event Action<TorchView, Vector3> TorchDropped;

        /// <summary>용병이 꺼진 횃불에 다시 불을 붙임 (횃불)</summary>
        public event Action<TorchView> TorchRelit;

        /// <summary>놓은 용병 (HUD 줄에 넘김. 복사본)</summary>
        public MercenaryController[] Mercenaries => _mercs.ToArray();

        /// <summary>파티에 남은 용병 수 (죽은 용병은 파티에서 빠져 안 셈. 하루치 식량 인원)</summary>
        public int MemberCount => _data.Members.Count;

        #region FieldPartyService - 파티 판 데이터·용병 프리팹·몸에 감을 거미줄 프리팹·현장 규칙·따라갈 마법사를 받음
        /// <param name="data">파티 판 데이터</param>
        /// <param name="prefab">용병 프리팹</param>
        /// <param name="cocoon">묶인 용병의 몸에 감을 거미줄 프리팹</param>
        /// <param name="field">현장 규칙</param>
        /// <param name="leader">따라갈 마법사</param>
        public FieldPartyService(PartyEntry data, MercenaryController prefab, CocoonController cocoon, FieldService field, Transform leader)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _prefab = prefab != null ? prefab : throw new ArgumentNullException(nameof(prefab));
            _cocoon = cocoon != null ? cocoon : throw new ArgumentNullException(nameof(cocoon));
            _field = field ?? throw new ArgumentNullException(nameof(field));
            _leader = leader != null ? leader : throw new ArgumentNullException(nameof(leader));
        }
        #endregion

        #region Spawn - 파티 용병을 자리 뒤 양옆에 놓고 마법사를 따라오게 함
        /// <param name="point">놓을 자리 (숲 입구 안쪽)</param>
        public void Spawn(Transform point)
        {
            for (int i = 0; i < _data.Members.Count; i++)
            {
                // 놓은 용병
                MercenaryController merc = Object.Instantiate(_prefab, BehindSide(point, i), point.rotation);
                merc.Init(_data.Members[i], _field, _leader, i);
                merc.Died += OnMercenaryDied;
                merc.TorchRelit += OnTorchRelit;
                merc.Unit.HeldChanged += OnHeldChanged;
                _mercs.Add(merc);
            }
        }
        #endregion

        #region WatchLeader - 마법사가 걸어서는 한참 도는 낮은 턱을 내려갔는지 보고 (매 프레임 부름. 몬스터에게 잡혀 있으면 안 봄), 내려갔으면 용병이 따라 뛰어내리게 함
        public void WatchLeader()
        {
            if (_field.Player.IsHeld || !_ledge.Watch(_leader.position, out LedgeSpec ledge)) return;
            foreach (MercenaryController merc in _mercs)
                if (merc != null) merc.AddLedge(ledge);
        }
        #endregion

        #region WarpTo - 살아 있는 용병을 자리 뒤 양옆에 순간이동 (거미줄에 감긴 채 남은 용병은 두고 감)
        /// <param name="point">옮길 자리</param>
        public void WarpTo(Transform point)
        {
            for (int i = 0; i < _mercs.Count; i++)
            {
                // 이 용병
                MercenaryController merc = _mercs[i];
                if (merc == null || !merc.Unit.IsAlive || merc.Unit.IsWebbed) continue;
                merc.WarpTo(BehindSide(point, i));
            }
        }
        #endregion

        #region StartFlee - 마법사가 죽음: 살아 있는 용병을 그곳(숲 입구)으로 도망치게 함
        /// <param name="exit">도망칠 곳</param>
        public void StartFlee(Transform exit)
        {
            _calm.Clear();
            foreach (MercenaryController merc in _mercs)
                if (merc != null && merc.Unit.IsAlive) merc.Flee(exit);
        }
        #endregion

        #region UpdateFlee - 도망 한 프레임: 쫓는 적 없이 3초 지난 용병은 무사로 정함 (입구에 닿은 용병은 스스로 무사, 도중에 죽으면 Lost). 거미줄에 감긴 용병은 도망을 못 치니 안 기다림. 아직 안 정해진 용병이 있으면 true
        /// <param name="dt">이번 프레임 게임 시간 (초)</param>
        public bool UpdateFlee(float dt)
        {
            // 아직 정해지지 않은 용병이 있는지
            bool pending = false;
            foreach (MercenaryController merc in _mercs)
            {
                if (merc == null || !merc.Unit.IsAlive || merc.IsSafe || merc.Unit.IsWebbed) continue;
                _calm.TryGetValue(merc, out float quiet);
                quiet = _field.IsTargeted(merc.Unit) ? 0f : quiet + dt;
                _calm[merc] = quiet;
                if (quiet >= SafeCalmSeconds) merc.MarkSafe();
                else pending = true;
            }
            return pending;
        }
        #endregion

        #region ReleaseTorches - 살아 있는 용병이 든 횃불을 다 거둠 (숲을 나갈 때)
        public List<TorchView> ReleaseTorches()
        {
            // 거둔 횃불
            var torches = new List<TorchView>();
            foreach (MercenaryController merc in _mercs)
                if (merc != null && merc.Torch != null) torches.Add(merc.ReleaseTorch());
            return torches;
        }
        #endregion

        #region OnMercenaryDied - 들고 있던 횃불을 떨어뜨리고, 파티에서 빼고 알림
        /// <param name="merc">죽은 용병</param>
        void OnMercenaryDied(MercenaryController merc)
        {
            merc.Died -= OnMercenaryDied;
            DropTorch(merc, merc.transform.position);
            _data.Members.Remove(merc.Entry);
            Lost?.Invoke(merc.Entry);
        }
        #endregion

        #region OnTorchRelit - 용병이 횃불에 다시 불을 붙임: 그대로 알림
        /// <param name="torch">든 횃불</param>
        void OnTorchRelit(TorchView torch) => TorchRelit?.Invoke(torch);
        #endregion

        #region OnHeldChanged - 용병이 몬스터에게 잡힘: 들고 있던 횃불을 잡힌 자리에 떨어뜨림 (풀려날 때는 할 일 없음)
        /// <param name="unit">그 용병의 몸</param>
        void OnHeldChanged(FieldUnitController unit)
        {
            if (!unit.IsHeld) return;
            foreach (MercenaryController merc in _mercs)
                if (merc != null && merc.Unit == unit) DropTorch(merc, unit.transform.position);
        }
        #endregion

        #region DropTorch - 용병이 들고 있던 횃불을 그 자리에 떨어뜨림 (안 들고 있으면 아무 일 없음)
        /// <param name="merc">용병</param>
        /// <param name="at">떨어뜨릴 자리</param>
        void DropTorch(MercenaryController merc, Vector3 at)
        {
            if (merc.Torch != null) TorchDropped?.Invoke(merc.ReleaseTorch(), at);
        }
        #endregion

        #region BehindSide - 자리 기준 index번째 용병 자리 (뒤 양옆, NavMesh 위)
        /// <param name="point">기준 자리</param>
        /// <param name="index">파티 순서</param>
        static Vector3 BehindSide(Transform point, int index)
        {
            // 자리 기준 뒤 양옆
            Vector3 offset = new((index % 2 == 0 ? -1f : 1f) * Spread, 0f, -Spread);
            return FieldService.Sample(point.position + point.rotation * offset);
        }
        #endregion
    }
}
