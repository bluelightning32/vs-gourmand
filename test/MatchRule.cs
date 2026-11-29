using Gourmand.Collectibles;

using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Server;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

namespace Gourmand.Test;

using Real = Gourmand;

[TestClass]
public class MatchRule {
  private static readonly Real.Collectibles.MatchResolver Resolver;

  static MatchRule() {
    Resolver = new(LoadAssets.Server.World, LoadAssets.Server.Api.Logger);

    const string rulesJson = @"
    [
      {
        code : {
          match: ""game:bowl-*-meal"",
          type: ""block"",
          outputs: [ ""edible-meal-container"" ]
        }
      },
      {
        code : {
          match: ""game:fish-raw"",
          type: ""item"",
          outputs: [ ""meal-protein-base"" ]
        }
      },
      {
        code : {
          match: ""game:fish-cured"",
          type: ""item"",
          outputs: [ ""meal-protein-base"" ]
        }
      },
      {
        code : {
          match: ""game:fruit-*"",
          type: ""item"",
          outputs: [ ""meal-fruit"" ]
        }
      },
    ]";
    List<Real.Collectibles.MatchRule> rules =
        JsonUtil.ToObject<List<Real.Collectibles.MatchRule>>(rulesJson,
                                                             "gourmand");

    Resolver.Load(rules);
  }

  [TestMethod]
  public void IsMatchCategory() {
    const string json = @"
    {
      category: {
        input: ""edible-meal-container""
      },
    }
    ";
    Real.MatchRule rule =
        JsonObject.FromJson(json).AsObject<Real.MatchRule>(null, "gourmand");
    Block bowl = LoadAssets.GetBlock("game", "bowl-blue-meal");
    Assert.IsNotNull(bowl);
    Assert.IsTrue(
        rule.IsMatch(Resolver.Resolver, Resolver.CatDict, new ItemStack(bowl)));

    Item pineapple = LoadAssets.GetItem("game", "fruit-pineapple");
    Assert.IsFalse(rule.IsMatch(Resolver.Resolver, Resolver.CatDict,
                                new ItemStack(pineapple)));
  }

  [TestMethod]
  public void IsMatchAttribute() {
    const string json = @"
    {
      attributes: [
        {
          path: [ ""recipeCode"" ],
        },
      ]
    }
    ";
    Real.MatchRule rule =
        JsonObject.FromJson(json).AsObject<Real.MatchRule>(null, "gourmand");
    Block bowl = LoadAssets.GetBlock("game", "bowl-blue-meal");
    Assert.IsNotNull(bowl);

    Assert.IsFalse(
        rule.IsMatch(Resolver.Resolver, Resolver.CatDict, new ItemStack(bowl)));

    ItemStack meal = new(bowl);
    meal.Attributes["recipeCode"] = new StringAttribute("meatystew");
    Assert.IsTrue(rule.IsMatch(Resolver.Resolver, Resolver.CatDict, meal));
  }

  [TestMethod]
  public void IsMatchContents() {
    const string json = @"
    {
      category: {
        input: ""edible-meal-container""
      },
      attributes: [
        {
          path: [ ""recipeCode"" ],
        },
      ],
      contents: [
        {
          min: 2,
          max: 2,
          categories: [
            {
              input: ""meal-protein-base"",
            },
          ]
        },
        {
          min: 0,
          max: 1,
          categories: [
            {
              input: ""meal-fruit"",
            },
          ]
        },
      ]
    }
    ";
    Real.MatchRule rule =
        JsonObject.FromJson(json).AsObject<Real.MatchRule>(null, "gourmand");
    Block bowl = LoadAssets.GetBlock("game", "bowl-blue-meal");
    Assert.IsNotNull(bowl);
    ItemStack meal = new(bowl);
    meal.Attributes["recipeCode"] = new StringAttribute("meatystew");
    Item fishRaw = LoadAssets.GetItem("game", "fish-raw");
    Item pineapple = LoadAssets.GetItem("game", "fruit-pineapple");

    // Not a match without contents
    Assert.IsFalse(rule.IsMatch(Resolver.Resolver, Resolver.CatDict, meal));

    Real.ContentBuilder.SetContents(Resolver.Resolver, meal, [
      new(fishRaw),
      new(fishRaw),
      new(pineapple),
    ]);
    Assert.IsTrue(rule.IsMatch(Resolver.Resolver, Resolver.CatDict, meal));

    // Not a match with too much fruit.
    Real.ContentBuilder.SetContents(Resolver.Resolver, meal, [
      new(fishRaw),
      new(fishRaw),
      new(pineapple),
      new(pineapple),
    ]);
    Assert.IsFalse(rule.IsMatch(Resolver.Resolver, Resolver.CatDict, meal));
  }

