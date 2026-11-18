namespace SunnyFishing
{
    /// <summary>Một chỗ trong hàng chờ lên tàu: xô sẽ sinh (màu + sức chứa) hoặc một giỏ có sẵn.</summary>
    public readonly struct QueueEntry
    {
        public readonly FishColor Color;
        public readonly int Capacity;
        public readonly Basket Basket;

        public QueueEntry(FishColor color, int capacity)
        {
            Color = color;
            Capacity = capacity;
            Basket = null;
        }

        public QueueEntry(Basket basket)
        {
            Color = basket.Color;
            Capacity = 0;
            Basket = basket;
        }

        public bool IsBasket => Basket != null;

        /// <summary>Số cá xô sẽ cần (giỏ: 0).</summary>
        public int Demand => IsBasket ? Basket.Demand : Capacity;
        public int Supply => IsBasket ? Basket.Supply : 0;
        public int FishLeft => IsBasket ? Basket.FishLeft : 0;
    }
}
