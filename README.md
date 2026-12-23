# oni-led-dome-light

An Oxygen Not Included mod that adds the LED Dome Light: a waterproof 1x1 light that mounts on
ceilings, walls and floors. It uses the look of the decorative "LED Light" in the Somnium
Synthesizer story trait, which the game only offers as a prop that gives no light.

**The building:**

| Stat      | Value                                                                |
| --------- | -------------------------------------------------------------------- |
| **Light** | 1600 lux, range 8, half circle facing away from the mount            |
| **Power** | 5 W                                                                  |
| **Heat**  | None                                                                 |
| **Decor** | +5, radius 3                                                         |
| **Cost**  | 50 kg refined metal (sets the thermal properties) and 50 kg plastic  |
| **Where** | _Furniture_ build menu, unlocked by _Catalytics_ research            |

- Rotate it while placing to mount it on a ceiling, either wall or a floor. It needs a solid tile
  behind it.
- It works submerged.
- The default has white glass and a normal white light. Eight blueprints (Red, Orange, Yellow,
  Green, Cyan, Blue, Violet and Magenta) are unlocked from the start and recolour both the glass
  and the light.

It sits between the LED Light from _Expanded Lights_ (1500 lux, range 6, 2 W) and the vanilla
Ceiling Light (1800 lux, range 8, 10 W). Expanded Lights is not needed.

**Art:**

The art is Klei's, so it is not committed. `tools/GenerateAnims.cs` reads it from the installed
game, recolours the glass and writes it to `anim/`. The first build runs it. Delete `anim/` to have
it generated again, or run it by hand:

    dotnet run --file tools/GenerateAnims.cs

To change a colour, edit it in both `tools/GenerateAnims.cs` and `DomeLightColours.cs`.

The tool finds the art by name inside the game's asset files, so a game update could break it. It
stops with a message saying what it could not find.

**Requirements:**

- .NET 10 SDK.
- Oxygen Not Included installed. If it is not at the default path in the `.csproj`, pass
  `-p:OniData="<game folder>\OxygenNotIncluded_Data"` to `dotnet build`.
- No NuGet packages. The mod references the game's own Harmony.

**Build and deploy:**

    dotnet build

This copies the mod to `Documents\Klei\OxygenNotIncluded\mods\Dev\oni-led-dome-light`. Enable it in
the game's mod list.