  [TestMethod]
  public void EnumerateMatches() {
    List<CollectibleObject> allBowls =
        [..Resolver.CatDict.EnumerateMatches("gourmand:edible-meal-container")];
    Assert.IsTrue(allBowls.All(c => c.Code.BeginsWith("game", "bowl-")));
    Assert.IsGreaterThan(1, allBowls.Count);

    const string json = @"
    {
      category: {
        input: ""edible-meal-container""
      },
      attributes: [
        {
          path: [ ""recipeCode"" ],
          enumerateValues: [ ""meatystew"", ""vegetablestew"" ]
        },
      ]
    }
    ";
    Real.MatchRule rule =
        JsonObject.FromJson(json).AsObject<Real.MatchRule>(null, "gourmand");
    Block bowl = LoadAssets.GetBlock("game", "bowl-blue-meal");
    Assert.IsNotNull(bowl);
    List<ItemStack> matches =
        [..rule.EnumerateMatches(Resolver.Resolver, Resolver.CatDict)];
    Assert.IsTrue(matches.All(s => allBowls.Contains(s.Collectible)));
    foreach (ItemStack s in matches) {
      Assert.IsTrue(new string[] { "meatystew", "vegetablestew" }.Contains(
          s.Attributes["recipeCode"].GetValue()));
    }
  }

  [TestMethod]
  public void EnumerateMatchesContents() {
    const string json = @"
    {
      category: {
        input: ""edible-meal-container""
      },
      attributes: [
        {
          path: [ ""recipeCode"" ],
          enumerateValues: [ ""meatystew"" ]
        },
      ],
      contents: [
        {
          min: 2,
          max: 2,
          categories: [
            {
              input: ""meal-protein-base"",
            },
          ],
          enumerateMax: 1
        },
        {
          min: 0,
          max: 1,
          categories: [
            {
              input: ""meal-fruit"",
            },
          ],
          enumerateMax: 20
        },
      ]
    }
    ";
    Real.MatchRule rule =
        JsonObject.FromJson(json).AsObject<Real.MatchRule>(null, "gourmand");
    Item pineapple = LoadAssets.GetItem("game", "fruit-pineapple");

    List<ItemStack> matches =
        [..rule.EnumerateMatches(Resolver.Resolver, Resolver.CatDict)];
    Assert.IsTrue(matches.Select(s => s.Collectible)
                      .All(c => c.Code.Path.StartsWith("bowl-") &&
                                c.Code.Path.EndsWith("-meal")));
    Assert.IsTrue(
        matches.Select(s => (string)s.Attributes["recipeCode"].GetValue())
            .All(r => r == "meatystew"));
    List<List<CollectibleObject>> matchContents = [..matches.Select(
        s => Real.ContentBuilder.GetContents(Resolver.Resolver, s)
                 .Select(s => s.Collectible)
                 .ToList())];
    Assert.Contains(c => c.Contains(pineapple), matchContents);
    Assert.IsTrue(matchContents.All(c => c.Count >= 2 && c.Count <= 3));
    Assert.Contains(c => c.Count == 2, matchContents);
  }

