using Cinema.Core;
using NUnit.Framework;

namespace Cinema.Tests.EditMode
{
    public class LocTableTests
    {
        [Test]
        public void Parse_HandlesQuotedCommas()
        {
            var table = LocTable.Parse("key,tr,en\nmsg.a,\"Merhaba, dünya\",\"Hello, world\"\n");
            Assert.AreEqual("Merhaba, dünya", table.Get("msg.a", "tr"));
            Assert.AreEqual("Hello, world", table.Get("msg.a", "en"));
        }

        [Test]
        public void Parse_HandlesEscapedQuotesNewlinesCrlfAndBom()
        {
            var table = LocTable.Parse("\uFEFFkey,tr,en\r\nmsg.a,\"Dedi ki \"\"hi\"\"\",\"Two\nlines\"\r\n\r\nmsg.b,b,b\r\n");
            Assert.AreEqual("Dedi ki \"hi\"", table.Get("msg.a", "tr"));
            Assert.AreEqual("Two\nlines", table.Get("msg.a", "en"));
            Assert.AreEqual("b", table.Get("msg.b", "en"));
            Assert.AreEqual(2, table.Keys.Count);
        }

        [Test]
        public void Get_MissingKeyOrLanguageOrEmptyCell_ReturnsHashKey()
        {
            var table = LocTable.Parse("key,tr,en\nmsg.a,var,\n");
            Assert.AreEqual("#msg.zzz", table.Get("msg.zzz", "tr"));
            Assert.AreEqual("#msg.a", table.Get("msg.a", "en"));
            Assert.AreEqual("#msg.a", table.Get("msg.a", "de"));
            Assert.IsTrue(table.Has("msg.a"));
            Assert.IsFalse(table.Has("msg.zzz"));
        }

        [Test]
        public void Parse_ShortRowsAndDuplicateKeys_LastWinsAndNeverThrows()
        {
            var table = LocTable.Parse("key,tr,en\nmsg.a,bir\nmsg.b,x,y\nmsg.b,z,w");
            Assert.AreEqual("bir", table.Get("msg.a", "tr"));
            Assert.AreEqual("#msg.a", table.Get("msg.a", "en"));
            Assert.AreEqual("w", table.Get("msg.b", "en"));
        }

        [Test]
        public void Parse_Empty_GivesEmptyTable()
        {
            Assert.AreEqual(0, LocTable.Parse("").Keys.Count);
            Assert.AreEqual("#x", LocTable.Parse("").Get("x", "tr"));
        }
    }
}
