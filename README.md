# ClassicMario v0.3 (source prototype)
Targets uploaded MCGalaxy master commit ce04d11b4344fd150fedbf38cf008b9088fe9c55 (1.9.5.4). API inspected, not compiled or runtime tested. Linux/Mono only for now.

1. Install Mono compiler/runtime and a native FCEUmm libretro core. Make fceumm_libretro.so discoverable by Mono (e.g. LD_LIBRARY_PATH). The core must match the server architecture.
2. Run `mcs -out:ClassicMario.Nes.exe Nes.cs`.
3. Put ClassicMario.cs, ClassicMario.Nes.exe and your authorized SuperMarioBros.nes in the server plugins directory. If pcompile expects a separate source directory, put ClassicMario.cs there instead.
4. Run `/pcompile ClassicMario` and `/pload ClassicMario`.
5. `/mario` starts an independent worker and temporary private map. `/mario stop` exits. Four concurrent sessions maximum.

Controls: arrows, Z jump, X run, C right+jump, V left+jump, B right+run, Enter start, Tab select, R exit. Command alternatives `/mario righta`, etc. CPE hotkeys are timed 220ms pulses, not true held keys; key repeat, hotkey removal and camera framing require client testing. Standard 16-color wool palette approximates NES RGB. No audio or save states. No ROM or emulator binary included. Only use ROMs you are authorized to use and share.

Map creation, access checks, bulk sender and disconnect handling use the uploaded source APIs. The plugin has not been compiled because this environment has no C# compiler. Test on a separate server before deploying; cleanup and concurrent map transitions require runtime verification.

Cross-platform update: Windows launches the worker directly; Linux uses mono. Place the matching native core in plugins (fceumm_libretro.dll on Windows, fceumm_libretro.so or libfceumm_libretro.so on Linux). Windows requires .NET Framework or compatible runtime. Build and runtime not tested.