  [TestMethod]
  public void EnumerateMatchesMinContentsSlots() {
    const string json = @"
    {
      category: {
        input: ""edible-meal-container""
      },
      attributes: [
        {
          path: [ ""recipeCode"" ],
          enumerateValues: [ ""meatystew"" ]
        },
      ],
      contentsMinSlots: 6,
      contents: [
        {
          slotBegin: 0,
          slotEnd: 6,
          min: 2,
          max: 2,
          categories: [
            {
              input: ""meal-protein-base"",
            },
          ],
          enumerateMax: 1
        },
      ]
    }
    ";
    Real.MatchRule rule =
        JsonObject.FromJson(json).AsObject<Real.MatchRule>(null, "gourmand");
    Block bowl = LoadAssets.GetBlock("game", "bowl-blue-meal");
    Assert.IsNotNull(bowl);

    List<ItemStack> matches =
        [..rule.EnumerateMatches(Resolver.Resolver, Resolver.CatDict)];
    Assert.IsNotEmpty(matches);
    Assert.IsTrue(matches.Select(s => s.Collectible)
                      .All(c => c.Code.Path.StartsWith("bowl-") &&
                                c.Code.Path.EndsWith("-meal")));

    List<List<ItemStack>> matchContents = [..matches.Select(
        s => Real.ContentBuilder.GetContents(Resolver.Resolver, s).ToList())];
    Assert.IsTrue(matchContents.All(c => c.Count == 6));
  }

  [TestMethod]
  public void OutputCategories() {
    const string json = @"
    {
      category: {
        input: ""edible-meal-container"",
        outputs: [ ""category-output"" ]
      },
      attributes: [
        {
          path: [ ""recipeCode"" ],
          outputs: [ ""attribute-output1"" ]
        },
        {
          path: [ ""recipeCode"" ],
          outputs: [ ""attribute-output2"" ]
        }
      ],
      contents: [
        {
          min: 2,
          max: 2,
          categories: [
            {
              input: ""meal-protein-base"",
              outputs: [ ""content-output1"" ]
            },
          ],
          enumerateMax: 1,
          countOutputs: [ ""content-count-output1"" ]
        },
        {
          min: 0,
          max: 1,
          categories: [
            {
              input: ""meal-fruit"",
              outputs: [ ""content-output2"" ]
            },
          ],
          enumerateMax: 20,
          countOutputs: [ ""content-count-output2"" ]
        },
      ],
      deletes: [ ""rule-delete"" ],
      outputs: {
        ""rule-output"": [1]
      }
    }
    ";
    Real.MatchRule rule =
        JsonObject.FromJson(json).AsObject<Real.MatchRule>(null, "gourmand");
    Assert.AreSequenceEqual(
        [
          new("gourmand", "category-output"),
          new("gourmand", "attribute-output1"),
          new("gourmand", "attribute-output2"),
          new("gourmand", "content-output1"),
          new("gourmand", "content-output2"),
          new("gourmand", "content-count-output1"),
          new("gourmand", "content-count-output2"),
          new("gourmand", "rule-delete"),
          new("gourmand", "rule-output"),
        ],
        rule.OutputCategories.ToList(),
        Microsoft.VisualStudio.TestTools.UnitTesting.SequenceOrder.InAnyOrder);
  }

  [TestMethod]
  public void GetValueContents() {
    const string json = @"
    {
      category: {
        input: ""edible-meal-container"",
      },
      attributes: [
        {
          path: [ ""recipeCode"" ],
          enumerateValues: [ ""meatystew"" ]
        },
      ],
      contents: [
        {
          min: 2,
          max: 2,
          categories: [
            {
              input: ""meal-protein-base"",
              distinctMax: 1,
              distinctOutputs: [ ""contains-meal-protein-base"" ]
            },
          ],
          enumerateMax: 1,
        },
        {
          min: 0,
          max: 1,
          categories: [
            {
              input: ""meal-fruit"",
              outputs: [ ""contains-meal-fruit"" ]
            },
          ],
          enumerateMax: 20,
        },
      ],
    }
    ";
    Real.MatchRule rule =
        JsonObject.FromJson(json).AsObject<Real.MatchRule>(null, "gourmand");
    Block bowl = LoadAssets.GetBlock("game", "bowl-blue-meal");
    Assert.IsNotNull(bowl);
    ItemStack meal = new(bowl);
    meal.Attributes["recipeCode"] = new StringAttribute("meatystew");
    Item fishRaw = LoadAssets.GetItem("game", "fish-raw");
    Item pineapple = LoadAssets.GetItem("game", "fruit-pineapple");

    Real.ContentBuilder.SetContents(Resolver.Resolver, meal, [
      new(fishRaw),
      new(fishRaw),
    ]);
    Assert.IsTrue(Real.CategoryValue.ValuesEqual(
        [new StringAttribute(fishRaw.Code.ToString())],
        rule.GetValue(
            Resolver.Resolver, Resolver.CatDict,
            new AssetLocation("gourmand", "contains-meal-protein-base"),
            meal)));
    Assert.IsTrue(Real.CategoryValue.ValuesEqual(
        [], rule.GetValue(Resolver.Resolver, Resolver.CatDict,
                          new AssetLocation("gourmand", "contains-meal-fruit"),
                          meal)));

    Real.ContentBuilder.SetContents(Resolver.Resolver, meal, [
      new(fishRaw),
      new(fishRaw),
      new(pineapple),
    ]);
    Assert.IsTrue(Real.CategoryValue.ValuesEqual(
        [new StringAttribute(fishRaw.Code.ToString())],
        rule.GetValue(
            Resolver.Resolver, Resolver.CatDict,
            new AssetLocation("gourmand", "contains-meal-protein-base"),
            meal)));
    Assert.IsTrue(Real.CategoryValue.ValuesEqual(
        [new StringAttribute(pineapple.Code.ToString())],
        rule.GetValue(Resolver.Resolver, Resolver.CatDict,
                      new AssetLocation("gourmand", "contains-meal-fruit"),
                      meal)));
  }

