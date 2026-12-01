namespace SunnyFishing
{
    /// <summary>Lớp cha các vùng trên mặt nước (ô mục tiêu…): nằm trên ô nhưng không chặn cá.</summary>
    public abstract class Zone : BoardItem
    {
        public override bool BlocksCell => false;
    }
}
