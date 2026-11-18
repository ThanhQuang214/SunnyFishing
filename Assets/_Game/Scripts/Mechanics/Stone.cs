namespace SunnyFishing
{
    /// <summary>Đá: chặn ô, không phá được (bỏ qua bộ đếm), chỉ có ở màn xoay.</summary>
    public class Stone : Obstacle
    {
        public override bool HasCounter => false;
        public override int CounterLeft => 0;

        public override void OnBucketFilled() { }
    }
}
