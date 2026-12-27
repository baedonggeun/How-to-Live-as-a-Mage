using System;
using System.Collections.Generic;
using System.Linq;

namespace Mage
{
    /// <summary>용병 파티 캡슐의 전초기지 쪽 (MonoBehaviour 아님. HubState가 만들고 이음): 파티 판 데이터를 받아 영입 후보를 주마다 새로 뽑고(앞 후보는 떠남, 여러 주가 지나도 한 번), 후보 영입(자리가 있을 때)·파티원 내보내기를 맡고, 하루가 지나면 거미굴에 묶인 채 두고 온 용병을 뺌. 목록은 복사본으로만 내줌</summary>
    public sealed class RecruitService
    {
        /// <summary>파티에 넣을 수 있는 용병 수 (플레이어 + 2명). 첫 출발에도 이만큼 필요</summary>
        public const int MaxMembers = 2;

        /// <summary>파티 판 데이터</summary>
        readonly PartyEntry _data;

        /// <summary>파티 용병 수</summary>
        public int MemberCount => _data.Members.Count;

        /// <summary>영입 후보 (복사본)</summary>
        public MercenaryEntry[] Candidates => _data.Candidates.ToArray();

        /// <summary>파티 용병 (복사본)</summary>
        public MercenaryEntry[] Members => _data.Members.ToArray();

        /// <summary>거미굴에 묶인 채 두고 온 용병 (복사본)</summary>
        public MercenaryEntry[] Tied => _data.Tied.Select(tied => tied.Member).ToArray();

        #region RecruitService - 파티 판 데이터를 받음
        /// <param name="data">파티 판 데이터</param>
        public RecruitService(PartyEntry data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
        }
        #endregion

        #region RefreshWeek - 그 주 후보를 아직 안 뽑았으면 앞 후보를 비우고 직업 목록으로 새로 뽑음. 새로 뽑았으면 true
        /// <param name="week">지금 주</param>
        /// <param name="jobs">직업 목록</param>
        public bool RefreshWeek(int week, IReadOnlyList<JobSO> jobs)
        {
            if (jobs == null) throw new ArgumentNullException(nameof(jobs));
            if (_data.CandidatesWeek >= week) return false;
            _data.Candidates.Clear();
            _data.Candidates.AddRange(RecruitPool.Draw(jobs));
            _data.CandidatesWeek = week;
            return true;
        }
        #endregion

        #region Hire - 후보를 파티로 옮김 (자리가 있을 때). 옮겼으면 true
        /// <param name="entry">영입할 후보</param>
        public bool Hire(MercenaryEntry entry)
        {
            if (_data.Members.Count >= MaxMembers || !_data.Candidates.Remove(entry)) return false;
            _data.Members.Add(entry);
            return true;
        }
        #endregion

        #region Dismiss - 파티원을 후보로 되돌림. 거미굴에 묶인 채 두고 온 용병이면 버리고 떠난 것이라 후보로 안 돌아옴. 내보냈으면 true
        /// <param name="entry">내보낼 파티원</param>
        public bool Dismiss(MercenaryEntry entry)
        {
            if (!_data.Members.Remove(entry)) return false;
            if (_data.Tied.RemoveAll(tied => tied.Member == entry) == 0) _data.Candidates.Add(entry);
            return true;
        }
        #endregion

        #region LoseTied - 하루가 지남: 거미굴에 묶인 채 두고 온 용병을 다 잃음. 잃은 용병
        public MercenaryEntry[] LoseTied()
        {
            // 잃은 용병
            MercenaryEntry[] lost = Tied;
            foreach (MercenaryEntry member in lost) _data.Members.Remove(member);
            _data.Tied.Clear();
            return lost;
        }
        #endregion

        #region NamesOf - 용병들의 이름을 쉼표로 이은 글 (화면 문구의 이름 자리에 넣음)
        /// <param name="members">용병들</param>
        public static string NamesOf(IEnumerable<MercenaryEntry> members) => string.Join(", ", members.Select(member => member.Name.GetLocalizedString()));
        #endregion
    }
}
