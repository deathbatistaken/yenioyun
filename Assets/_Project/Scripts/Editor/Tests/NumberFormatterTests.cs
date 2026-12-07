#if UNITY_EDITOR
using NUnit.Framework;
using GardenArcade.Core;

namespace GardenArcade.Tests
{
    [TestFixture]
    public class NumberFormatterTests
    {
        [Test]
        public void FormatShort_BelowThousand_ReturnsExactInteger()
        {
            Assert.AreEqual("50", NumberFormatter.FormatShort(50));
            Assert.AreEqual("999", NumberFormatter.FormatShort(999));
        }

        [Test]
        public void FormatShort_ExactThousands_ReturnsKWithoutDecimals()
        {
            Assert.AreEqual("1K", NumberFormatter.FormatShort(1000));
            Assert.AreEqual("10K", NumberFormatter.FormatShort(10000));
        }

        [Test]
        public void FormatShort_TruncatesDownward_DoesNotRoundUp()
        {
            // 1999 sayısının 2K'ya yuvarlanmayıp 1.9K olarak aşağı kırpıldığını doğrular
            Assert.AreEqual("1.9K", NumberFormatter.FormatShort(1999));
            Assert.AreEqual("1.2K", NumberFormatter.FormatShort(1250));
        }

        [Test]
        public void FormatShort_MillionsBillionsTrillions_FormatsCorrectly()
        {
            Assert.AreEqual("1M", NumberFormatter.FormatShort(1000000));
            Assert.AreEqual("1.5M", NumberFormatter.FormatShort(1500000));
            Assert.AreEqual("1B", NumberFormatter.FormatShort(1000000000));
            Assert.AreEqual("2.4B", NumberFormatter.FormatShort(2400000000));
            Assert.AreEqual("1T", NumberFormatter.FormatShort(1000000000000));
        }

        [Test]
        public void FormatCash_PrependsDollarSign()
        {
            Assert.AreEqual("$50", NumberFormatter.FormatCash(50));
            Assert.AreEqual("$1.9K", NumberFormatter.FormatCash(1999));
            Assert.AreEqual("$1.5M", NumberFormatter.FormatCash(1500000));
        }
    }
}
#endif
