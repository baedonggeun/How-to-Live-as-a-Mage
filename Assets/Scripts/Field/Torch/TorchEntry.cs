namespace Mage
{
    /// <summary>횃불 판 데이터 (RunEntry가 씬을 넘어 들고 다님, TorchHandler만 만짐)</summary>
    public sealed class TorchEntry
    {
        /// <summary>새 판에 가지고 시작하는 횃불 수 (임시, 상점에서 팔기 전까지)</summary>
        const int StartCount = 2;

        /// <summary>가진 횃불 수 (용병이 들고 있거나 바닥에 떨어진 것은 빼고)</summary>
        public int Owned { get; set; } = StartCount;
    }
}
