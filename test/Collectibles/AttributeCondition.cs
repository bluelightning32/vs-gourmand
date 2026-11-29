using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace Gourmand.Test.Collectibles;

using Real = Gourmand.Collectibles;

[TestClass]
public class AttributeCondition {
  private readonly Real.MatchResolver _resolver;

  public AttributeCondition() {
    _resolver = new(LoadAssets.Server.World, LoadAssets.Server.Api.Logger);
  }

  [TestMethod]
  public void JsonParseMissingOptionals() {
    const string json = @"
    {
      path: [],
    }
    ";
    Real.AttributeCondition cond =
        JsonObject.FromJson(json).AsObject<Real.AttributeCondition>(null,
                                                                    "gourmand");
    Assert.AreSequenceEqual(Array.Empty<AssetLocation>(), cond.Path);
    Assert.IsNull(cond.Value);
    Assert.AreSequenceEqual([], cond.Outputs);
  }

  [TestMethod]
  public void JsonParsePathRequired() {
    const string json = @"
    {
    }
    ";
    var ex = Assert.ThrowsExactly<Newtonsoft.Json.JsonSerializationException>(
        () => JsonObject.FromJson(json).AsObject<Real.AttributeCondition>(
            null, "gourmand"));
    Assert.Contains("Required property 'Path' not found in JSON", ex.Message);
  }

  [TestMethod]
  public void EnumerateMatchesEmptyValue() {
    const string json = @"
    {
      path: [""nutritionPropsWhenInMeal"", ""foodcategory""]
    }
    ";
    Real.AttributeCondition cond =
        JsonObject.FromJson(json).AsObject<Real.AttributeCondition>(null,
                                                                    "gourmand");
    List<CollectibleObject> matches = null;
    cond.EnumerateMatches(_resolver, ref matches);

    Assert.Contains(LoadAssets.GetItem("game", "fruit-pineapple"), matches);
    Assert.Contains(LoadAssets.GetItem("game", "fruit-blueberry"), matches);
    Assert.DoesNotContain(LoadAssets.GetItem("game", "firestarter"), matches);
  }

  [TestMethod]
  public void EnumerateMatchesStringValue() {
    const string json = @"
    {
      path: [""nutritionPropsWhenInMeal"", ""foodcategory""],
      value: ""Fruit""
    }
    ";
    Real.AttributeCondition cond =
        JsonObject.FromJson(json).AsObject<Real.AttributeCondition>(null,
                                                                    "gourmand");
    List<CollectibleObject> matches = null;
    cond.EnumerateMatches(_resolver, ref matches);

    Assert.Contains(LoadAssets.GetItem("game", "fruit-pineapple"), matches);
    Assert.DoesNotContain(LoadAssets.GetItem("game", "firestarter"), matches);
  }

  [TestMethod]
  public void EnumerateMatchesRefine() {
    const string json = @"
    {
      path: [""nutritionPropsWhenInMeal"", ""foodcategory""]
    }
    ";
    Real.AttributeCondition cond =
        JsonObject.FromJson(json).AsObject<Real.AttributeCondition>(null,
                                                                    "gourmand");
    List<CollectibleObject> matches = [
      LoadAssets.GetItem("game", "fruit-pineapple"),
      LoadAssets.GetItem("game", "firestarter")
    ];
    cond.EnumerateMatches(_resolver, ref matches);

    Assert.Contains(LoadAssets.GetItem("game", "fruit-pineapple"), matches);
    Assert.DoesNotContain(LoadAssets.GetItem("game", "fruit-blueberry"),
                          matches);
    Assert.DoesNotContain(LoadAssets.GetItem("game", "firestarter"), matches);
  }

  [TestMethod]
  public void GetCategoriesOutput2() {
    const string json = @"
    {
      path: [""nutritionPropsWhenInMeal"", ""foodcategory""],
      outputs: [""category1"", ""category2""]
    }
    ";
    Real.AttributeCondition cond =
        JsonObject.FromJson(json).AsObject<Real.AttributeCondition>(null,
                                                                    "gourmand");
    Dictionary<AssetLocation, IAttribute[]> categories =
        new(cond.GetCategories(_resolver.Resolver, _resolver.CatDict,
                               LoadAssets.GetItem("game", "fruit-pineapple")));
    LoadAssets.AssertCategoriesEqual(
        new Dictionary<AssetLocation, IAttribute> {
          { new AssetLocation("gourmand", "category1"),
            new StringAttribute("Fruit") },
          { new AssetLocation("gourmand", "category2"),
            new StringAttribute("Fruit") }
        },
        categories);
  }
}
