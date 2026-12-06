# Gourmand Vintage Story Mod

This mod gives the player a health buff after food diversity points are earned by eating foods that match food achievements.

The [design doc](https://docs.google.com/document/d/1whnTROr1Fg5Y081aiHFQoz8qgozNUVrWCMIde17Pp9g/edit) has more information on the design and purpose of the mod.

## Building

This project includes storytest as a git submodule. After checking out the
source code, verify that the storytest directory is non-empty. If it is empty,
tell git to check out the submodules:
```
git submodule update --init --recursive
```

The `VINTAGE_STORY` environment variable must be set before loading the
project. It should be set to the install location of Vintage Story (the
directory that contains VintagestoryLib.dll).

A Visual Studio Code workspace is included. The mod can be built through it or
from the command line.

### Release build from command line

This will produce a zip file in a subfolder of `bin/Release`.
```
dotnet build -c Release
```

### Debug build from command line

This will produce a zip file in a subfolder of `bin/Debug`.
```
dotnet build -c Debug
```

### Run unit tests

```
dotnet test -c Debug --logger:"console;verbosity=detailed"
```

## IDE recommendation

It can be difficult to find a working C# IDE for Linux. This mod was built using VS Code on Linux, using the C# Dev Tools extension. With this extension the following features work:

* Build debug package - ctrl+shift+B
* Run VS with the mod in a debugger - F5 - first have to delete the C# Dev
  Tools binding (ctrl+K, ctrl+S) and use the system one instead.
* Run all unit tests - ctrl+; A
* Debug unit test - click the debug link above a unit test method.
* Code coverage report - click "Run Tests Coverage" button on the testing pane.
