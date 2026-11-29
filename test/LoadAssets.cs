using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Server;
using Vintagestory.Server;

using Real = Gourmand;

namespace Gourmand.Test;

[TestClass]
public class LoadAssets {
  // This property is set by the test framework:
  // https://learn.microsoft.com/en-us/visualstudio/test/how-to-create-a-data-driven-unit-test?view=vs-2022#add-a-testcontext-to-the-test-class
  public TestContext TestContext { get; set; } = null!;
  public static ServerMain Server { get; private set; } = null;

  public static ICoreServerAPI ServerApi => (ICoreServerAPI)Server.Api;

  [AssemblyInitialize()]
  public static void AssemblyInitialize(TestContext _) {
    Dictionary<AssetCategory, HashSet<string>> allow =
        new() { [AssetCategory.itemtypes] =
                    [
                      "fruit.json", "firestarter.json", "fishfillet.json",
                      "tongs.json", "vegetable.json",
                      // Allow meatystew.topping to be loaded to prevent a
                      // Gourmand warning during the unit tests.
                      "jamhoneyportion.json", "honeyportion.json",
                      // Allow meatystew.egg-base to be loaded to prevent
                      // a Gourmand warning during the unit tests.
                      "egg.json"
                    ],
                [AssetCategory.blocktypes] =
                    ["bowl-meal.json", "egg.json", "mushroom.json", "pie.json"],
                [AssetCategory.recipes] =
                    ["leather.json", "meatystew.json", "vegetablestew.json"] };
    Server = Util.ServerApiWithAssets.Create(allow);
  }

  [AssemblyCleanup()]
  public static void AssemblyCleanup() { Server?.Dispose(); }

  public static Item GetItem(string domain, string code) {
    return Server.World.GetItem(new AssetLocation(domain, code));
  }

  public static Block GetBlock(string domain, string code) {
    return Server.World.GetBlock(new AssetLocation(domain, code));
  }

  [TestMethod]
  public void PineappleLoaded() {
    Item pineapple =
        Server.World.GetItem(new AssetLocation("game:fruit-pineapple"));
    Assert.IsNotNull(pineapple);
    Assert.AreEqual(EnumFoodCategory.Fruit,
                    pineapple.NutritionProps.FoodCategory);
  }

  [TestMethod]
  public void FishLoaded() {
    Item fishRaw = Server.World.GetItem(new AssetLocation("game:fish-raw"));
    Assert.IsNotNull(fishRaw);
    Item fishCooked =
        Server.World.GetItem(new AssetLocation("game:fish-cooked"));
    Assert.IsNotNull(fishCooked);
    Assert.AreEqual(EnumFoodCategory.Protein,
                    fishCooked.NutritionProps.FoodCategory);
  }

  [TestMethod]
  public void EggChickenItemLoaded() {
    Item egg = Server.World.GetItem(new AssetLocation("game:egg-chicken-raw"));
    Assert.IsNotNull(egg);
  }

  [TestMethod]
  public void HoneyPortionLoaded() {
    Item item = Server.World.GetItem(new AssetLocation("game:honeyportion"));
    Assert.IsNotNull(item);
  }

  public static void AssertCategoriesEqual(
      IEnumerable<KeyValuePair<AssetLocation, IAttribute[]>> expected,
      IEnumerable<KeyValuePair<AssetLocation, IAttribute[]>> actual) {
    Assert.AreSequenceEqual(
        expected
            .Select<KeyValuePair<AssetLocation, IAttribute[]>,
                    KeyValuePair<AssetLocation, Real.CategoryValue>>(
                (p) => new(p.Key, new(1, [..p.Value])))
            .ToList(),
        [..actual.Select<KeyValuePair<AssetLocation, IAttribute[]>,
                         KeyValuePair<AssetLocation, Real.CategoryValue>>(
            (p) => new(p.Key, new(1, [..p.Value])))],
        Microsoft.VisualStudio.TestTools.UnitTesting.SequenceOrder.InAnyOrder);
  }

  public static void AssertCategoriesEqual(
      IEnumerable<KeyValuePair<AssetLocation, IAttribute>> expected,
      IEnumerable<KeyValuePair<AssetLocation, IAttribute[]>> actual) {
    AssertCategoriesEqual(
        expected.Select((p) => new KeyValuePair<AssetLocation, IAttribute[]>(
                            p.Key, [p.Value])),
        actual);
  }
}
