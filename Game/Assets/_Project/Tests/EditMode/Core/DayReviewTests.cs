using System;
using System.Linq;
using Cinema.Core;
using NUnit.Framework;

namespace Cinema.Tests.EditMode
{
    public class DayReviewTests
    {
        [Test]
        public void Review_SameCustomerTwice_KeepsFirstOnly()
        {
            var review = new DayReview();
            review.Add(1, 5, MoodReason.GotPopcorn);
            review.Add(1, 1, MoodReason.PhoneNearby);
            review.Add(2, 2, MoodReason.NoPopcorn);
            Assert.AreEqual(2, review.Count);
            Assert.AreEqual(3.5f, review.Average);
            Assert.IsFalse(review.PickComments(5, new Random(5)).Any(c => c.reason == MoodReason.PhoneNearby));
        }

        [Test]
        public void Review_Empty_AverageIs3()
        {
            var review = new DayReview();
            Assert.AreEqual(3, review.Average);
            Assert.AreEqual(0, review.Count);
            Assert.IsEmpty(review.PickComments(5, new Random(5)));
        }

        [Test]
        public void PickComments_PrefersDistinctReasons_AndNeverExceedsCount()
        {
            var review = new DayReview();
            for (int i = 0; i < 10; i++) review.Add(i, 4, MoodReason.FastTicket);
            review.Add(10, 1, MoodReason.PhoneNearby);
            review.Add(11, 3, MoodReason.DirtyHall);
            for (int seed = 0; seed < 30; seed++)
            {
                var comments = review.PickComments(3, new Random(seed));
                Assert.AreEqual(3, comments.Count);
                Assert.AreEqual(3, comments.Select(c => c.reason).Distinct().Count());
                Assert.AreEqual(12, review.PickComments(100, new Random(seed)).Count);
                Assert.IsEmpty(review.PickComments(0, new Random(seed)));
            }
            Assert.AreEqual(12, review.Count);
        }
    }
}
