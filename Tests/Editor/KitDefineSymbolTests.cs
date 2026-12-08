using NotificationsKit.Editor;
using NUnit.Framework;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace NotificationsKit.Tests
{
    public class KitDefineSymbolTests
    {
        private const string S = KitDefineSymbol.Symbol;

        [Test]
        public void Symbol_IsNotificationsKit() => Assert.AreEqual("NOTIFICATIONS_KIT", S);

        [Test]
        public void WithSymbol_AddsOnceAtTheEnd()
        {
            CollectionAssert.AreEqual(new[] { "A", "B", S }, KitDefineSymbol.WithSymbol(new[] { "A", "B" }, S, true));
            CollectionAssert.AreEqual(new[] { S, "A" }, KitDefineSymbol.WithSymbol(new[] { S, "A", S }, S, true));
            CollectionAssert.AreEqual(new[] { S }, KitDefineSymbol.WithSymbol(null, S, true));
        }

        // Moving the symbol to the end made Unity recompile forever beside another kit doing the same.
        [Test]
        public void WithSymbol_KeepsTheSymbolWhereItAlreadyIs()
        {
            var list = new[] { "A", S, "PLAYER_KIT" };
            CollectionAssert.AreEqual(list, KitDefineSymbol.WithSymbol(list, S, true));
        }

        [Test]
        public void WithSymbol_Removes()
        {
            CollectionAssert.AreEqual(new[] { "A", "B" }, KitDefineSymbol.WithSymbol(new[] { "A", S, "B" }, S, false));
            CollectionAssert.IsEmpty(KitDefineSymbol.WithSymbol(new[] { S }, S, false));
        }

        [Test]
        public void WithSymbol_LeavesOthersAloneButTidy()
        {
            var result = KitDefineSymbol.WithSymbol(new[] { " ADS_IAP_KIT ", "", null, "PLAYER_KIT", "ADS_IAP_KIT", "NOTIFICATIONS_KIT_OLD" }, S, false);
            CollectionAssert.AreEqual(new[] { "ADS_IAP_KIT", "PLAYER_KIT", "NOTIFICATIONS_KIT_OLD" }, result);
        }

        [Test]
        public void PackageName_MatchesPackageJson()
        {
            var package = PackageInfo.FindForAssembly(typeof(KitDefineSymbol).Assembly);
            Assert.IsNotNull(package, "The kit's Editor assembly is not inside a package.");
            Assert.AreEqual(package.name, KitDefineSymbol.PackageName);
        }
    }
}
