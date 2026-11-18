namespace SunnyFishing
{
    /// <summary>Băng: không chặn ô, khoá cá nằm dưới (các ô Cells), tan khi bộ đếm về 0.</summary>
    public class Ice : Obstacle
    {
        public override bool BlocksCell => false;

        public override bool LocksFish(Fish fish) => OnBoard && Count > 0;
    }
}
