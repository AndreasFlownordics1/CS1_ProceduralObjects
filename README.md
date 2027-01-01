# CS1_ProceduralObjects

A mod for Cities: Skylines 1 that reshapes any prop or building. Stretch it, tip it over, pull its corners, put your own picture on it, or write on it. It reads cities made with the old Procedural Objects.

[Get it on the Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3863072916)

![ProceduralObjects](workshop/PreviewImage.png)

## What is here

This is the source code of version 0.9.2, the same that comes with the mod on the Workshop.

| Folder | What it holds |
| --- | --- |
| `src/ProceduralObjects` | The mod, in C# 3 |
| `src/Names` | A small second file with the names that Move It and Find It look for |
| `tests` | What checks the mod, run by `test.ps1`. Some of it plays the mod in Unity and needs more than the game |
| `workshop` | What belongs to the Workshop page. `WORKSHOP.txt` has the text of the page |

Almost every file begins by telling what it is for. Good places to start: `Controller.cs` ties the parts together, `Hand.cs` and `Handles.cs` are what the mouse does, `Drawing.cs` shows the objects, and `Api.cs` is for other mods.

## Build it

You need the game and the C# compiler from .NET Framework 3.5.

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

If the game is not in `C:\Program Files (x86)\Steam`, add `-Game` with the path to the folder `Cities_Skylines`.

To use your own build, close the game and copy `bin\CS1_ProceduralObjects\CS1_ProceduralObjects.dll` and `bin\CS1_ProceduralObjects\ProceduralObjects.dll` to `%LOCALAPPDATA%\Colossal Order\Cities_Skylines\Addons\Mods\CS1_ProceduralObjects`. Then turn the copy from the Workshop off in Content Manager.

## How it was made

Most of the code was written with AI (Claude).

The idea comes from [Procedural Objects](https://steamcommunity.com/sharedfiles/filedetails/?id=1094334744) by Simon Ryr. This mod keeps the names that other mods look for and the form of the data in a city, so that both still work. The code behind them was written for this mod.

If something here needs credit and does not have it, please open an issue.
