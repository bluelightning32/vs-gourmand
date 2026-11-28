using System.Reflection;

using Mono.Cecil;

using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Common;
using Vintagestory.GameContent;
using Vintagestory.Server;

namespace Gourmand.Test;

public class FilterOrigin : IAssetOrigin {
  private readonly IAssetOrigin _original;
  private readonly Dictionary<AssetCategory, HashSet<string>> _allow;

  public FilterOrigin(IAssetOrigin original,
                      Dictionary<AssetCategory, HashSet<string>> allow) {
    _original = original;
    _allow = allow;
  }

  public string OriginPath => _original.OriginPath;

  public List<IAsset> GetAssets(AssetCategory category,
                                bool shouldLoad = true) {
    List<IAsset> assets = _original.GetAssets(category, shouldLoad);
    if (_allow.TryGetValue(category, out HashSet<string> allow)) {
      assets.RemoveAll((IAsset asset) => !allow.Contains(asset.Name));
    }
    return assets;
  }

  public List<IAsset> GetAssets(AssetLocation baseLocation,
                                bool shouldLoad = true) {
    List<IAsset> assets = _original.GetAssets(baseLocation, shouldLoad);
    if (_allow.TryGetValue(baseLocation.Category, out HashSet<string> allow)) {
      assets.RemoveAll((IAsset asset) => !allow.Contains(asset.Name));
    }
    return assets;
  }

  public bool
  IsAllowedToAffectGameplay() => _original.IsAllowedToAffectGameplay();

  public void LoadAsset(IAsset asset) => _original.LoadAsset(asset);

  public bool TryLoadAsset(IAsset asset) => _original.TryLoadAsset(asset);
}

class ServerApiWithAssets {
  public static string GourmandResourcesPath {
    get {
      string path = File.ReadAllText("resourcespath.txt").Trim();
      int length = path.Length;
      if (length > 2 && path[0] == '"' && path[length - 1] == '"') {
        path = path.Substring(1, length - 2);
      }
      return path;
    }
  }

