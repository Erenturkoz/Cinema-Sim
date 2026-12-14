namespace Cinema.Core
{
    public class DayLedger
    {
        private readonly GameConfig config;
        public DayLedger(GameConfig config)
        {
            this.config = config;
            Expenses = config.DailyCost;
        }

        public int Sneakers { get; private set; }
        public void RecordSneaker() => Sneakers++;
        public int TicketIncome { get; private set; }
        public int PopcornIncome { get; private set; }
        public int Expenses { get; private set; }
        public int Profit => TicketIncome + PopcornIncome - Expenses;
        public void SellTicket() => TicketIncome += config.TicketPrice;
        public void RefundTicket() => TicketIncome -= config.TicketPrice;
        public void SellPopcorn() => PopcornIncome += config.PopcornPrice;
        public void FillBucket() => Expenses += config.BucketCost;
    }
}
