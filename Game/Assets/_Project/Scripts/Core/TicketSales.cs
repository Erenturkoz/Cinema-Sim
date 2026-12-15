using System;
namespace Cinema.Core
{
    public enum TicketSaleResult { Sold, WrongSeat, AlreadySold, NoCustomer, InvalidSeat, Busy }

    /// <summary>Shared seat ownership and sale rules. Customer IDs are positive and seats are zero based.</summary>
    public sealed class TicketSales
    {
        private readonly int[] owners;
        private readonly bool[] sold;
        public int SoldCount { get; private set; }
        public int Revision { get; private set; }
        public int Capacity => owners.Length;
        public TicketSales(int capacity)
        {
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            owners = new int[capacity]; sold = new bool[capacity];
        }
        public int SeatFor(int customer)
        {
            if (customer <= 0) return -1;
            return Array.IndexOf(owners, customer);
        }
        public int Hold(int customer, Random random)
        {
            if (customer <= 0) throw new ArgumentOutOfRangeException(nameof(customer));
            int existing = SeatFor(customer); if (existing >= 0) return existing;
            int count = 0;
            foreach (int owner in owners) if (owner == 0) count++;
            if (count == 0) return -1;
            int choice = random.Next(count);
            for (int i = 0; i < owners.Length; i++)
                if (owners[i] == 0 && choice-- == 0) { owners[i] = customer; return i; }
            return -1;
        }
        public bool IsSold(int seat) => seat >= 0 && seat < sold.Length && sold[seat];
        public bool IsFree(int seat) => seat >= 0 && seat < owners.Length && owners[seat] == 0;
        public TicketSaleResult Assess(int customer, int seat)
        {
            if (seat < 0 || seat >= owners.Length) return TicketSaleResult.InvalidSeat;
            if (sold[seat]) return TicketSaleResult.AlreadySold;
            int held = SeatFor(customer);
            if (held < 0) return TicketSaleResult.NoCustomer;
            return held == seat ? TicketSaleResult.Sold : TicketSaleResult.WrongSeat;
        }
        public TicketSaleResult TrySell(int customer, int seat)
        {
            var result = Assess(customer, seat);
            if (result == TicketSaleResult.Sold) { sold[seat] = true; SoldCount++; Revision++; }
            return result;
        }
        public void Release(int customer)
        {
            int seat = SeatFor(customer); if (seat < 0) return;
            if (sold[seat]) SoldCount--;
            sold[seat] = false; owners[seat] = 0; Revision++;
        }
    }
}
