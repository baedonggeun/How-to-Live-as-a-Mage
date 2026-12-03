using System;
using System.Collections.Generic;

namespace Mage
{
    /// <summary>연구 글 나누기 (static pure function): 글을 문장 끝에서 끊어, 부분 수만큼 길이가 비슷하게 묶음 (부분마다 한 문장 이상. 문장이 부분 수보다 적으면 뒤 부분은 빈 글)</summary>
    public static class ResearchTextCalculator
    {
        /// <summary>뒤가 빈칸이거나 글 끝일 때만 문장 끝으로 치는 글자 (3.5 같은 숫자는 안 끊음)</summary>
        const string HalfEnds = ".!?";

        /// <summary>바로 문장 끝으로 치는 글자 (전각, 뒤에 빈칸을 안 씀)</summary>
        const string FullEnds = "。！？";

        #region Split - 글을 부분 수만큼 나눔: k번째 경계는 앞에서부터 길이가 (전체 × k / 부분 수)에 가장 가까운 문장 끝 (남은 부분마다 한 문장씩 남김)
        /// <param name="text">연구 글 (지금 언어)</param>
        /// <param name="parts">부분 수 (1 아래면 1)</param>
        public static string[] Split(string text, int parts)
        {
            parts = Math.Max(1, parts);
            // 나눈 부분
            var result = new string[parts];
            // 문장
            List<string> sentences = Sentences(text ?? string.Empty);
            // 문장 수
            int n = sentences.Count;
            // i번째 문장 앞까지 누적 길이 (cum[n] = 전체)
            var cum = new int[n + 1];
            for (int i = 0; i < n; i++) cum[i + 1] = cum[i] + sentences[i].Length;
            // 이번 부분이 시작하는 문장 번호
            int start = 0;
            for (int k = 0; k < parts; k++)
            {
                // 이번 부분이 끝나는 문장 번호 (이 앞까지)
                int end = n;
                if (k < parts - 1)
                {
                    // 이 경계의 목표 길이
                    float target = cum[n] * (k + 1) / (float)parts;
                    // 고를 수 있는 경계 (한 문장 이상, 남은 부분마다 한 문장씩 남김)
                    int lo = Math.Min(start + 1, n);
                    int hi = Math.Max(lo, n - (parts - k - 1));
                    end = lo;
                    for (int c = lo + 1; c <= hi; c++)
                        if (Math.Abs(cum[c] - target) < Math.Abs(cum[end] - target)) end = c;
                }
                result[k] = string.Join(" ", sentences.GetRange(start, end - start));
                start = end;
            }
            return result;
        }
        #endregion

        #region Sentences - 글을 문장으로 끊음 (앞뒤 빈칸은 지우고 빈 문장은 뺌, 끝에 문장 끝 글자가 없는 남은 글도 한 문장)
        /// <param name="text">글</param>
        static List<string> Sentences(string text)
        {
            // 끊은 문장
            var list = new List<string>();
            // 지금 문장이 시작한 자리
            int begin = 0;
            for (int i = 0; i < text.Length; i++)
            {
                // 이 글자
                char c = text[i];
                // 문장 끝인지 (전각은 바로, 반각은 뒤가 빈칸이거나 글 끝일 때)
                bool end = FullEnds.IndexOf(c) >= 0 || (HalfEnds.IndexOf(c) >= 0 && (i + 1 >= text.Length || char.IsWhiteSpace(text[i + 1])));
                if (!end) continue;
                Add(list, text.Substring(begin, i + 1 - begin));
                begin = i + 1;
            }
            Add(list, text.Substring(begin));
            return list;
        }
        #endregion

        #region Add - 앞뒤 빈칸을 지운 문장을 넣음 (비면 안 넣음)
        /// <param name="list">문장 목록</param>
        /// <param name="sentence">넣을 문장</param>
        static void Add(List<string> list, string sentence)
        {
            // 앞뒤 빈칸을 지운 문장
            string trimmed = sentence.Trim();
            if (trimmed.Length > 0) list.Add(trimmed);
        }
        #endregion
    }
}
