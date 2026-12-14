using System.Collections.Generic;
using UnityEngine;

namespace Cinema.Game
{
    public class SeatMap : MonoBehaviour
    {
        private Seat[] seats;
        private Customer[] owners;

        private void Awake()
        {
            seats = GetComponent<SceneLayout>().Seats;
            owners = new Customer[seats.Length];
        }

        public bool TryReserve(Customer customer, out Seat seat)
        {
            seat = null;
            if (customer == null) return false;
            int free = -1;
            for (int i = 0; i < seats.Length; i++)
            {
                if (owners[i] == customer)
                {
                    seat = seats[i];
                    return true;
                }
                if (free < 0 && owners[i] == null && !seats[i].Occupied) free = i;
            }
            if (free < 0) return false;
            owners[free] = customer;
            seat = seats[free];
            return true;
        }

        internal void Release(Customer customer)
        {
            for (int i = 0; i < seats.Length; i++)
            {
                if (owners[i] != customer) continue;
                seats[i].Occupied = false;
                owners[i] = null;
                return;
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
