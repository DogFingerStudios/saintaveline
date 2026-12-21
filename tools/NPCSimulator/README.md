# Saint Aveline population simulator

Run `./tools/NPCSimulator/run.sh` from the repository root with the .NET 9 SDK and Node.js 22.12+ (tested with Node 24). The first run installs dependencies using npm. Both services bind to loopback. The script opens http://127.0.0.1:5173 and Ctrl+C stops both processes. Use `NO_OPEN=1` for a headless launch.

The server owns a single simulation clock shared by all connected tabs. The Unity viewer runs independently. The frontend uses the C# DayPlan events and interpolates straight-line travel between them. Tuesday starts paused at 07:50 with Elias walking Mara to school. Select Elias, zoom in and hover over the shared dot. Click the dot to cycle between them.

- **Reload** reads Assets/NPCSimulation/Data/Tuesday.json again and resets the shared clock. Entries begin at 00:00 and must have strictly increasing times. A change of place means travel until the next entry. End with a stationary entry.
- **Reset** moves to midnight. Next event advances to the next distinct timestamp. The day ends at 24:00.
- Drag the map or use WASD to exit Follow. Zoom with the wheel. Drag the gaps beside the sidebars to resize them.
- After changing geography, save Game.unity, leave Play Mode and use Tools → Saint Aveline → Bake Simulation Map. This replaces both PNGs in Assets/NPCSimulation/Data. Refresh the browser. Location coordinates in Tuesday.json remain manually authored.
- MapDefinition.json specifies square world and harbour extents, with minX and minZ at the southwest corner. Keep the two existing image names for the Unity references.
- The client supports Vite hot reload. Restart the launcher after changing C# code. For standalone server development use `dotnet watch --project tools/NPCSimulator/Server` and run `npm run dev` from the Client directory separately.
