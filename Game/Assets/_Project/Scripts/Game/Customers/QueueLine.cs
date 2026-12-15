using System.Collections.Generic;
using UnityEngine;

namespace Cinema.Game
{
    public class QueueLine
    {
        private readonly Transform[] slots;
        private readonly List<Customer> line = new List<Customer>();
        private readonly List<Customer> waiting = new List<Customer>();

        public QueueLine(Transform[] slots) { this.slots = slots; }
        public Customer Front => line.Count == 0 ? null : line[0];
        public bool FrontReady => Front != null && Front.Mover.Arrived;
        public int Count => line.Count;
        public int WaitingCount => waiting.Count;
        public bool Full => line.Count == slots.Length;

        public bool TryJoin(Customer customer)
        {
            if (customer == null || line.Contains(customer) || waiting.Contains(customer)) return false;
            if (Full)
            {
                waiting.Add(customer);
                MoveBehindLine(waiting.Count - 1);
                return false;
            }
            line.Add(customer);
            customer.TakeSlot(this, slots[line.Count - 1].position);
            return true;
        }

        public void Remove(Customer customer)
        {
            customer.RemovedFromQueue(this);
            int index = line.IndexOf(customer);
            if (index < 0)
            {
                int extra = waiting.IndexOf(customer);
                if (extra < 0) return;
                waiting.RemoveAt(extra);
                for (int i = extra; i < waiting.Count; i++) MoveBehindLine(i);
                return;
            }

            line.RemoveAt(index);
            // The served customer stands at the counter for the take animation. Walking into that
            // person stalls the whole line until the repath rule, so everyone steps up together after it.
            float wait = customer.Mover.Waiting ? CinemaGame.Instance.Config.CustomerTakeSeconds : 0;
            for (int i = index; i < line.Count; i++)
            {
                bool standing = line[i].Mover.Arrived;
                line[i].Mover.MoveTo(slots[i].position);
                if (standing && wait > 0) line[i].Mover.Wait(wait);
            }
            if (waiting.Count == 0) return;
            Customer next = waiting[0];
            waiting.RemoveAt(0);
            TryJoin(next);
            for (int i = 0; i < waiting.Count; i++) MoveBehindLine(i);
        }

        private void MoveBehindLine(int index)
        {
            // The south wall is just behind the rail. Bend the overflow along it.
            Vector3 last = slots[slots.Length - 1].position;
            Vector3 step = last - slots[slots.Length - 2].position;
            Vector3 across = new Vector3(-step.z, 0, step.x);
            int column = index % slots.Length;
            int row = index / slots.Length;
            if (row % 2 != 0) column = slots.Length - 1 - column;
            waiting[index].Mover.MoveTo(last + step * (1 - row) + across * (column + 2));
        }
    }
}
