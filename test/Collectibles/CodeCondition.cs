using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace Gourmand.Test.Collectibles;

using Real = Gourmand.Collectibles;

[TestClass]
public class CodeCondition {
  private readonly Real.MatchResolver _resolver;

  public CodeCondition() {
    _resolver = new(LoadAssets.Server.World, LoadAssets.Server.Api.Logger);
  }

  [TestMethod]
  public void JsonParseOutputOptional() {
    const string json = @"
    {
      match: ""fruit"",
      type: ""item""
    }
    ";
    Real.CodeCondition cond =
        JsonObject.FromJson(json).AsObject<Real.CodeCondition>(null,
                                                               "gourmand");
    Assert.IsEmpty(cond.Outputs);
    Assert.AreEqual(new AssetLocation("gourmand", "fruit"), cond.Match);
  }

  [TestMethod]
  public void JsonParseMatchRequired() {
    const string json = @"
    {
    }
    ";
    var ex = Assert.Throws<Newtonsoft.Json.JsonSerializationException>(
        () => JsonObject.FromJson(json).AsObject<Real.CodeCondition>(
            null, "gourmand"));
    Assert.Contains("Required property 'Match' not found in JSON", ex.Message);
  }

  [TestMethod]
  public void EnumerateMatchesExistingNull() {
    const string json = @"
    {
      match: ""game:fruit-*"", type: ""item""
    }
    ";
    Real.CodeCondition cond =
        JsonObject.FromJson(json).AsObject<Real.CodeCondition>(null,
                                                               "gourmand");
    List<CollectibleObject> matches = null;
    cond.EnumerateMatches(_resolver, ref matches);

    Assert.Contains(LoadAssets.GetItem("game", "fruit-pineapple"), matches);
    Assert.Contains(LoadAssets.GetItem("game", "fruit-blueberry"), matches);
    Assert.DoesNotContain(LoadAssets.GetItem("game", "firestarter"), matches);
  }

  [TestMethod]
  public void EnumerateMatchesExisting() {
    const string json = @"
    {
      match: ""game:fruit-*"", type: ""item""
    }
    ";
    Real.CodeCondition cond =
        JsonObject.FromJson(json).AsObject<Real.CodeCondition>(null,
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
  public void GetCategoriesOutputEmpty() {
    const string json = @"
    {
      match: ""game:fruit-*"", type: ""item""
    }
    ";
    Real.CodeCondition cond =
        JsonObject.FromJson(json).AsObject<Real.CodeCondition>(null,
                                                               "gourmand");
    Dictionary<AssetLocation, IAttribute[]> categories =
        new(cond.GetCategories(_resolver.Resolver, _resolver.CatDict,
                               LoadAssets.GetItem("game", "fruit-pineapple")));
    Assert.AreSequenceEqual(categories, []);
  }

  [TestMethod]
  public void GetCategoriesOutput2() {
    const string json = @"
    {
      match: ""game:fruit-*"", type: ""item"",
      outputs: [""category1"", ""category2""]
    }
    ";
    Real.CodeCondition cond =
        JsonObject.FromJson(json).AsObject<Real.CodeCondition>(null,
                                                               "gourmand");
    Dictionary<AssetLocation, IAttribute[]> categories =
        new(cond.GetCategories(_resolver.Resolver, _resolver.CatDict,
                               LoadAssets.GetItem("game", "fruit-pineapple")));
    LoadAssets.AssertCategoriesEqual(
        new Dictionary<AssetLocation, IAttribute> {
          { new AssetLocation("gourmand", "category1"),
            new StringAttribute("game:fruit-pineapple") },
          { new AssetLocation("gourmand", "category2"),
            new StringAttribute("game:fruit-pineapple") }
        },
        categories);
  }

  [TestMethod]
  public void Categories2() {
    const string json = @"
    {
      match: ""game:fruit-*"", type: ""item"",
      outputs: [""category1"", ""category2""]
    }
    ";
    Real.CodeCondition cond =
        JsonObject.FromJson(json).AsObject<Real.CodeCondition>(null,
                                                               "gourmand");
    Assert.AreSequenceEqual(
        new List<AssetLocation>() {
          new("gourmand", "category1"),
          new("gourmand", "category2"),
        },
        [..cond.Categories],
        Microsoft.VisualStudio.TestTools.UnitTesting.SequenceOrder.InAnyOrder);
  }

  [TestMethod]
  public void GetCategoriesTrimStartParts() {
    const string json = @"
    {
      match: ""game:fruit-*"", type: ""item"",
      trimstartparts: 1,
      outputs: [""category1""]
    }
    ";
    Real.CodeCondition cond =
        JsonObject.FromJson(json).AsObject<Real.CodeCondition>(null,
                                                               "gourmand");
    Dictionary<AssetLocation, IAttribute[]> categories =
        new(cond.GetCategories(_resolver.Resolver, _resolver.CatDict,
                               LoadAssets.GetItem("game", "fruit-pineapple")));
    LoadAssets.AssertCategoriesEqual(
        new Dictionary<AssetLocation, IAttribute> {
          { new AssetLocation("gourmand", "category1"),
            new StringAttribute("game:pineapple") },
        },
        categories);
  }
}