  [TestMethod]
  public void GetValueOutputs() {
    const string json = @"
    {
      category: {
        input: ""edible-meal-container"",
      },
      outputs: {
        ""edible"": [ 1 ]
      }
    }
    ";
    Real.MatchRule rule =
        JsonObject.FromJson(json).AsObject<Real.MatchRule>(null, "gourmand");
    Block bowl = LoadAssets.GetBlock("game", "bowl-blue-meal");
    Assert.IsNotNull(bowl);
    ItemStack meal = new(bowl);

    Assert.IsTrue(Real.CategoryValue.ValuesEqual(
        [new LongAttribute(1)],
        rule.GetValue(Resolver.Resolver, Resolver.CatDict,
                      new AssetLocation("gourmand", "edible"), meal)));
  }

  [TestMethod]
  public void ResolveImports() {
    const string json = @"
    {
      category: {
        input: ""edible-meal-container"",
      },
      importRecipe: ""meatystew""
    }
    ";
    Real.MatchRule rule =
        JsonObject.FromJson(json).AsObject<Real.MatchRule>(null, "gourmand");
    Dictionary<string, List<CookingRecipe>> cooking =
        CookingIngredientCondition.GetRecipeDict(
            LoadAssets.Server.Api.ModLoader,
            LoadAssets.Server.Api as ICoreServerAPI,
            LoadAssets.Server.Api.Logger);
    List<string> implicits =
        rule.ResolveImports(cooking, LoadAssets.Server.Api.Logger);

    Assert.Contains("protein-base", implicits);
  }

  [TestMethod]
  public void ResolveImportsMissingRecipe() {
    const string json = @"
    {
      category: {
        input: ""edible-meal-container"",
      },
      importRecipe: ""nonexistent""
    }
    ";
    Real.MatchRule rule =
        JsonObject.FromJson(json).AsObject<Real.MatchRule>(null, "gourmand");
    Dictionary<string, List<CookingRecipe>> cooking =
        CookingIngredientCondition.GetRecipeDict(
            LoadAssets.Server.Api.ModLoader,
            LoadAssets.Server.Api as ICoreServerAPI,
            LoadAssets.Server.Api.Logger);
    List<string> implicits =
        rule.ResolveImports(cooking, LoadAssets.Server.Api.Logger);
    Assert.IsEmpty(implicits);

    Block bowl = LoadAssets.GetBlock("game", "bowl-blue-meal");
    Assert.IsNotNull(bowl);
    ItemStack meal = new(bowl);
    meal.Attributes["recipeCode"] = new StringAttribute("meatystew");
    // The rule should not match anything, because its recipe is missing.
    Assert.IsFalse(
        rule.IsMatch(Resolver.Resolver, Resolver.CatDict, new ItemStack(bowl)));

    Assert.IsEmpty(rule.EnumerateMatches(Resolver.Resolver, Resolver.CatDict));
  }
}
