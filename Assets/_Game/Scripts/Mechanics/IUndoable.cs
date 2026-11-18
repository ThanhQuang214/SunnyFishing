namespace SunnyFishing
{
    /// <summary>Thứ có trạng thái cần hoàn tác: LevelSession chụp Save() trước mỗi nước, Load() khi hoàn tác.</summary>
    public interface IUndoable
    {
        object Save();
        void Load(object state);
    }
}
