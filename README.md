# JP Garden

**An interactive Japanese garden where footsteps awaken music and looking back changes the world.**

JP Garden is a first-person audiovisual experience created for *Sound & Music for Immersive Media*. Built with Unity and FMOD, it explores how sound can guide movement, establish a sense of place, and turn a peaceful walk into an unsettling encounter.

## The experience

Walk along a stepping-stone path surrounded by water, lanterns, and a distant temple. Wind, water, crows, and a bamboo shishi-odoshi build the atmosphere, while the main musical theme comes from the temple.

Selected stones trigger choir phrases, harp, and koto sounds, also projected from the temple. The player shapes the musical layering through movement rather than following a fixed soundtrack.

After passing through the torii gate, turn back toward it: the water turns red, the sky becomes black, and taiko sounds from the gate. When the taiko finishes, the view fades to white and all audio fades into silence.

## Interactive sound design

- **Spatial music:** the main theme and stone-triggered musical layers share a temple-based sound source.
- **Musical stepping stones:** two separated stones trigger choir phrases; three others trigger harp, koto C4, and koto G4.
- **Playback control:** a sound plays to completion without stacking duplicates. Leave a stone and return after playback to hear it again. Choir phrases queue instead of overlapping each other.
- **Environmental sound:** looping wind and water combine with intermittent crow, bamboo, and wooden-chime sounds.
- **Audiovisual ending:** crossing the gate and looking back triggers a visual transformation, followed by taiko and a synchronized fade to white and silence.
- **Animated atmosphere:** moving water ripples and surface waves accompany a warm, clouded evening sky.

## Controls

| Action | Control |
| --- | --- |
| Capture the mouse / begin looking around | Click the Game view |
| Move | WASD or arrow keys |
| Look around | Mouse |
| Walk faster | Shift |
| Release the mouse | Esc |
| Return the player to the starting position | R |

To restart the complete experience, including the ending, stop and restart Play Mode. **R resets the player's position, not the event sequence.**

## Tools and workflow

- **Unity 6000.6.5f1 / Universal Render Pipeline:** environment, first-person movement, interactions, and visual effects.
- **FMOD for Unity 2.03.15:** event playback, spatial audio, layering, and mixer control.
- **FMOD Studio 2.03.x:** audio event authoring and bank generation.
- **Basic Pitch:** transcription of an original hummed melody into MIDI.
- **BeepBox:** arrangement and sound selection for the original musical material.
- **C# and custom shaders:** interaction logic, playback envelopes, animated water, and procedural sky.

## Opening the project

1. Clone this repository and add its root folder to Unity Hub.
2. Open it with **Unity 6000.6.5f1** and allow the project packages to resolve.
3. Open `Assets/WaterGardenDemo 1/WaterGarden.unity`.
4. Configure FMOD using a compatible **2.03.x Studio project or built banks**. Update the source paths in FMOD settings for your machine.
5. Press **Play**, click the Game view, and explore the stone path.

**Audio dependency:** the separate FMOD Studio project and built `.bank` files are not tracked in this repository. A fresh clone needs those files configured separately for audio playback. Some setup helpers also contain development-machine paths that need updating before reuse. This repository should not be treated as a self-contained playable release.

## Project structure

| Location | Purpose |
| --- | --- |
| `Assets/WaterGardenDemo 1/WaterGarden.unity` | Main experience scene |
| `Assets/Scripts/GardenAudio/` | Ambient playback, musical stone interactions, and the torii ending |
| `Assets/Scripts/WaterGardenFirstPersonController.cs` | Player movement and camera controls |
| `Assets/GardenAtmosphere/` | Water and sky shaders, materials, and water mesh |
| `Assets/Editor/` | Scene setup helpers and interaction validation tools |
| `Packages/` | Unity package dependencies |

## Credits and audio sources

Created by **Joy Huang**. The project combines original musical material with third-party sound effects sourced from libraries including Pixabay and On-Jin. Third-party assets remain subject to their respective licenses; inclusion in this project does not grant permission to redistribute them independently. Unity and FMOD are third-party tools with their own license terms.

