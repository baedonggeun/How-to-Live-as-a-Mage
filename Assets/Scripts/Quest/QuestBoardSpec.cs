using System;
using System.Collections.Generic;

namespace Mage
{
    /// <summary>게시판 창에 보일 것 (상태가 열 때·받을 때마다 만들어 넘김): 받은 의뢰와 지금 보고하면 어떻게 되는지·남은 기간, 이번 주 게시판 의뢰, 받기·바꾸기를 누를 수 있는지, 보상으로 줄 연구가 남았는지</summary>
    public readonly struct QuestBoardSpec
    {
        /// <summary>받은 의뢰와 마감날 (없으면 null)</summary>
        public QuestPostEntry Held { get; }

        /// <summary>받은 의뢰를 지금 보고하면 어떻게 되는지 (소탕 중·끝냄·기간 지남)</summary>
        public QuestReport HeldStatus { get; }

        /// <summary>받은 의뢰의 남은 기간 (일)</summary>
        public int DaysLeft { get; }

        /// <summary>이번 주 게시판 의뢰와 마감날 (받은 의뢰는 빠짐)</summary>
        public IReadOnlyList<QuestPostEntry> Board { get; }

        /// <summary>받기·바꾸기를 누를 수 있는지 (받은 의뢰가 없거나 소탕 중이고 마감 전)</summary>
        public bool CanTake { get; }

        /// <summary>보상으로 줄 룬 주문 연구가 남았는지</summary>
        public bool RuneLeft { get; }

        /// <summary>보상으로 줄 다중 룬 마법 연구가 남았는지</summary>
        public bool MagicLeft { get; }

        #region QuestBoardSpec - 받은 의뢰·상태·남은 기간·게시판·받을 수 있는지·줄 연구가 남았는지로 만듦
        /// <param name="held">받은 의뢰 (없으면 null)</param>
        /// <param name="heldStatus">받은 의뢰를 지금 보고하면 어떻게 되는지</param>
        /// <param name="daysLeft">받은 의뢰의 남은 기간 (일)</param>
        /// <param name="board">이번 주 게시판 의뢰</param>
        /// <param name="canTake">받기·바꾸기를 누를 수 있는지</param>
        /// <param name="runeLeft">보상으로 줄 룬 주문 연구가 남았는지</param>
        /// <param name="magicLeft">보상으로 줄 다중 룬 마법 연구가 남았는지</param>
        public QuestBoardSpec(QuestPostEntry held, QuestReport heldStatus, int daysLeft, IReadOnlyList<QuestPostEntry> board, bool canTake, bool runeLeft, bool magicLeft)
        {
            Held = held;
            HeldStatus = heldStatus;
            DaysLeft = daysLeft;
            Board = board ?? Array.Empty<QuestPostEntry>();
            CanTake = canTake;
            RuneLeft = runeLeft;
            MagicLeft = magicLeft;
        }
        #endregion
    }
}
