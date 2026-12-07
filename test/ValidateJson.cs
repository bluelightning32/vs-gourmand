using Delightful.StoryTest;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Gourmand.Test;

[TestClass]
public class ValidateJson {
  // This property is set by the test framework:
  // https://learn.microsoft.com/en-us/visualstudio/test/how-to-create-a-data-driven-unit-test?view=vs-2022#add-a-testcontext-to-the-test-class
  public TestContext TestContext { get; set; } = null!;

  [TestMethod]
  public void Validate() {
    int validated = 0;
    ServerOptions options = new();
    foreach (string resources in options.ResolvePaths()) {
      Assert.IsNotNull(resources);
      TestContext.WriteLine($"Json path: {resources}");
      foreach (string file in Directory.EnumerateFiles(
                   resources, "*.json", SearchOption.AllDirectories)) {
        try {
          using StreamReader stream = File.OpenText(file);
          using JsonTextReader reader = new(stream);
          JToken.ReadFrom(reader);
          string remaining = stream.ReadToEnd();
          Assert.AreEqual("", remaining, $"Extra text at the end of {file}");
        } catch (JsonException ex) {
          Assert.Fail($"Validation failed for JSON file: {file}\n{ex}");
        }

        ++validated;
      }
    }

    // Note, to run this test from the command line and see the log messages,
    // run:
    // dotnet test -c Debug --logger:"console;verbosity=detailed"
    TestContext.WriteLine($"Validated {validated} files");
  }
}
