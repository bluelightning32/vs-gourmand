using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Loader;

namespace Gourmand.Test.Util;

// This class allows the Vintagestory dlls to be loaded from $(VINTAGE_STORY).
public static class AddVintageStoryPath {
  static ResolveEventHandler s_assemblyResolveDelegate = null;

  [ModuleInitializer]
  internal static void ModuleInitialize() {
    // Add a static variable for the custom resolver so that one can check in
    // the debugger whether this module initializer has run yet.
    s_assemblyResolveDelegate = LoadFromVintageStory;
    // Whenever a managed assembly cannot be found in the normal probe path, try
    // looking in $(VINTAGE_STORY).
    AppDomain.CurrentDomain.AssemblyResolve += s_assemblyResolveDelegate;
    // For any loaded assembly, see if it needs a custom unmanaged library
    // search path.
    AppDomain.CurrentDomain.AssemblyLoad +=
        (object sender, AssemblyLoadEventArgs args) =>
            TryRegisterNativeResolver(args.LoadedAssembly);
  }

  /// <summary>
  /// Finds an assembly inside the Vintage Story directory
  /// </summary>
  /// <param name="vsDir">Vintage Story directory</param>
  /// <param name="name">assembly to search for</param>
  /// <returns>absolute path to the assembly inside vsDir, or null if it does
  /// not contain the assembly.</returns>
  private static string FindVintageStoryAssembly(string vsDir,
                                                 AssemblyName name) {
    if (vsDir == null) {
      return null;
    }
    string dllName = name.Name + ".dll";
    string assemblyFile = Path.Combine(vsDir, dllName);
    if (File.Exists(assemblyFile)) {
      return assemblyFile;
    }
    foreach (string subdir in new string[] { "Lib", "Mods" }) {
      assemblyFile = Path.Combine(vsDir, subdir, dllName);
      if (File.Exists(assemblyFile)) {
        return assemblyFile;
      }
    }
    return null;
  }

  /// <summary>
  /// Try to load an assembly from inside the $(VINTAGE_STORY) directory
  /// </summary>
  /// <param name="sender">unused</param>
  /// <param name="args">the assembly to load</param>
  /// <returns>the loaded assembly, or null if it was not found in
  /// $(VINTAGE_STORY)</returns>
  static Assembly LoadFromVintageStory(object sender, ResolveEventArgs args) {
    string vsDir = Environment.GetEnvironmentVariable("VINTAGE_STORY");
    if (vsDir == null) {
      Console.Error.WriteLine(
          "Warning: the VINTAGE_STORY environmental variable is unset. The " +
          "tests will likely be unable to load the Vintagestory dlls.");
      return null;
    }
    string file = FindVintageStoryAssembly(vsDir, new AssemblyName(args.Name));
    if (file == null)
      return null;
    return Assembly.LoadFrom(file);
  }

  /// <summary>
  /// Register a custom unmanaged library resolver on the assembly, if the
  /// assembly mirrors one in the $(VINTAGE_STORY) directory. If the assembly
  /// tries to load any unmanaged libraries, the custom resolver will search the
  /// $(VINTAGE_STORY) directory.
  /// </summary>
  /// <param name="assembly"></param>
  static void TryRegisterNativeResolver(Assembly assembly) {
    if (assembly.IsDynamic)
      return;
    string vsDir = Environment.GetEnvironmentVariable("VINTAGE_STORY");
    if (vsDir == null) {
      return;
    }
    if (assembly.Location.Contains(vsDir)) {
      // This was already loaded from VS. It does not need a custom unmanaged
      // search path.
      return;
    }

    string found = FindVintageStoryAssembly(vsDir, assembly.GetName());
    if (found != null) {
      AssemblyDependencyResolver resolver = new(found);
      try {
        NativeLibrary.SetDllImportResolver(assembly, (libraryName, _, _) => {
          string foundUnmanaged =
              resolver.ResolveUnmanagedDllToPath(libraryName);
          if (foundUnmanaged != null) {
            return NativeLibrary.Load(foundUnmanaged);
          }
          return IntPtr.Zero;
        });
      } catch (InvalidOperationException) {
        // Ignore the exception if a resolver is already set on the assembly.
        // There is no cleaner way to check if a resolver is already set
        // beforehand.
      }
    }
  }
}