  public static ServerMain
  Create(Dictionary<AssetCategory, HashSet<string>> allowAssetFiles,
         bool disallowByDefault = true, bool logDebug = false) {
    string vsPath = Environment.GetEnvironmentVariable("VINTAGE_STORY");

    PropertyInfo assetsPathProp = typeof(GamePaths).GetProperty("AssetsPath");
    assetsPathProp.GetSetMethod(true).Invoke(
        null, new object[] { Path.Combine(vsPath, "assets") });
    // Even the NullLogger tries to archive old log files in the log directory.
    Directory.CreateDirectory(GamePaths.Logs);
    if (!logDebug && ServerMain.Logger == null) {
      ServerMain.Logger = new NullLogger();
    }

    Lang.ChangeLanguage("en");
    Lang.AvailableLanguages.Add(Lang.CurrentLocale,
                                new FakeTranslationService());

    StartServerArgs serverArgs = new();
    string[] rawArgs = Array.Empty<string>();
    ServerProgramArgs programArgs = new();
    ServerMain server = new(serverArgs, rawArgs, programArgs, false);
    // This creates a ServerCoreAPI and sets server.api.
    _ = new ServerSystemModHandler(server);
    ServerCoreAPI api = (ServerCoreAPI)server.Api;

    FieldInfo systemsField = server.GetType().GetField(
        "Systems", BindingFlags.Instance | BindingFlags.NonPublic);
    systemsField.SetValue(server, Array.Empty<ServerSystem>());

    server.ModEventManager = new ServerEventManager(server);
    server.EventManager =
        new CoreServerEventManager(server, server.ModEventManager);
    server.PlayerDataManager = new(server) { PlayerDataByUid = new() };

    server.AssetManager =
        new AssetManager(GamePaths.AssetsPath, EnumAppSide.Server);
    server.AssetManager.InitAndLoadBaseAssets(logDebug ? api.Logger : null);

    Lang.Load(api.Logger, server.AssetManager);
    server.Config = new();
    server.Config.InitializeRoles();
    SaveGame saveGame = SaveGame.CreateNew(server.Config);
    FieldInfo saveGameDataField = server.GetType().GetField(
        "SaveGameData", BindingFlags.Instance | BindingFlags.NonPublic);
    saveGameDataField.SetValue(server, saveGame);

    // AppDomain.CurrentDomain.BaseDirectory points to something like
    // "source/test/bin/Debug/net10.0". The mod loader expects mods to either be
    // in zip files or subdirectories with a modinfo.json. The project mod DLL
    // and modinfo.json were copied to the net10.0 directory. Adding its parent
    // directory to the search path causes ModLoader.LoadModInfos to view
    // net10.0 as the mod's subdirectory and load the project DLL from there.
    string testModDir =
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..");

    // The mod loader constructor loads some VS DLLs. It is hardcoded to load
    // them from AppDomain.CurrentDomain.BaseDirectory, expecting that to be the
    // VS installation directory. The preferred way to change that property in
    // .net 8+ is to set the following variable.
    AppDomain.CurrentDomain.SetData("APP_CONTEXT_BASE_DIRECTORY", vsPath);
    ModLoader loader = new(api, [testModDir], server.progArgs.TraceLog);
    // Reset the AppDomain.CurrentDomain.BaseDirectory.
    AppDomain.CurrentDomain.SetData("APP_CONTEXT_BASE_DIRECTORY", null);

    FieldInfo modLoaderField = api.GetType().GetField(
        "modLoader", BindingFlags.Instance | BindingFlags.NonPublic);
    modLoaderField.SetValue(api, loader);

    Type[] loadMods = new Type[] { typeof(Vintagestory.ServerMods.Core),
                                   typeof(SurvivalCoreSystem) };

    MethodInfo loadModInfoFromModInfoAttribute =
        typeof(ModContainer)
            .GetMethod("LoadModInfoFromModInfoAttribute",
                       BindingFlags.Instance | BindingFlags.NonPublic);
    PropertyInfo infoProperty = typeof(Mod).GetProperty("Info");
    List<ModContainer> mods = new();
    foreach (Type modType in loadMods) {
      ModInfoAttribute info =
          modType.Assembly.GetCustomAttribute<ModInfoAttribute>();

      ModContainer modContainer =
          new(new FileInfo(modType.Assembly.Location), api.Logger, logDebug);
      object[] args = new object[] {
        info, new List<Vintagestory.API.Common.ModDependency>(), null
      };
      ModInfo modInfo =
          (ModInfo)loadModInfoFromModInfoAttribute.Invoke(modContainer, args);
      infoProperty.GetSetMethod(true).Invoke(modContainer,
                                             new object[] { modInfo });
      mods.Add(modContainer);
    }
    // Add the project's mod to the list.
    List<ModContainer> discoveredMods = loader.LoadModInfos();
    // In case the Vintage Story mods were copied to the test directory, remove
    // them from the discovered mods. Any builtin VS mods are explicitly loaded
    // above.
    foreach (ModContainer mod in discoveredMods) {
      mod.Unpack(loader.UnpackPath);
      mod.AssemblyFiles.RemoveAll(AssemblyHasModInfoAttribute);
    }
    mods.AddRange(discoveredMods);

    loader.LoadMods(mods);

    FieldInfo enabledSystemsField = loader.GetType().GetField(
        "enabledSystems", BindingFlags.Instance | BindingFlags.NonPublic);
    List<ModSystem> enabledSystems =
        (List<ModSystem>)enabledSystemsField.GetValue(loader);

    // Skip because it tries to register a game tick listener.
    enabledSystems.Remove(
        loader.GetModSystem<ModSystemItemRendererOptimizer>());
    // Skip because it tries to register a game tick listener.
    enabledSystems.Remove(loader.GetModSystem<Vintagestory.GameContent.Mechanics
                                                  .MechanicalPowerMod>());
    // Skip because it tries to use the world block accessor.
    enabledSystems.Remove(loader.GetModSystem<ClothManager>());

    loader.RunModPhase(ModRunPhase.Pre);
    loader.RunModPhase(ModRunPhase.Start);

    if (disallowByDefault) {
      foreach (AssetCategory category in AssetCategory.categories.Values) {
        if (!allowAssetFiles.ContainsKey(category) &&
            category != AssetCategory.worldproperties &&
            category != AssetCategory.config) {
          // Match nothing
          allowAssetFiles.Add(category, new());
        }
      }
    }
    for (int i = 0; i < server.AssetManager.CustomModOrigins.Count; ++i) {
      server.AssetManager.CustomModOrigins[i] = new FilterOrigin(
          server.AssetManager.CustomModOrigins[i], allowAssetFiles);
    }
    server.AssetManager.CustomAppOrigins.Add(
        new FolderOrigin(GourmandResourcesPath));

    server.AssetManager.AddExternalAssets(api.Logger, loader);

    loader.RunModPhase(ModRunPhase.AssetsLoaded);
    loader.RunModPhase(ModRunPhase.AssetsFinalize);

    // OnLoadedNative is usually called by ServerSystemBlockSimulation, but this
    // simplified server does not start that.
    foreach (Item item in server.World.Items) {
      item.OnLoadedNative(api);
    }
    foreach (Block block in server.World.Blocks) {
      block.OnLoadedNative(api);
    }

    IAsset sunlight =
        server.AssetManager.Get("textures/environment/sunlight.png");
    FieldInfo gameWorldCalendarField = server.GetType().GetField(
        "GameWorldCalendar", BindingFlags.Instance | BindingFlags.NonPublic);
    GameCalendar calendar = new(sunlight, 0, 1L);
    gameWorldCalendarField.SetValue(server, calendar);
    return server;
  }

  private static bool AssemblyHasModInfoAttribute(string path) {
    AssemblyDefinition assemblyDefinition =
        AssemblyDefinition.ReadAssembly(path);
    foreach (CustomAttribute attribute in assemblyDefinition.CustomAttributes) {
      if (attribute.AttributeType.FullName ==
          typeof(ModInfoAttribute).FullName) {
        return true;
      }
    }
    return false;
  }
}
