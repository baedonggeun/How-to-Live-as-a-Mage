using System;
using UnityEngine;

namespace Mage
{
    /// <summary>의뢰 캡슐의 숲 쪽 (MonoBehaviour 아님. FieldState가 만들고 이음): 의뢰 판 데이터와 사는 자리마다 몇 마리인지·어디인지 묻는 함수를 받아, 받은 의뢰에 적힌 자리에 사는 것이 하나도 없으면 목표를 끝냄(Cleared 알림). 기간은 보고한 날 기준이라 숲에서는 안 따짐 (실패는 접수원 보고 때). 지도 목표 자리(남은 무리가 사는 자리의 가운데)를 알려 줌</summary>
    public sealed partial class FieldQuestService
    {
        /// <summary>의뢰 판 데이터</summary>
        readonly QuestEntry _data;

        /// <summary>사는 자리 id로 지금 몇 마리인지 묻는 함수</summary>
        readonly Func<string, int> _countAt;

        /// <summary>사는 자리 id로 어디인지 묻는 함수 (섬에 없는 자리면 null)</summary>
        readonly Func<string, Vector3?> _positionOf;

        /// <summary>받은 의뢰가 있는지</summary>
        public bool HasQuest => _data.Current != null;

        /// <summary>받은 의뢰의 목표를 끝냈는지 (의뢰가 없으면 false)</summary>
        public bool IsCleared => _data.Current != null && _data.Cleared;

        /// <summary>받은 의뢰 (없으면 null. 임무 일지 의뢰 줄)</summary>
        public QuestSO Current => _data.Current;

        /// <summary>받은 의뢰의 마감날 (없으면 0. 임무 일지 남은 날)</summary>
        public int LastDay => _data.LastDay;

        /// <summary>받은 의뢰가 있고 아직 목표를 안 끝냈는지</summary>
        bool IsActive => _data.Current != null && !_data.Cleared;

        #region Remaining - 남은 소탕 대상 수 (받은 의뢰에 적힌 자리에 사는 수. 의뢰가 없으면 0)
        int Remaining
        {
            get
            {
                if (_data.Current == null) return 0;
                // 더한 수
                int total = 0;
                foreach (string pack in _data.Current.Packs) total += _countAt(pack);
                return total;
            }
        }
        #endregion

        /// <summary>소탕 대상을 다 쓰러뜨려 목표를 끝냄 (끝낸 의뢰)</summary>
        public event Action<QuestSO> Cleared;

        #region FieldQuestService - 의뢰 판 데이터와 사는 자리마다 몇 마리인지·어디인지 묻는 함수를 받음
        /// <param name="data">의뢰 판 데이터</param>
        /// <param name="countAt">사는 자리 id로 지금 몇 마리인지 묻는 함수</param>
        /// <param name="positionOf">사는 자리 id로 어디인지 묻는 함수 (섬에 없는 자리면 null)</param>
        public FieldQuestService(QuestEntry data, Func<string, int> countAt, Func<string, Vector3?> positionOf)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _countAt = countAt ?? throw new ArgumentNullException(nameof(countAt));
            _positionOf = positionOf ?? throw new ArgumentNullException(nameof(positionOf));
        }
        #endregion

        #region IsWanted - 받아서 아직 못 끝낸 의뢰가 그 자리의 무리를 잡으라는지 (그런 무리는 저절로 줄지 않음)
        /// <param name="id">사는 자리 id</param>
        public bool IsWanted(string id) => _data.Wants(id);
        #endregion

        #region Check - 하나를 잡았거나 자리가 빔: 받은 의뢰에 적힌 자리에 하나도 안 살면 목표를 끝내고 알림
        public void Check()
        {
            if (!IsActive || Remaining > 0) return;
            _data.Cleared = true;
            Cleared?.Invoke(_data.Current);
        }
        #endregion

        #region SettleIfEmpty - 받은 의뢰가 진행 중인데 남은 소탕 대상이 없으면 알림 없이 목표를 끝냄 (들어올 때)
        public void SettleIfEmpty()
        {
            if (IsActive && Remaining == 0) _data.Cleared = true;
        }
        #endregion

        #region TargetCenter - 남은 소탕 대상이 사는 자리의 가운데 (없으면 null)
        public Vector3? TargetCenter()
        {
            if (_data.Current == null) return null;
            // 자리의 합과 수
            Vector3 sum = Vector3.zero;
            int count = 0;
            foreach (string pack in _data.Current.Packs)
            {
                if (_countAt(pack) == 0 || _positionOf(pack) is not { } at) continue;
                sum += at;
                count++;
            }
            return count > 0 ? sum / count : null;
        }
        #endregion
    }
}
