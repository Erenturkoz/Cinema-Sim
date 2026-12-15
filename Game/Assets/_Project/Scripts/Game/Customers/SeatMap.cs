using System.Collections.Generic;
using UnityEngine;

namespace Cinema.Game
{
    public class SeatMap : MonoBehaviour
    {
        private Seat[] seats;
        private Customer[] owners;
        public Cinema.Core.TicketSales Sales { get; private set; }
        public int IndexOf(Seat seat) => System.Array.IndexOf(seats, seat);
        public bool IsSold(Seat seat) => Sales.IsSold(IndexOf(seat));

        private void Awake()
        {
            seats = GetComponent<SceneLayout>().Seats;
            owners = new Customer[seats.Length];
            Sales = new Cinema.Core.TicketSales(seats.Length);
        }

        internal int FreeCount()
        {
            int free = 0;
            for (int i = 0; i < seats.Length; i++)
                if (owners[i] == null && !seats[i].Occupied) free++;
            return free;
        }

        public bool TryReserve(Customer customer, out Seat seat)
        {
            seat = null;
            if (customer == null) return false;
            int index = Sales.Hold(customer.Id, CinemaGame.Instance.Random);
            if (index < 0) return false;
            owners[index] = customer;
            seat = seats[index];
            return true;
        }
        internal void Release(Customer customer)
        {
            Sales.Release(customer.Id);
            for (int i = 0; i < seats.Length; i++)
            {
                if (owners[i] != customer) continue;
                seats[i].Occupied = false;
                owners[i] = null;
                return;
            }
        }

        // Reuse a buffer with capacity for all seats to avoid List growth in per-frame callers.
        public void CollectSeated(List<Customer> into)
        {
            into.Clear();
            for (int i = 0; i < seats.Length; i++)
                if (seats[i].Occupied && owners[i] != null) into.Add(owners[i]);
        }

        public void CollectNear(Vector3 point, float meters, List<Customer> into)
        {
            into.Clear();
            for (int i = 0; i < seats.Length; i++)
            {
                Customer customer = owners[i];
                if (seats[i].Occupied && customer != null && Vector3.Distance(point, customer.transform.position) <= meters)
                    into.Add(customer);
            }
        }

        public IEnumerable<Customer> Seated
        {
            get
            {
                for (int i = 0; i < seats.Length; i++)
                    if (seats[i].Occupied && owners[i] != null) yield return owners[i];
            }
        }

        public IEnumerable<Customer> Near(Vector3 point, float meters)
        {
            foreach (var customer in Seated)
                if (Vector3.Distance(point, customer.transform.position) <= meters) yield return customer;
        }
    }
}
